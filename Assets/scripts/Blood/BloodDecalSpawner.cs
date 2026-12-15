using Game.Core.Entities;
using Game.Core.Events;
using Game.Core.Pooling;
using Game.Events;
using Game.World;
using UnityEngine;

namespace Game.Blood
{
    /// <summary>
    /// Размещает кровяные пятна по факту попадания и гибели. В отличие от прежнего пути через столкновения
    /// частиц, поверхность ищется отдельными лучами сразу в обработчике события.
    /// </summary>
    /// <remarks>
    /// Это даёт пятна и на полу, и на стенах, а также не зависит от того, долетела ли конкретная частица крови
    /// до геометрии. Число пятен ограничено покадровым бюджетом, чтобы смерть группы врагов не создавала
    /// сотни объектов за один кадр.
    /// </remarks>
    public sealed class BloodDecalSpawner : MonoBehaviour
    {
        /// <summary>Сдвиг от поверхности по нормали в единицах мира для уменьшения мерцания при отрисовке.</summary>
        private const float SurfaceOffset = 0.012f;
        /// <summary>Сколько пятен разрешено выдать за один кадр.</summary>
        private const int MaxDecalsPerFrame = 24;
        /// <summary>Высота, с которой ищется пол под точкой попадания или гибели.</summary>
        private const float FloorSearchHeight = 2.5f;
        /// <summary>Дальность поиска пола и стены.</summary>
        private const float FloorSearchDistance = 3.2f;
        /// <summary>Дальность поиска стены за противником вдоль направления выстрела.</summary>
        private const float WallSearchDistance = 1.6f;
        /// <summary>Ёмкость буфера для одного лучевого запроса.</summary>
        private const int HitBufferSize = 8;

        /// <summary>Сколько игровых секунд отметка остаётся на поверхности до возврата в пул.</summary>
        [SerializeField] private float _decalLifeTime = 10f;

        /// <summary>Минимальная и максимальная величина одинакового масштаба по локальным осям X и Y.</summary>
        [SerializeField] private Vector2 _decalScaleRange = new(0.35f, 0.9f);

        /// <summary>Реестры для исключения поверхностей, принадлежащих бойцам и врагам.</summary>
        private EntityIndex _index;
        /// <summary>Источник декалей; этот же объект каждая декаль запоминает для автоматического возврата.</summary>
        private PrefabPool<BloodDecal> _decalPool;
        /// <summary>Канал уведомлений о попаданиях и смертях.</summary>
        private IEventBus _events;

        /// <summary>Общий материал процедурных пятен, созданный в рантайме.</summary>
        private Material _decalMaterial;
        /// <summary>Буфер пересечений одного лучевого запроса.</summary>
        private readonly RaycastHit[] _hits = new RaycastHit[HitBufferSize];

        /// <summary>Кадр, для которого уже посчитан остаток бюджета.</summary>
        private int _budgetFrame = -1;
        /// <summary>Сколько ещё пятен можно выдать в текущем кадре.</summary>
        private int _budgetLeft;

        /// <summary>
        /// Передаёт зависимости, создаёт материал пятен и подключает обработчики к общей шине событий.
        /// </summary>
        /// <param name="index">Индекс владельцев коллайдеров.</param>
        /// <param name="decalPool">Подготовленный пул объектов-отметок.</param>
        /// <param name="events">Шина с сообщениями попадания и гибели.</param>
        public void Compose(EntityIndex index, PrefabPool<BloodDecal> decalPool, IEventBus events)
        {
            _index = index;
            _decalPool = decalPool;
            _events = events;
            _decalMaterial = CreateDecalMaterial();

            // Повторный Compose мог бы оставить старую подписку активной. Снимаем её до добавления новой.
            _events.Unsubscribe<EntityHitEvent>(OnEntityHit);
            _events.Unsubscribe<EnemyDiedEvent>(OnEnemyDied);
            _events.Subscribe<EntityHitEvent>(OnEntityHit);
            _events.Subscribe<EnemyDiedEvent>(OnEnemyDied);
        }

