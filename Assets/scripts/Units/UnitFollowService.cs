using System.Collections.Generic;
using Game.Core.Loop;
using Game.Units.States;
using UnityEngine;

namespace Game.Units
{
    /// <summary>
    /// Ведёт союзников самостоятельным сопровождением лидера. Каждый ведомый имеет собственный конечный
    /// автомат (сопровождение, догон, бой), динамическую точку строя позади/сбоку лидера и расталкивание,
    /// чтобы не застревать в лидере и друг в друге.
    /// </summary>
    public sealed class UnitFollowService : MonoBehaviour
    {
        /// <summary>Дистанция до лидера, после которой ведомый переходит в догон.</summary>
        private const float CatchUpDistance = 5.5f;
        /// <summary>Дистанция, при которой догон заканчивается (гистерезис).</summary>
        private const float CatchUpReleaseDistance = 4f;
        /// <summary>При отрыве больше этой дистанции ведомый переносится к своей точке строя.</summary>
        private const float TeleportDistance = 12f;
        /// <summary>Скорость догона относительно обычной скорости ведомого.</summary>
        private const float CatchUpSpeedMultiplier = 1.65f;

        /// <summary>Источник физических шагов и точка отписки при разборке.</summary>
        private IGameLoop _loop;
        /// <summary>Живой список отряда, в котором лидер всегда занимает индекс 0.</summary>
        private IUnitService _units;

        /// <summary>Активные контексты ведомых и быстрый поиск по компоненту бойца.</summary>
        private readonly List<AllyFollowerContext> _contexts = new();
        private readonly Dictionary<Unit, AllyFollowerContext> _contextsByUnit = new();
        private readonly List<Unit> _followersScratch = new();

        /// <summary>Снимает прежнюю подписку и подключает следование к физическому циклу сцены.</summary>
        /// <param name="loop">Цикл, от которого поступают шаги симуляции.</param>
        /// <param name="units">Сервис, предоставляющий актуальный порядок бойцов.</param>
        public void Compose(IGameLoop loop, IUnitService units)
        {
            Dispose();
            _loop = loop;
            _units = units;
            _loop.FixedUpdated += OnFixedTick;
        }

        /// <summary>Обновляет цели, состояния и скорости всех ведомых на одном физическом шаге.</summary>
        private void OnFixedTick(float _)
        {
            if (_units == null) return;

            var list = _units.Units;
            if (list.Count < 2)
            {
                ClearContexts();
                return;
            }

            Unit leader = list[0];
            if (leader == null || !leader.IsAlive) return;

            SyncContexts(list);

            Vector3 leaderPos = leader.transform.position;
            Vector3 leaderForward = ResolveLeaderForward(leader);
            int followerCount = _followersScratch.Count;

            for (int i = 0; i < _contexts.Count; i++)
            {
                AllyFollowerContext ctx = _contexts[i];
                if (ctx.Unit == null || !ctx.Unit.IsAlive) continue;

                ctx.Leader = leader;
                ctx.LeaderPosition = leaderPos;
                ctx.LeaderForward = leaderForward;
                ctx.FollowerCount = followerCount;
                ctx.SlotPosition = ComputeSlot(leaderPos, leaderForward, ctx.Index, followerCount);
                ctx.UpdateMetrics();
                ctx.ResetTick();

                ChooseState(ctx);
                ctx.Machine.Tick(Time.fixedDeltaTime);

                if (ctx.TeleportRequested)
                {
                    ctx.Unit.MoveTo(ctx.SlotPosition);
                    ctx.Unit.SetPlanarVelocity(Vector3.zero);
                }
                else
                {
                    ctx.Unit.SetPlanarVelocity(ctx.DesiredVelocity);
                }
            }
        }

        /// <summary>Выбирает состояние по дистанции до лидера и наличию цели с гистерезисом догона.</summary>
        private static void ChooseState(AllyFollowerContext ctx)
        {
            if (ctx.LeaderDistance > CatchUpDistance)
            {
                ctx.SetState(AllyStateCache.CatchUp);
                return;
            }

            if (ctx.Machine.IsIn(AllyStateCache.CatchUp) && ctx.LeaderDistance > CatchUpReleaseDistance)
            {
                return;
            }

            if (ctx.Unit.HasTarget)
            {
                ctx.SetState(AllyStateCache.Combat);
                return;
            }

            ctx.SetState(AllyStateCache.Escort);
        }

