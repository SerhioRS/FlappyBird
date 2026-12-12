using Game.Core.Entities;
using Game.Core.Events;
using Game.Core.Loop;
using Game.Core.Pooling;
using Game.Events;
using Game.Units;
using Game.World;
using UnityEngine;

namespace Game.Buffs
{
    /// <summary>
    /// Управляет временем появления предметов, их регистрацией и возвратом в пул. При подборе выбирает
    /// стратегию по знаку накопленного заряда, не изменяя состав отряда напрямую.
    /// </summary>
    /// <remarks>
    /// Таймер получает вызовы по делегату <c>IGameLoop</c>. Активность дочерних предметов в иерархии Unity
    /// отдельно зависит от активности объекта спавнера.
    /// </remarks>
    public sealed class BuffService : MonoBehaviour
    {
        /// <summary>Префаб предмета с <c>BuffConfig</c> и коллайдером для подбора.</summary>
        [SerializeField] private BuffPickup _buffPrefab;

        /// <summary>Минимальная задержка в секундах для случайных интервалов после первой выдачи.</summary>
        [SerializeField, Min(0f)] private float _intervalMin = 1f;

        /// <summary>Начальная задержка и верхняя граница последующих интервалов в игровых секундах.</summary>
        [SerializeField, Min(0.1f)] private float _intervalMax = 10f;

        /// <summary>Половина ширины полосы появления вдоль мировой оси Z.</summary>
        [SerializeField, Min(0f)] private float _spawnPointRangeZ = 2f;

        /// <summary>Реестр выданных бонусов. По нему обработчик попаданий распознаёт предметы.</summary>
        private EntityRegistry<BuffPickup> _registry;
        /// <summary>Список владельцев коллайдеров, которым разрешено подбирать предметы.</summary>
        private EntityRegistry<Unit> _units;
        /// <summary>Пул дочерних объектов спавнера, независимый от пула бойцов.</summary>
        private PrefabPool<BuffPickup> _pool;
        /// <summary>Канал для получения факта подбора с уже зафиксированным зарядом.</summary>
        private IEventBus _events;
        /// <summary>Источник кадрового времени для расписания появления.</summary>
        private IGameLoop _loop;

        /// <summary>Стратегия обработки строго положительного заряда.</summary>
        private IBuffEffect _positiveEffect;
        /// <summary>Стратегия обработки отрицательного значения, включая исходный знак.</summary>
        private IBuffEffect _negativeEffect;

        /// <summary>Секунды, накопленные до следующей попытки создать предмет.</summary>
        private float _timer;
        /// <summary>Длительность текущего ожидания, выбираемая один раз на цикл.</summary>
        private float _interval;

        /// <summary>
        /// Создаёт пул, выбирает первый интервал и связывает расписание и реакции на подбор с переданной
        /// сценой.
        /// </summary>
        /// <param name="events">Шина, которой будут пользоваться и сервис, и каждый выданный предмет.</param>
        /// <param name="loop">Источник кадровых тиков для расписания.</param>
        /// <param name="index">Реестры предметов и допустимых сборщиков.</param>
        /// <param name="positiveEffect">Действие для заряда выше нуля.</param>
        /// <param name="negativeEffect">Действие для заряда ниже нуля.</param>
        public void Compose(
            IEventBus events,
            IGameLoop loop,
            EntityIndex index,
            IBuffEffect positiveEffect,
            IBuffEffect negativeEffect
            )
        {
            Dispose();

            _events = events;
            _loop = loop;
            // Передаём предмету реестр бойцов, но регистрацию самих предметов оставляем сервису. Так
            // предмет не обязан знать о других бонусах или о своём пуле.
            _units = index.Units;
            _registry = index.Buffs;

            _positiveEffect = positiveEffect;
            _negativeEffect = negativeEffect;

            // Родитель экземпляров — этот объект. При выключенном спавнере делегат OnTick всё ещё может
            // вызываться, но дочерние объекты не станут активны в иерархии.
            _pool = new PrefabPool<BuffPickup>(_buffPrefab ,transform);
            // На первой сборке отсчёт начинается с максимальной задержки. Случайные интервалы выбираются в
            // OnTick только после достижения очередного порога.
            _interval = _intervalMax;

            _events.Subscribe<BuffCollectedEvent>(OnBuffCollected);
            _loop.Updated += OnTick;
        }