        /// <summary>
        /// Добавляет кровь на поверхность за противником и лужу под ним. Попадание в окружение пятен не
        /// создаёт: кровь появляется только там, где был ранен враг.
        /// </summary>
        /// <param name="evt">Точка, нормаль и направление выстрела.</param>
        private void OnEntityHit(EntityHitEvent evt)
        {
            if (!evt.IsEnemy || _decalPool == null) return;

            Vector3 direction = evt.Direction.sqrMagnitude > 0.0001f
                ? evt.Direction.normalized
                : evt.Normal.normalized;
            if (direction.sqrMagnitude < 0.0001f) direction = Vector3.forward;

            // Входное отверстие на теле противника не видно после возврата модели в пул, поэтому кровь
            // переносится на стену за целью и на пол под ней.
            Vector3 wallOrigin = evt.Point + direction * 0.05f;
            if (TryFindSurface(wallOrigin, direction, WallSearchDistance, out Vector3 wallPoint, out Vector3 wallNormal))
                SpawnDecal(wallPoint, wallNormal, Random.Range(0.8f, 1.2f));

            Vector3 floorOrigin = evt.Point + Vector3.up * 0.1f;
            if (TryFindSurface(floorOrigin, Vector3.down, FloorSearchDistance, out Vector3 floorPoint, out Vector3 floorNormal))
                SpawnDecal(floorPoint, floorNormal, Random.Range(0.6f, 1f));
        }

        /// <summary>
        /// Оставляет под телом крупную лужу и несколько мелких брызг вокруг. Позиция взята из события, потому
        /// что к моменту обработки противник уже может быть возвращён в пул.
        /// </summary>
        /// <param name="evt">Позиция гибели, сохранённая до возврата объекта.</param>
        private void OnEnemyDied(EnemyDiedEvent evt)
        {
            if (_decalPool == null) return;

            SpawnDeathPool(evt.Position);
        }

        /// <summary>Ищет пол под указанной точкой и раскладывает несколько пятен разного размера.</summary>
        /// <param name="position">Мировая позиция гибели.</param>
        private void SpawnDeathPool(Vector3 position)
        {
            for (int i = 0; i < 4; i++)
            {
                Vector3 spread = new(
                    Random.Range(-0.7f, 0.7f),
                    0f,
                    Random.Range(-0.7f, 0.7f));
                Vector3 origin = position + spread + Vector3.up * FloorSearchHeight;

                if (!TryFindSurface(origin, Vector3.down, FloorSearchHeight + FloorSearchDistance,
                        out Vector3 point, out Vector3 normal))
                    continue;

                float scale = i == 0 ? Random.Range(1.4f, 1.9f) : Random.Range(0.7f, 1.15f);
                SpawnDecal(point, normal, scale);
            }
        }

        /// <summary>
        /// Выдаёт декаль из пула, выставляет положение, поворот, масштаб и оттенок. При исчерпанном бюджете
        /// кадра пятно не создаётся.
        /// </summary>
        /// <param name="point">Точка на поверхности.</param>
        /// <param name="normal">Нормаль поверхности.</param>
        /// <param name="scaleMultiplier">Множитель к случайному базовому размеру.</param>
        private void SpawnDecal(Vector3 point, Vector3 normal, float scaleMultiplier)
        {
            if (!ConsumeBudget()) return;

            Vector3 safeNormal = normal.sqrMagnitude > 0.0001f ? normal.normalized : Vector3.up;
            BloodDecal decal = _decalPool.Get();
            if (decal == null) return;

            // Ось Z совмещается с нормалью, случайный поворот вокруг неё меняет рисунок. Shader рисует обе
            // стороны, поэтому направление обхода вершин не важно.
            Quaternion rotation = Quaternion.LookRotation(safeNormal) *
                                  Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

            float scale = Random.Range(_decalScaleRange.x, _decalScaleRange.y) * scaleMultiplier;
            Color tint = Color.Lerp(Color.white, new Color(0.9f, 0.55f, 0.55f, 1f), Random.value * 0.5f);

            decal.transform.SetPositionAndRotation(point + safeNormal * SurfaceOffset, rotation);
            decal.Init(
                _decalPool,
                _decalLifeTime * Random.Range(0.85f, 1.15f),
                _decalMaterial,
                scale,
                tint);
        }

