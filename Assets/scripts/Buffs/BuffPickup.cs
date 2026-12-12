using System;
using Game.Configs;
using Game.Core.Entities;
using Game.Core.Events;
using Game.Events;
using Game.Units;
using UnityEngine;

namespace Game.Buffs
{
    /// <summary>
    /// Хранит изменяемый заряд одного предмета, перемещает его и ограничивает срок жизни. Подбор публикует
    /// снимок состояния, а применение эффекта и возврат в пул делегированы <see cref="BuffService"/>.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class BuffPickup : MonoBehaviour
    {
        /// <summary>Источник диапазона заряда, шага за попадание, скорости и времени жизни.</summary>
        [SerializeField] private BuffConfig _config;

        /// <summary>Шина для отправки факта подбора в текущую сессию.</summary>
        private IEventBus _events;
        /// <summary>Реестр, позволяющий отличить коллайдер бойца от врага или окружения.</summary>
        private EntityRegistry<Unit> _units;
        /// <summary>Переданный сервисом способ убрать предмет из реестра и вернуть в пул.</summary>
        private Action<BuffPickup> _release;

        /// <summary>Текущий целый заряд со знаком, включая все изменения после появления.</summary>
        private int _score;
        /// <summary>Возраст текущей выдачи в игровых секундах.</summary>
        private float _timer;
        /// <summary>
        /// Логический признак незавершённой выдачи, отдельный от <c>GameObject.activeInHierarchy</c>.
        /// </summary>
        private bool _active;

        /// <summary>
        /// Накопленное значение, с которым предмет будет подобран. Может выйти за начальный диапазон конфига.
        /// </summary>
        public int Score => _score;

        /// <summary>
        /// Привязывает предмет к текущей сессии и начинает новую жизнь со случайным зарядом и нулевым
        /// возрастом.
        /// </summary>
        /// <param name="events">Шина для сообщения о подборе.</param>
        /// <param name="units">Реестр разрешённых сборщиков.</param>
        /// <param name="release">Обратный вызов сервиса для завершения жизни предмета.</param>
        public void Compose(IEventBus events, EntityRegistry<Unit> units, Action<BuffPickup> release)
        {
            _events = events;
            _units = units;
            _release = release;

            // Для целочисленного Random.Range верхний предел не входит в выборку. Прибавка единицы делает
            // MaxScore допустимым наравне с MinScore.
            _score = UnityEngine.Random.Range(_config.MinScore, _config.MaxScore + 1);
            _timer = 0f;
            _active = true;
        }

        /// <summary>
        /// Добавляет <c>ScorePerHit</c> за одно принятое пересечение с лучом. Не меняет таймер и не
        /// ограничивает новое значение сверху.
        /// </summary>
        public void OnShot() => _score += _config.ScorePerHit;

        /// <summary>
        /// Отсчитывает срок жизни. Пока он не истёк, перемещает предмет вдоль мировой +X с заданной
        /// скоростью.
        /// </summary>
        private void Update()
        {
            if (!_active) return;

            // Сначала проверяем срок, чтобы просроченный предмет не успел сделать ещё один шаг. Истечение
            // срока вызывает только возврат, без эффекта подбора.
            _timer += Time.deltaTime;
            if (_timer >= _config.Lifetime)
            {
                Deactivate();
                return;
            }

            // Прибавляем смещение, а не скорость Rigidbody: для независимости от частоты кадров умножаем
            // скорость на секунды текущего кадра.
            transform.position += Vector3.right * (_config.MoveSpeed * Time.deltaTime);
        }

        /// <summary>
        /// Принимает вход только зарегистрированного бойца, отправляет заряд с позицией и завершает текущую
        /// выдачу.
        /// </summary>
        /// <param name="other">Коллайдер вошедшего объекта; может находиться на дочерней части модели.</param>
        private void OnTriggerEnter(Collider other)
        {
            if (!_active) return;
            // Реестр поднимается по иерархии до владельца. Попадание луча не является входом в триггер и
            // само по себе не приводит к подбору.
            if (_units == null || !_units.TryGetOwner(other.gameObject, out _)) return;

            // Сначала публикуем значение и мировую точку. К моменту деактивации слушатели уже могли
            // изменить состав отряда или объявить поражение.
            _events?.Publish(new BuffCollectedEvent(_score, transform.position));
            Deactivate();
        }

       /// <summary>
       /// Исключает повторную обработку и вызывает переданный сервисом возврат. При отсутствии обработчика
       /// сообщает об ошибке и не выключает объект самостоятельно.
       /// </summary>
       private void Deactivate()
        {
            if (!_active) return;

            // Выставляем флаг до передачи управления внешнему коду. Последующие вызовы из таймера или
            // другого коллайдера не должны повторно возвращать этот экземпляр.
            _active = false;

            if (_release == null)
            {
                Debug.LogError("[Buff] _release == null — объект не скроется!", this);
                return;
            }

            Debug.Log($"[Buff] calling _release for {name}", this);
            _release.Invoke(this);
            Debug.Log($"[Buff] after _release: activeSelf = {gameObject.activeSelf}", this);
        }
    }
}
