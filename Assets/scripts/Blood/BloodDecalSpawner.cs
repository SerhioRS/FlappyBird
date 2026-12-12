using Game.Core.Entities;
using Game.Core.Events;
using Game.Core.Pooling;
using Game.Enemies;
using Game.Events;
using Game.Units;
using Game.World;
using UnityEngine;

namespace Game.Blood
{
    /// <summary>
    /// Связывает два разных момента: по событию попадания выпускает частицы, по фактическому контакту частицы
    /// с подходящей поверхностью размещает временную декаль.
    /// </summary>
    /// <remarks>
    /// Для второго этапа необходима система частиц со столкновениями и отправкой сообщений. Геометрия
    /// исходного луча не заменяет координаты контакта частицы.
    /// </remarks>
    public sealed class BloodDecalSpawner : MonoBehaviour
    {
        /// <summary>Ёмкость переиспользуемого буфера контактов с одним объектом.</summary>
        private const int MaxCollisionEvents = 16;
        /// <summary>Минимальная вертикальная составляющая нормали для размещения отметки.</summary>
        private const float UpNormalThreshold = 0.7f;
        /// <summary>Сдвиг от поверхности по нормали в единицах мира для уменьшения мерцания при отрисовке.</summary>
        private const float SurfaceOffset = 0.01f;

        /// <summary>Источник частиц и сведений об их столкновениях с окружением.</summary>
        [SerializeField] private ParticleSystem _particleSystem;

        /// <summary>Сколько игровых секунд отметка остаётся на поверхности до возврата в пул.</summary>
        [SerializeField] private float _decalLifeTime = 10f;

        /// <summary>Минимальная и максимальная величины одинакового масштаба по локальным осям X и Y.</summary>
        [SerializeField] private Vector2 _scaleRange = new(0.5f, 1.2f);

        /// <summary>Буфер контактов. На каждом вызове используются только реально заполненные элементы.</summary>
        private readonly ParticleCollisionEvent[] _collisionEvents =
            new ParticleCollisionEvent[MaxCollisionEvents];

        /// <summary>Реестры для исключения поверхностей, принадлежащих бойцам и врагам.</summary>
        private EntityIndex _index;
        /// <summary>Источник декалей; этот же объект каждая декаль запоминает для автоматического возврата.</summary>
        private PrefabPool<BloodDecal> _decalPool;

        /// <summary>Канал уведомлений о геометрии принятого попадания.</summary>
        private IEventBus _events;

        /// <summary>Передаёт зависимости и подключает выпуск частиц к общей шине событий.</summary>
        /// <param name="index">Индекс владельцев коллайдеров.</param>
        /// <param name="decalPool">Подготовленный пул объектов-отметок.</param>
        /// <param name="events">Шина с сообщениями <c>EntityHitEvent</c>.</param>
        public void Compose(EntityIndex index, PrefabPool<BloodDecal> decalPool, IEventBus events)
        {
            _index = index;
            _decalPool = decalPool;
            _events = events;

             _events.Subscribe<EntityHitEvent>(OnEntityHit);
        }

        /// <summary>Перемещает эмиттер в точку события, ориентирует по нормали и выпускает десять частиц.</summary>
        /// <param name="evt">Данные попадания. Этот обработчик не проверяет флаг <c>IsEnemy</c>.</param>
        private void OnEntityHit(EntityHitEvent evt)
        {
            if (_particleSystem == null) return;

            // Этот этап общий для попаданий по противнику и окружению. Точка, в которой появится отметка,
            // станет известна только после столкновения частицы.
            _particleSystem.transform.SetPositionAndRotation(
                evt.Point, 
                Quaternion.LookRotation(evt.Normal)
            );

            _particleSystem.Emit(10); 
        }

         /// <summary>
         /// Снимает подписку на новые попадания. Для подключения после отключения требуется повторный
         /// <see cref="Compose"/>.
         /// </summary>
         private void OnDisable()
        {
            if (_events != null)
                _events.Unsubscribe<EntityHitEvent>(OnEntityHit);
        }

       /// <summary>
       /// Получает контакты частиц с объектом, исключает зарегистрированных персонажей и проверяет каждую
       /// оставшуюся поверхность.
       /// </summary>
       /// <param name="other">Объект, с которым система частиц зарегистрировала столкновение.</param>
       private void OnParticleCollision(GameObject other)
        {
            Debug.Log($"1. Коллизия с: {other.name}");

            if (_particleSystem == null || other == null || _index == null || _decalPool == null) 
            {
                Debug.LogError($"2. Null! PS:{_particleSystem != null}, Other:{other != null}, Idx:{_index != null}, Pool:{_decalPool != null}");
                return;
            }

            // Проверка владельца охватывает дочерние коллайдеры. Если поверхность принадлежит персонажу,
            // все контакты текущего сообщения можно пропустить разом.
            if (_index.Enemies.TryGetOwner(other, out _) || _index.Units.TryGetOwner(other, out _)) 
            {
                Debug.Log("3. Попали в юнита/врага, игнорируем");
                return;
            }

            // Одно сообщение Unity может представлять несколько частиц. Запрашиваем подробности для этого
            // объекта и обходим только возвращённое число записей, не весь буфер.
            int count = _particleSystem.GetCollisionEvents(other, _collisionEvents);
            Debug.Log($"4. Количество событий: {count}");

            for (int i = 0; i < count; i++)
            {
                TrySpawnDecal(_collisionEvents[i]);
            }
        }

        /// <summary>
        /// Проверяет наклон поверхности, вычисляет положение и поворот в мире, выбирает масштаб и запускает
        /// отсчёт жизни одной отметки.
        /// </summary>
        /// <param name="collisionEvent">
        /// Данные отдельного контакта частицы, переданные по ссылке только для чтения.
        /// </param>
        private void TrySpawnDecal(in ParticleCollisionEvent collisionEvent)
        {
            Debug.Log($"5. Нормаль: {collisionEvent.normal.y}");
            
            // Принимаем поверхности, направленные достаточно вверх. На вертикальной стене Y близок к нулю,
            // а на горизонтальном полу — к единице.
            if (collisionEvent.normal.y < UpNormalThreshold) return;

            // Сдвигаем точку над поверхностью и совмещаем ось отметки с нормалью. Случайный поворот вокруг
            // локальной Z меняет рисунок, не меняя эту ось.
            Vector3 position = collisionEvent.intersection + collisionEvent.normal * SurfaceOffset;
            Quaternion rotation =  Quaternion.LookRotation(collisionEvent.normal) 
                          * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

            BloodDecal decal = _decalPool.Get();
            Debug.Log($"6. Декаль заспавнена в {position}"); 
            
            // Размер обновляем даже для экземпляра из пула. Одинаковый масштаб по X и Y сохраняет пропорции
            // текстуры, а Init задаёт новый срок жизни.
            decal.transform.SetPositionAndRotation(position, rotation);
            float scale = Random.Range(_scaleRange.x, _scaleRange.y);
            decal.transform.localScale = new Vector3(scale, scale, 1f);
            decal.Init(_decalPool, _decalLifeTime);
        }
    }
}