        /// <summary>
        /// Синхронизирует контексты с текущим составом ведомых, создавая новые и удаляя контексты выбывших
        /// или повторно выданных из пула бойцов.
        /// </summary>
        private void SyncContexts(IReadOnlyList<Unit> list)
        {
            _followersScratch.Clear();
            for (int i = 1; i < list.Count; i++)
            {
                Unit unit = list[i];
                if (unit == null || !unit.IsAlive) continue;
                _followersScratch.Add(unit);
            }

            for (int i = _contexts.Count - 1; i >= 0; i--)
            {
                AllyFollowerContext ctx = _contexts[i];
                bool stillFollower = ctx.Unit != null && ctx.Unit.IsAlive && ctx.SpawnSerial == ctx.Unit.SpawnSerial;
                if (stillFollower)
                {
                    stillFollower = _followersScratch.Contains(ctx.Unit);
                }

                if (stillFollower) continue;

                ctx.Machine.Stop();
                _contexts.RemoveAt(i);
                if (ctx.Unit != null) _contextsByUnit.Remove(ctx.Unit);
            }

            for (int k = 0; k < _followersScratch.Count; k++)
            {
                Unit unit = _followersScratch[k];
                if (!_contextsByUnit.TryGetValue(unit, out AllyFollowerContext ctx))
                {
                    ctx = new AllyFollowerContext(unit, this);
                    _contextsByUnit[unit] = ctx;
                    _contexts.Add(ctx);
                }

                ctx.Index = k;
                ctx.FollowerCount = _followersScratch.Count;
            }
        }

        /// <summary>Останавливает все автоматы и очищает списки при исчезновении ведомых.</summary>
        private void ClearContexts()
        {
            for (int i = 0; i < _contexts.Count; i++)
            {
                _contexts[i].Machine.Stop();
            }

            _contexts.Clear();
            _contextsByUnit.Clear();
        }

        /// <summary>
        /// Вычисляет точку строя в кольцах позади и по бокам лидера. Направление "назад" строится от движения
        /// лидера либо его взгляда, поэтому никто не встаёт прямо перед ним.
        /// </summary>
        private static Vector3 ComputeSlot(Vector3 leaderPos, Vector3 forward, int index, int total)
        {
            const int slotsPerRing = 6;
            int ring = index / slotsPerRing;
            int ringStart = ring * slotsPerRing;
            int inThisRing = Mathf.Min(slotsPerRing, total - ringStart);
            int slotIndex = index - ringStart;

            float angleDeg;
            if (inThisRing <= 1)
            {
                angleDeg = 55f;
            }
            else
            {
                angleDeg = Mathf.Lerp(-65f, 65f, slotIndex / (float)(inThisRing - 1));
            }

            float radians = angleDeg * Mathf.Deg2Rad;
            Vector3 back = -forward;
            back.y = 0f;
            if (back.sqrMagnitude < 0.0001f) back = Vector3.back;
            back.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            if (right.sqrMagnitude < 0.0001f) right = Vector3.right;
            right.Normalize();

            float radius = 1.5f + 0.8f * ring;
            Vector3 localOffset = (back * Mathf.Cos(radians) + right * Mathf.Sin(radians)) * radius;
            return leaderPos + localOffset;
        }

        /// <summary>Определяет направление строя: фактическое движение лидера, а в покое — его взгляд.</summary>
        private static Vector3 ResolveLeaderForward(Unit leader)
        {
            Vector3 velocity = leader.Body != null ? leader.Body.linearVelocity : Vector3.zero;
            velocity.y = 0f;
            if (velocity.sqrMagnitude > 0.04f) return velocity.normalized;

            Vector3 forward = leader.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f) return Vector3.forward;
            return forward.normalized;
        }

        /// <summary>Скорость обычного сопровождения с плавным торможением у своей точки строя.</summary>
        public Vector3 ComputeEscortVelocity(AllyFollowerContext ctx)
        {
            float speed = Mathf.Max(0.01f, ctx.Unit.MoveSpeed);
            ctx.MaxSpeed = speed;

            Vector3 toSlot = ctx.SlotPosition - ctx.Unit.transform.position;
            toSlot.y = 0f;
            float distance = toSlot.magnitude;
            if (distance <= 0.35f) return ApplySeparation(ctx, Vector3.zero);

            float scale = Mathf.Clamp01(distance / 1.2f);
            return ApplySeparation(ctx, toSlot / distance * (speed * scale));
        }

        /// <summary>Ускоренное движение к строю с переносом при слишком большом отрыве.</summary>
        public Vector3 ComputeCatchUpVelocity(AllyFollowerContext ctx)
        {
            if (ctx.LeaderDistance > TeleportDistance)
            {
                ctx.TeleportRequested = true;
                return Vector3.zero;
            }

            float speed = Mathf.Max(0.01f, ctx.Unit.MoveSpeed) * CatchUpSpeedMultiplier;
            ctx.MaxSpeed = speed;

            Vector3 toSlot = ctx.SlotPosition - ctx.Unit.transform.position;
            toSlot.y = 0f;
            float distance = toSlot.magnitude;
            if (distance < 0.05f) return ApplySeparation(ctx, Vector3.zero);

            return ApplySeparation(ctx, toSlot / distance * speed);
        }

