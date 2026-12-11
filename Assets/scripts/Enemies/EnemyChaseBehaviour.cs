using Game.Core.Entities;
using Game.Units;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Единственная ответственность: поведение преследования —
    /// найти ближайшего юнита в реестре и двигать тело к нему.
    /// Не спавнит, не пулит, не публикует события.
    /// </summary>
    public sealed class EnemyChaseBehaviour
    {
        private readonly Enemy _enemy;
        private readonly EntityRegistry<Unit> _units;
        private readonly float _searchRadius;

        public EnemyChaseBehaviour(Enemy enemy, EntityRegistry<Unit> units, float searchRadius)
        {
            _enemy = enemy;
            _units = units;
            _searchRadius = searchRadius;
        }

        public Enemy Enemy => _enemy;

        public Unit Target { get; private set; }

        public void Tick()
        {
            if (_enemy == null) return;

            UpdateTarget();
            FaceTarget();
            Move();
        }

        private void UpdateTarget()
        {
            if (Target != null && Target.IsAlive) return;

            Target = _units.FindNearest(_enemy.transform.position, _searchRadius, unit => unit.IsAlive);
        }

        private void FaceTarget()
        {
            if (Target == null)
            {
                _enemy.ResetFacing();
                return;
            }

            _enemy.LookAt(Target.transform.position);
        }

        private void Move()
        {
            if (Target == null)
            {
                _enemy.SetVelocity(_enemy.transform.forward * _enemy.Config.MoveSpeed);
                return;
            }

            Vector3 offset = Target.transform.position - _enemy.transform.position;
            offset.y = 0f;
            float distance = offset.magnitude;
            if (distance <= _enemy.AttackRange)
            {
                _enemy.SetVelocity(Vector3.zero);
                return;
            }

            _enemy.SetVelocity(offset / distance * _enemy.Config.MoveSpeed);
        }
    }
}
