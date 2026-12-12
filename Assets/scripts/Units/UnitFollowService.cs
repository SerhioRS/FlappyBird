using Game.Core.Loop;
using UnityEngine;

namespace Game.Units
{
    /// <summary>
    /// Восстанавливает строй на каждом шаге физики. Лидер движется по вводу, остальные бойцы получают точки
    /// назначения относительно его текущего положения.
    /// </summary>
    public sealed class UnitFollowService : MonoBehaviour
    {
        /// <summary>Источник физических шагов и точка отписки при разборке.</summary>
        private IGameLoop _loop;
        /// <summary>Живой список отряда, в котором лидер всегда занимает индекс 0.</summary>
        private IUnitService _units;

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

        /// <summary>Выбирает нынешнего лидера и направляет каждого живого ведомого к его смещённой точке.</summary>
        /// <param name="_">
        /// Длительность шага не используется: метод бойца задаёт скорость, а не позиционное приращение.
        /// </param>
        private void OnFixedTick(float _)
        {
            if (_units == null || _units.Count < 2) return;

            // Лидера не кэшируем между шагами. После выбытия первого бойца следующий становится новой
            // опорой без отдельного события смены лидера.
            Unit leader = _units.Units[0];
            if (leader == null || !leader.IsAlive) return;

            Vector3 leaderPos = leader.transform.position;

            // Пропускаем индекс 0: иначе следование перезаписало бы скорость, которую уже выставило
            // управление игрока на том же физическом шаге.
            for (int i = 1; i < _units.Units.Count; i++)
            {
                Unit unit = _units.Units[i];
                if (unit == null || !unit.IsAlive) continue;

                // Смещение задано в мировых осях и не вращается вместе с лидером, когда тот меняет
                // направление взгляда.
                unit.MoveToward(leaderPos + unit.FormationOffset);
            }
        }

        /// <summary>Снимает подписку и забывает отряд. Не меняет состав или текущие скорости тел.</summary>
        public void Dispose()
        {
            if (_loop != null) _loop.FixedUpdated -= OnFixedTick;
            _loop = null;
            _units = null;
        }

        /// <summary>Отсоединяет сервис от цикла при уничтожении объекта сцены.</summary>
        private void OnDestroy() => Dispose();
    }
}