        /// <summary>
        /// Ищет ближайшее допустимое пересечение луча, пропуская триггеры и коллайдеры бойцов и врагов.
        /// </summary>
        /// <param name="origin">Начало луча.</param>
        /// <param name="direction">Нормализованное направление.</param>
        /// <param name="distance">Дальность запроса.</param>
        /// <param name="point">Найденная точка поверхности.</param>
        /// <param name="normal">Нормаль найденной поверхности.</param>
        /// <returns><c>true</c>, если подходящая поверхность найдена.</returns>
        private bool TryFindSurface(
            Vector3 origin, Vector3 direction, float distance,
            out Vector3 point, out Vector3 normal)
        {
            point = origin;
            normal = -direction;

            int count = Physics.RaycastNonAlloc(
                origin, direction, _hits, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            float closest = float.MaxValue;
            bool found = false;

            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = _hits[i];
                if (hit.collider == null || hit.distance >= closest) continue;

                // Луч может начаться внутри модели противника. Такие поверхности не годятся для пятна.
                if (_index != null &&
                    (_index.Enemies.TryGetOwner(hit.collider.gameObject, out _) ||
                     _index.Units.TryGetOwner(hit.collider.gameObject, out _)))
                    continue;

                closest = hit.distance;
                point = hit.point;
                normal = hit.normal;
                found = true;
            }

            return found;
        }

        /// <summary>Списывает одно пятно с покадрового бюджета.</summary>
        /// <returns><c>false</c>, если лимит кадра уже исчерпан.</returns>
        private bool ConsumeBudget()
        {
            if (_budgetFrame != Time.frameCount)
            {
                _budgetFrame = Time.frameCount;
                _budgetLeft = MaxDecalsPerFrame;
            }

            if (_budgetLeft <= 0) return false;
            _budgetLeft--;
            return true;
        }

        /// <summary>
        /// Создаёт общий материал пятен из пользовательского шейдера. Если шейдер ещё не импортирован,
        /// возвращает <c>null</c>, и декали остаются с материалом префаба.
        /// </summary>
        /// <returns>Новый материал или <c>null</c>.</returns>
        private Material CreateDecalMaterial()
        {
            Shader shader = Shader.Find("Game/BloodSplat");
            if (shader == null) return null;

            var material = new Material(shader)
            {
                name = "Runtime BloodSplat",
                hideFlags = HideFlags.DontSave
            };

            // Тинт из текстуры уже красный, поэтому общий цвет близок к белому. Тёмная кромка включается
            // только при растворении.
            material.SetColor("_Color", Color.white);
            material.SetColor("_EdgeColor", new Color(0.06f, 0f, 0f, 1f));
            material.SetFloat("_Wetness", 0.6f);
            material.SetFloat("_EdgeWidth", 0.16f);
            return material;
        }

        /// <summary>Снимает подписку на новые попадания.</summary>
        private void OnDisable()
        {
            if (_events != null)
            {
                _events.Unsubscribe<EntityHitEvent>(OnEntityHit);
                _events.Unsubscribe<EnemyDiedEvent>(OnEnemyDied);
            }
        }

        /// <summary>Уничтожает созданный в рантайме материал вместе с владельцем.</summary>
        private void OnDestroy()
        {
            if (_decalMaterial != null) Destroy(_decalMaterial);
        }
    }
}
