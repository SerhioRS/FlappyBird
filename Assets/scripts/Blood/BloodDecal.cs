using Game.Core.Pooling;
using UnityEngine;

namespace Game.Blood
{
    /// <summary>
    /// Одна временная отметка на поверхности. Объект переиспользуется: при размещении спавнер передаёт ему
    /// пул, материал, масштаб и время жизни, после чего декаль сама анимирует появление и растворение.
    /// </summary>
    /// <remarks>
    /// Цвет, сид шума и степень растворения пишутся в <see cref="MaterialPropertyBlock"/>, поэтому все
    /// экземпляры используют один общий материал и не создают копий при каждой выдаче.
    /// </remarks>
    public sealed class BloodDecal : MonoBehaviour
    {
        /// <summary>Тинт пятна; у каждой декали слегка свой оттенок.</summary>
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        /// <summary>Сдвиг процедурного шума, чтобы пятна растворялись по-разному.</summary>
        private static readonly int SeedId = Shader.PropertyToID("_Seed");
        /// <summary>Порог растворения от 0 до 1.</summary>
        private static readonly int DissolveId = Shader.PropertyToID("_Dissolve");

        /// <summary>Длительность упругого появления пятна в секундах.</summary>
        private const float GrowDuration = 0.16f;

        /// <summary>Пул текущей выдачи. Пустая ссылка означает, что автоматический возврат не запланирован.</summary>
        private PrefabPool<BloodDecal> _pool;
        /// <summary>Кэшированный рендерер префаба; у круга это спрайт.</summary>
        private Renderer _renderer;
        /// <summary>Общий блок свойств, чтобы не выделять его на каждый кадр.</summary>
        private MaterialPropertyBlock _block;

        /// <summary>
        /// Абсолютное значение <c>Time.time</c> в секундах, начиная с которого отметка подлежит возврату.
        /// </summary>
        private float _dieAt;
        /// <summary>Полный срок текущей выдачи, нужный для расчёта появления и затухания.</summary>
        private float _lifetime;
        /// <summary>Масштаб, к которому пятно приходит после короткого появления.</summary>
        private Vector3 _targetScale;
        /// <summary>Последняя записанная степень растворения, чтобы не трогать рендерер без изменений.</summary>
        private float _dissolve = -1f;
        /// <summary>Сколько секунд длится растворение в конце жизни.</summary>
        private float _fadeDuration;
        /// <summary>Пятно уже начало растворяться и больше не растёт.</summary>
        private bool _released;

        /// <summary>Один раз кэширует рендерер и блок свойств.</summary>
        private void Awake()
        {
            _renderer = GetComponent<Renderer>();
            _block = new MaterialPropertyBlock();
        }

        /// <summary>
        /// Назначает владельца, материал, масштаб и срок завершения текущей выдачи. Положение и поворот уже
        /// выставлены спавнером.
        /// </summary>
        /// <param name="pool">Пул, из которого спавнер получил этот компонент.</param>
        /// <param name="lifetime">Срок показа в игровых секундах, отсчитываемый с момента инициализации.</param>
        /// <param name="material">Общий материал процедурного пятна; пустая ссылка оставляет прежний.</param>
        /// <param name="scale">Целевой размер пятна по осям X и Y.</param>
        /// <param name="tint">Индивидуальный оттенок крови.</param>
        public void Init(PrefabPool<BloodDecal> pool, float lifetime, Material material, float scale, Color tint)
        {
            _pool = pool;
            _released = false;
            _lifetime = Mathf.Max(lifetime, 0.05f);
            _dieAt = Time.time + _lifetime;
            _fadeDuration = Mathf.Clamp(_lifetime * 0.35f, 0.6f, 2.5f);
            _targetScale = new Vector3(scale, scale, 1f);
            _dissolve = -1f;

            // Начинаем меньше цели: короткий рост читается как свежий брызг, а не как готовая наклейка.
            transform.localScale = _targetScale * 0.55f;

            if (_renderer == null) _renderer = GetComponent<Renderer>();
            if (_block == null) _block = new MaterialPropertyBlock();
            if (_renderer == null) return;

            if (material != null) _renderer.sharedMaterial = material;

            // SpriteRenderer может держать в своём блоке текстуру и флипы. Читаем текущий блок и дополняем
            // его, а не затираем служебные значения спрайта.
            _renderer.GetPropertyBlock(_block);
            _block.SetColor(ColorId, tint);
            _block.SetFloat(SeedId, Random.Range(0f, 10f));
            _block.SetFloat(DissolveId, 0f);
            _renderer.SetPropertyBlock(_block);
        }

        /// <summary>Растит пятно в начале жизни, растворяет его в конце и возвращает в пул по таймеру.</summary>
        private void Update()
        {
            if (_released) return;
            if (_pool == null) return;

            float remaining = _dieAt - Time.time;
            if (remaining <= 0f)
            {
                Release();
                return;
            }

            float age = _lifetime - remaining;

            if (age < GrowDuration)
            {
                float progress = Mathf.Clamp01(age / GrowDuration);
                // Быстрый старт и мягкое торможение: пятно «выплёвывается» на поверхность.
                float ease = 1f - Mathf.Pow(1f - progress, 3f);
                transform.localScale = Vector3.LerpUnclamped(_targetScale * 0.55f, _targetScale, ease);
            }
            else if (transform.localScale != _targetScale)
            {
                transform.localScale = _targetScale;
            }

            if (_renderer == null || _block == null) return;

            // Растворение идёт только в последней части жизни; до этого блок свойств не трогаем.
            float dissolve = remaining < _fadeDuration ? 1f - remaining / _fadeDuration : 0f;
            if (Mathf.Abs(dissolve - _dissolve) < 0.01f) return;

            _dissolve = dissolve;
            _block.SetFloat(DissolveId, dissolve);
            _renderer.SetPropertyBlock(_block);
        }

        /// <summary>Забывает владельца при выключении. Само выключение повторно не вызывает возврат в пул.</summary>
        private void OnDisable()
        {
            _pool = null;
            _released = true;
        }

        /// <summary>
        /// Возвращает компонент в исходный пул и снимает возможность повторного возврата до следующего
        /// <see cref="Init"/>.
        /// </summary>
        private void Release()
        {
            // Сохраняем адресата в локальной переменной и сначала сбрасываем поле. Release выключит объект
            // и тем самым синхронно вызовет OnDisable.
            PrefabPool<BloodDecal> pool = _pool;
            _pool = null;
            _released = true;
            if (pool != null) pool.Release(this);
        }
    }
}