        /// <summary>Движение в бою: удержание своей точки строя и небольшой стрейф вокруг неё.</summary>
        public Vector3 ComputeCombatVelocity(AllyFollowerContext ctx)
        {
            float speed = Mathf.Max(0.01f, ctx.Unit.MoveSpeed);
            ctx.MaxSpeed = speed;

            Vector3 toSlot = ctx.SlotPosition - ctx.Unit.transform.position;
            toSlot.y = 0f;
            float distance = toSlot.magnitude;

            Vector3 desired = Vector3.zero;
            if (distance > 0.55f)
            {
                desired = toSlot / distance * (speed * 0.75f);
            }
            else
            {
                Vector3 right = Vector3.Cross(Vector3.up, ctx.LeaderForward);
                if (right.sqrMagnitude < 0.0001f) right = Vector3.right;
                right.Normalize();
                float sign = ctx.Index % 2 == 0 ? 1f : -1f;
                desired = right * (sign * speed * 0.35f);
            }

            return ApplySeparation(ctx, desired);
        }

        /// <summary>
        /// Добавляет к желаемой скорости расталкивание от союзников и особенно от лидера, а также уводит
        /// ведомого с пути лидера, если тот оказался перед ним. Итоговая скорость ограничена <c>MaxSpeed</c>.
        /// </summary>
        private Vector3 ApplySeparation(AllyFollowerContext ctx, Vector3 desired)
        {
            Unit self = ctx.Unit;
            Vector3 position = self.transform.position;
            float radius = self.Config != null ? self.Config.UnitRadius : 0.3f;
            float allySpacing = Mathf.Max(0.9f, radius * 3f);
            float leaderSpacing = Mathf.Max(1.2f, radius * 4f);

            Vector3 separation = Vector3.zero;
            var units = _units.Units;
            for (int i = 0; i < units.Count; i++)
            {
                Unit other = units[i];
                if (other == null || other == self || !other.IsAlive) continue;

                Vector3 delta = position - other.transform.position;
                delta.y = 0f;
                float sqrDistance = delta.sqrMagnitude;

                bool isLeader = ReferenceEquals(other, ctx.Leader);
                float minDistance = isLeader ? leaderSpacing : allySpacing;
                if (sqrDistance >= minDistance * minDistance) continue;

                float distance = Mathf.Sqrt(sqrDistance);
                Vector3 away;
                if (distance > 0.001f)
                {
                    away = delta / distance;
                }
                else
                {
                    away = Vector3.Cross(Vector3.up, ctx.LeaderForward);
                    if (away.sqrMagnitude < 0.0001f) away = Vector3.right;
                    away = (ctx.Index % 2 == 0 ? away : -away).normalized;
                }

                float strength = (minDistance - distance) / minDistance;
                separation += away * (strength * (isLeader ? 2.4f : 1.4f));
            }

            // Если ведомый оказался перед движущимся лидером, уводим его в сторону и назад.
            Vector3 leaderToSelf = position - ctx.LeaderPosition;
            leaderToSelf.y = 0f;
            float leaderSqr = leaderToSelf.sqrMagnitude;
            const float FrontAvoidRadius = 2.2f;
            if (leaderSqr < FrontAvoidRadius * FrontAvoidRadius)
            {
                float ahead = Vector3.Dot(leaderToSelf, ctx.LeaderForward);
                if (ahead > 0.1f)
                {
                    Vector3 right = Vector3.Cross(Vector3.up, ctx.LeaderForward);
                    if (right.sqrMagnitude < 0.0001f) right = Vector3.right;
                    right.Normalize();
                    float sideSign = Vector3.Dot(leaderToSelf, right) >= 0f ? 1f : -1f;
                    float push = 1f - leaderSqr / (FrontAvoidRadius * FrontAvoidRadius);
                    separation += (right * sideSign - ctx.LeaderForward * 0.7f) * (push * 1.8f);
                }
            }

            Vector3 velocity = desired + separation * self.MoveSpeed;
            float maxSpeed = Mathf.Max(ctx.MaxSpeed, 0.01f);
            float sqrMagnitude = velocity.sqrMagnitude;
            if (sqrMagnitude > maxSpeed * maxSpeed)
            {
                velocity *= maxSpeed / Mathf.Sqrt(sqrMagnitude);
            }

            return velocity;
        }

        /// <summary>Снимает подписку, останавливает автоматы и забывает отряд.</summary>
        public void Dispose()
        {
            if (_loop != null) _loop.FixedUpdated -= OnFixedTick;
            ClearContexts();
            _loop = null;
            _units = null;
        }

        /// <summary>Отсоединяет сервис от цикла при уничтожении объекта сцены.</summary>
        private void OnDestroy() => Dispose();
    }
}