        /// <summary>
        /// Накапливает время до появления бонуса. По достижении порога выбирает следующее ожидание и делает
        /// одну попытку выдачи.
        /// </summary>
        /// <param name="deltaTime">Игровые секунды, прошедшие за кадр.</param>
        private void OnTick(float deltaTime)
        {
            _timer += deltaTime;
            if (_timer < _interval) return;

            // Случайное значение меняется один раз между выдачами, а не на каждом кадре. Излишек времени
            // длинного кадра отбрасывается.
            _timer = 0f;
            _interval = Random.Range(_intervalMin, _intervalMax);
            Spawn();
        }

        /// <summary>
        /// Выбирает мировую позицию на полосе вдоль Z, настраивает выданный предмет и делает его доступным
        /// обработчику попаданий.
        /// </summary>
        private void Spawn()
        {
            if (_pool == null || _buffPrefab == null) return;

            // Сохраняем мировые X и Y спавнера. Случайное смещение по Z задаёт дорожку, вдоль которой
            // предмет затем движется по X.
            Vector3 position = transform.position;
            position.z += Random.Range(-_spawnPointRangeZ, _spawnPointRangeZ);

            // Сначала сообщаем предмету начальные данные и способ возврата, только потом открываем доступ к
            // нему через реестр мира.
            BuffPickup pickup = _pool.Get();
            pickup.transform.position = position;
            pickup.Compose(_events, _units, OnPickupReleased);

            _registry.Add(pickup);
        }

        /// <summary>
        /// Передаёт заряд и место подбора ровно одной стратегии. Для нулевого заряда эффект не вызывается.
        /// </summary>
        /// <param name="collected">Снимок значения и позиции до возврата предмета в пул.</param>
        private void OnBuffCollected(BuffCollectedEvent collected)
        {
            // В отрицательную ветку передаётся исходное число со знаком. Перевод в количество удалений —
            // ответственность RemoveUnitsEffect.
            if (collected.Score > 0) _positiveEffect?.Apply(collected.Score, collected.Position);
            else if (collected.Score < 0) _negativeEffect?.Apply(collected.Score, collected.Position);
        }

        /// <summary>
        /// Снимает предмет с учёта до его деактивации. Один путь используется и при подборе, и при истечении
        /// времени.
        /// </summary>
        /// <param name="pickup">Предмет, который завершил свою текущую жизнь.</param>
        private void OnPickupReleased(BuffPickup pickup) {_registry.Remove(pickup); _pool.Release(pickup);}

        /// <summary>
        /// Отключает таймер и получение событий, возвращает выданные объекты без применения эффектов и
        /// очищает реестр бонусов.
        /// </summary>
        public void Dispose()
        {
            _events?.Unsubscribe<BuffCollectedEvent>(OnBuffCollected);
            if (_loop != null) _loop.Updated -= OnTick;

            // Здесь нет подбора и публикации BuffCollectedEvent: при разборке сцены нельзя менять отряд
            // из-за оставшихся в мире предметов.
            if (_registry != null && _pool != null)
            {
                for (int i = _registry.Items.Count - 1; i >= 0; i--)
                {
                    _pool.Release(_registry.Items[i]);
                }
            }

            // Выше объекты возвращены напрямую в пул, а не через OnPickupReleased. Поэтому записи реестра
            // удаляются одной операцией после обхода.
            _registry?.Clear();
            _events = null;
            _loop = null;
        }

        /// <summary>Выполняет отключение при уничтожении спавнера Unity.</summary>
        private void OnDestroy() => Dispose();
    }
}
