using Game.Core.Entities;
using Game.Units;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Отвечает за выбор направления движения одного врага. Удерживает выбранную цель, пока её модель жива.
    /// Атаки выполняет отдельная корутина <see cref="Enemy"/>, которая может выбрать другого бойца.
    /// </summary>
    public sealed class EnemyChaseBehaviour
    {
        /// <summary>Экземпляр, которому отправляются команды поворота и скорости.</summary>
        private readonly Enemy _enemy;
        /// <summary>Общий реестр бойцов для повторного поиска после потери цели.</summary>
        private readonly EntityRegistry<Unit> _units;
        /// <summary>Радиус первоначального захвата, не расстояние остановки и не предел преследования.</summary>
        private readonly float _searchRadius;

        /// <summary>Привязывает поведение к конкретной выдаче врага. До первого тика цель не назначается.</summary>
        /// <param name="enemy">Получатель команд.</param>
        /// <param name="units">Источник доступных бойцов.</param>
        /// <param name="searchRadius">
        /// Дистанция поиска; при неположительном значении реестр снимает ограничение.
        /// </param>
        public EnemyChaseBehaviour(Enemy enemy, EntityRegistry<Unit> units, float searchRadius)
        {
            _enemy = enemy;
            _units = units;
            _searchRadius = searchRadius;
        }

        /// <summary>Владелец поведения. По этой ссылке сервис снимает его с обновления при гибели.</summary>
        public Enemy Enemy => _enemy;

        /// <summary>
        /// Выбранный для преследования боец или <c>null</c>. Не гарантирует нахождения в радиусе атаки.
        /// </summary>
        public Unit Target { get; private set; }

        /// <summary>
        /// Выполняет один шаг преследования: актуализирует цель, запрашивает поворот и задаёт скорость
        /// движения.
        /// </summary>
        public void Tick()
        {
            if (_enemy == null) return;

            // Поворот и движение выполняются даже без цели: в этом случае враг возвращается к исходному
            // курсу и идёт вперёд.
            UpdateTarget();
            FaceTarget();
            Move();
        }

        /// <summary>Сохраняет живую цель либо ищет ближайшего доступного бойца в реестре.</summary>
        private void UpdateTarget()
        {
            // Не сравниваем расстояния повторно, если цель жива. Выход за радиус, появление более близкого
            // бойца и удаление без потери HP сами по себе не сбрасывают ссылку.
            if (Target != null && Target.IsAlive) return;

            Target = _units.FindNearest(_enemy.transform.position, _searchRadius, unit => unit.IsAlive);
        }

        /// <summary>
        /// Поворачивает врага к выбранному бойцу или возвращает к углу ожидания, если цель не найдена.
        /// </summary>
        private void FaceTarget()
        {
            if (Target == null)
            {
                _enemy.ResetFacing();
                return;
            }

            _enemy.LookAt(Target.transform.position);
        }

        /// <summary>
        /// Ведёт врага по плоскости XZ и останавливает в радиусе атаки. Коррекцию скорости по сложности и
        /// отбрасывание обрабатывает сам враг.
        /// </summary>
        private void Move()
        {
            if (Target == null)
            {
                // Без цели используем текущее направление модели. Оно может ещё меняться из-за ограниченной
                // скорости поворота.
                _enemy.SetVelocity(_enemy.transform.forward * _enemy.Config.MoveSpeed);
                return;
            }

            // Движение сравнивает горизонтальную дистанцию. Корутина атаки отдельно проверяет полную
            // трёхмерную дистанцию, поэтому остановка не означает автоматического урона.
            Vector3 offset = Target.transform.position - _enemy.transform.position;
            offset.y = 0f;
            float distance = offset.magnitude;
            if (distance <= _enemy.AttackRange)
            {
                // Даже нулевая команда проходит через SetVelocity: именно там отсчитывается оставшееся
                // время отбрасывания.
                _enemy.SetVelocity(Vector3.zero);
                return;
            }

            // Деление на расстояние даёт единичное направление. Положительный радиус остановки выше
            // исключает эту ветку при нулевой дистанции.
            _enemy.SetVelocity(offset / distance * _enemy.Config.MoveSpeed);
        }
    }
}
