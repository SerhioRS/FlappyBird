using Game.Core.Loop;
using Game.World;
using UnityEngine;
using System.Collections.Generic;
using Game.Enemies;

namespace Game.Units
{
    /// <summary>
    /// С заданным интервалом заново выбирает ближайшего живого противника для каждого бойца. Сообщает только
    /// наличие цели и направление поворота; реальное попадание независимо проверяет луч.
    /// </summary>
    public sealed class UnitTargetingService : MonoBehaviour
    {
        /// <summary>Реестры бойцов и противников, заполняемые их сервисами.</summary>
        private EntityIndex _index;
        /// <summary>Источник физических шагов, по которым отсчитывается интервал поиска.</summary>
        private IGameLoop _loop;
        /// <summary>Состав отряда для пропуска управляемого лидера, которым занимается прицел игрока.</summary>
        private IUnitService _units;
        
        /// <summary>Время с последнего прохода по отряду в секундах симуляции.</summary>
        private float _searchTimer;
        /// <summary>Минимальное число секунд между общими проходами наведения.</summary>
        private const float SearchInterval = 0.1f;

        /// <summary>Назначает источник компонентов мира и подписывает поиск на фиксированные шаги.</summary>
        /// <param name="loop">Общий физический цикл.</param>
        /// <param name="index">Индекс именно той сцены, где выданы бойцы и противники.</param>
        /// <param name="units">Сервис отряда для определения управляемого лидера.</param>
        public void Compose(IGameLoop loop, EntityIndex index, IUnitService units = null)
        {
            Dispose();
            _loop = loop;
            _index = index;
            _units = units;
            _loop.FixedUpdated += OnTick; 
        }

        /// <summary>
        /// Накапливает длительность шагов и по достижении интервала запускает один проход наведения для всего
        /// отряда.
        /// </summary>
        /// <param name="deltaTime">Длительность очередного физического шага в секундах.</param>
        private void OnTick(float deltaTime)
        {
            if (_index == null) return;

            // Поиск требует сравнения каждой пары «боец — противник». Общий таймер ограничивает частоту
            // этих проходов, а не число выстрелов. Остаток времени не переносится.
            _searchTimer += deltaTime;
            if (_searchTimer < SearchInterval) return;
            _searchTimer = 0f;

            // Берём представления текущих списков без копирования. При пустом списке врагов всё равно нужно
            // обойти бойцов, чтобы снять прежние разрешения на стрельбу.
            var units = _index.Units.Items;
            var enemies = _index.Enemies.Items;

            if (units.Count == 0) return;

            Unit leader = _units != null ? _units.MainUnit : null;
            for (int i = 0; i < units.Count; i++)
            {
                // Управляемый боец целится только вводом игрока через LeaderAimController; автонаведение
                // не должно перебивать его поворот и выставлять флаг цели.
                Unit unit = units[i];
                if (unit == null) continue;
                if (unit == leader || unit.IsPlayerControlled)
                {
                    unit.HasTarget = false;
                    continue;
                }
                Aim(unit, enemies);
            }
        }

        /// <summary>
        /// Ищет противника строго внутри радиуса бойца, выставляет <see cref="Unit.HasTarget"/> и делает один
        /// шаг поворота к цели либо к углу покоя.
        /// </summary>
        /// <param name="unit">Проверяемый боец; отсутствующие и погибшие пропускаются.</param>
        /// <param name="enemies">Текущее содержимое реестра противников.</param>
        private void Aim(Unit unit, IReadOnlyList<Enemy> enemies)
        {
            if (unit == null || !unit.IsAlive) return;

            // В качестве начальной границы используем квадрат радиуса. Дальше он только уменьшается,
            // поэтому достаточно одного прохода без сортировки.
            float sqrRadius = unit.Config.FindEnemyRadius * unit.Config.FindEnemyRadius;
            Vector3 unitPos = unit.transform.position;
            
            Enemy nearestEnemy = null;
            float minSqrDistance = sqrRadius;

            for (int i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                if (enemy == null || !enemy.IsAlive) continue;

                // Учитываем все три координаты. Строгое сравнение отбрасывает точку на границе и сохраняет
                // первого кандидата при равных расстояниях.
                float sqrDist = (enemy.transform.position - unitPos).sqrMagnitude;
                
                if (sqrDist < minSqrDistance)
                {
                    minSqrDistance = sqrDist;
                    nearestEnemy = enemy;
                }
            }

            // Проверки видимости здесь нет. Даже при наличии цели модель может ещё поворачиваться, а на
            // пути фактического луча может оказаться препятствие.
            if (nearestEnemy != null)
            {
                unit.HasTarget = true;
                unit.FaceTowards(nearestEnemy.transform.position);
            }
            else
            {
                unit.HasTarget = false;
                unit.ResetFacing();
            }
        }

        /// <summary>
        /// Отписывает поиск от физического цикла и освобождает ссылку на индекс, не очищая сами реестры.
        /// </summary>
        public void Dispose()
        {
            if (_loop != null) _loop.FixedUpdated -= OnTick;
            _loop = null;
            _index = null;
            _units = null;
        }

        /// <summary>Останавливает планирование поиска при уничтожении компонента.</summary>
        private void OnDestroy() => Dispose();
    }
}