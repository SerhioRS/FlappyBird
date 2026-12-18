using System;
using Game.Core.Combat;
using Game.Core.Entities;
using UnityEngine;
using UnityEngine.UIElements;
using Game.Core.Events; 
using Game.Events; 

namespace Game.UI.HealthBar
{
    /// <summary>
    /// Проецирует одну мировую точку в экранную панель и показывает текущую долю HP после изменения здоровья.
    /// Состав UXML ищется при привязке, заполнение обновляется по событиям, положение — в конце кадра.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class HealthBarView : MonoBehaviour
    {
        /// <summary>USS-класс внешнего блока полоски, используемый для поиска, а не имя элемента.</summary>
        private const string ContainerClassName = "health-container";
        /// <summary>USS-класс элемента, ширина которого показывает долю здоровья.</summary>
        private const string FillClassName = "line-fill";
        /// <summary>USS-класс подписи уровня над полоской.</summary>
        private const string LevelClassName = "level-label";

        /// <summary>Документ UI Toolkit на префабе. Должен содержать разметку полоски и настройки панели.</summary>
        [SerializeField] private UIDocument _document;

        /// <summary>Смещение точки привязки относительно позиции цели по мировым осям.</summary>
        [SerializeField] private Vector3 _worldOffset = new(0f, 1.3f, 0f);

        /// <summary>Глубина в координатах камеры, при которой масштаб полоски равен единице.</summary>
        [SerializeField, Min(0.1f)] private float _baseDistance = 15f;

        /// <summary>Текущая модель, от события <c>Changed</c> которой нужно отписаться при смене владельца.</summary>
        private Health _health;
        /// <summary>Владелец мировой точки, например трансформ противника.</summary>
        private Transform _target;
        /// <summary>Источник текущей камеры, проверяемый при проекции.</summary>
        private ICameraProvider _cameras;

        /// <summary>Блок, которому задаются видимость, абсолютная позиция и масштаб.</summary>
        private VisualElement _container;
        /// <summary>Полоса заполнения, у которой меняется только ширина в процентах.</summary>
        private VisualElement _fill;
        /// <summary>Подпись уровня над полоской.</summary>
        private Label _levelLabel;
        /// <summary>Показывается ли подпись уровня и полоска постоянно.</summary>
        private bool _hasLevel;
        /// <summary>После поражения полоски больше не показываются.</summary>
        private bool _isGameOver;

        /// <summary>Разрешение показывать неполное здоровье до наступления срока скрытия.</summary>
        private bool _isDamaged;

         /// <summary>Шина, на которой зарегистрирована реакция на поражение.</summary>
         private IEventBus _events;

        /// <summary>Сколько игровых секунд показывать неполное здоровье после последнего обновления.</summary>
        [SerializeField, Min(0f)] private float _hideAfterSeconds = 3f;  
        /// <summary>Момент скрытия в шкале <c>Time.time</c>, обновляемый при неполном запасе HP.</summary>
        private float _hideAt = float.MaxValue;

        /// <summary>
        /// Связывает представление с моделью, получает элементы документа и сразу отображает актуальную долю
        /// здоровья.
        /// </summary>
        /// <remarks>
        /// При смене модели старая подписка на <c>Health.Changed</c> и прежняя подписка на шину конца игры
        /// снимаются перед новой регистрацией.
        /// </remarks>
        /// <param name="target">Трансформ владельца здоровья.</param>
        /// <param name="health">Модель, из которой читается доля HP.</param>
        /// <param name="cameras">Провайдер камеры для экранной проекции.</param>
        /// <param name="events">Шина для скрытия полоски при поражении.</param>
        /// <param name="level">Уровень сущности; положительное значение включает постоянную подпись.</param>
        public void Attach(Transform target, Health health, ICameraProvider cameras,  IEventBus events, int level = 0)
        {
            // В момент создания полоски ResetTo уже мог завершиться. После подключения читаем модель явно,
            // иначе до следующего изменения заполнение осталось бы исходным из UXML.
            if(_health != null) _health.Changed -= OnHealthChanged;
            if (_events != null) _events.Unsubscribe<GameOverEvent>(OnGameOver);

            _health = health;
            _cameras = cameras;
            _target = target;
             _events = events;
            _isGameOver = false;

            if(_health != null)
            {
                _health.Changed += OnHealthChanged;
            }

            if (_container != null)
            {
                _container.pickingMode = PickingMode.Ignore;
            }

             if(_events != null)
            {
                _events.Subscribe<GameOverEvent>(OnGameOver);
            }

            // Запоминаем ссылки на контейнер и заливку до первого Refresh, чтобы ширину можно было
            // установить немедленно, без покадровых запросов Q.
            CacheElements();
            SetLevel(level);
            Refresh(health);
        }

        /// <summary>Обновляет подпись уровня над полоской. Нулевой уровень скрывает подпись.</summary>
        /// <param name="level">Новый абсолютный уровень сущности.</param>
        public void SetLevel(int level)
        {
            _hasLevel = level > 0;
            if (_levelLabel == null) return;

            _levelLabel.style.display = _hasLevel ? DisplayStyle.Flex : DisplayStyle.None;
            if (_hasLevel) _levelLabel.text = $"Ур. {level}";
        }

         /// <summary>Скрывает контейнер и отменяет текущее разрешение на показ, не выключая сам документ.</summary>
         /// <param name="e">Сигнал о том, что состав отряда опустел.</param>
         private void OnGameOver(GameOverEvent e)
        {
            // Одного изменения display недостаточно: при установленном флаге LateUpdate мог бы тут же
            // показать полоску снова.
            if (_document != null && _document.rootVisualElement != null)
            {
               SetVisible(false);
            }
            _isDamaged = false;
            _isGameOver = true;
        }

        /// <summary>Пересчитывает заполнение и длительность показа по локальному событию модели.</summary>
        /// <param name="health">Источник с уже обновлёнными значениями HP.</param>
        private void OnHealthChanged(Health health) => Refresh(health);

        /// <summary>Синхронизирует долю HP и момент скрытия. Не выполняет проекцию и не меняет саму модель.</summary>
        /// <param name="health">
        /// Модель, из которой берётся нормализованное здоровье; при <c>null</c> изменений нет.
        /// </param>
        public void Refresh(Health health)
        {
            if (health == null) return;

            SetPercent(health.Normalized);

            // Обновление при неполном здоровье заново запускает окно видимости, в том числе при частичном
            // лечении. Полное здоровье снимает разрешение на показ.
            if (health.Normalized < 1f)
            {
                _isDamaged = true;
                _hideAt = Time.time + _hideAfterSeconds;
            }
            else
            {
                _isDamaged = false;
            }
        }

        /// <summary>
        /// Отсоединяет локальный обработчик здоровья, снимает подписку на поражение и очищает ссылки для
        /// проекции. Не уничтожает объект.
        /// </summary>
        public void Detach()
        {
            // Модель переживает отдельную полоску при повторной выдаче врага. Убираем обратную ссылку из
            // Changed до обнуления полей представления.
            if (_health != null)
                _health.Changed -= OnHealthChanged;
            if (_events != null)
                _events.Unsubscribe<GameOverEvent>(OnGameOver);

            _health = null;
            _events = null;
            _target = null;
            _cameras = null;
            _container = null;
            _fill = null;
            _levelLabel = null;
            _hasLevel = false;
            _isDamaged = false;
        }

        /// <summary>Преобразует долю HP в процент ширины элемента заливки.</summary>
        /// <param name="normalized">
        /// Значение из модели; для UI ограничивается от 0 до 1 даже при снижении максимума HP.
        /// </param>
        private void SetPercent(float normalized)
        {
            if (_fill == null) return;

            _fill.style.width = Length.Percent(Mathf.Clamp01(normalized) * 100f);
        }

        /// <summary>
        /// Находит контейнер и заливку по классам, переводит контейнер в абсолютное позиционирование и
        /// изначально скрывает его.
        /// </summary>
        private void CacheElements()
        {
            if (_document == null) return;

            VisualElement root = _document.rootVisualElement;
            if (root == null) return;
             // Корень не должен забирать клики у других панелей. Ищем по USS-классу, поэтому одного
             // совпадения UXML-имени для заливки недостаточно.
             root.pickingMode = PickingMode.Ignore; 
            _container = root.Q<VisualElement>(className: ContainerClassName);
            _fill = root.Q<VisualElement>(className: FillClassName);
            _levelLabel = root.Q<Label>(className: LevelClassName);

            // Отсутствующий контейнер заменяется корнем документа. Для отсутствующей заливки такого
            // замещения нет: SetPercent просто пропустит запись.
            if (_container == null) _container = root;

            _container.style.position = Position.Absolute;
             _container.style.display = DisplayStyle.None;
        }

        /// <summary>
        /// Проверяет готовность панели и срок показа, отсеивает точки за камерой и привязывает видимую
        /// полоску к цели.
        /// </summary>
        private void LateUpdate()
        {
            Camera camera = _cameras?.Camera;
            if (_target == null || _container == null || _container.panel == null || camera == null) return;

            // После поражения полоски скрыты; уровень и неполное здоровье держат блок видимым.
            if (_isGameOver)
            {
                SetVisible(false);
                return;
            }
            bool damagedVisible = _isDamaged && Time.time <= _hideAt;
            if (!_hasLevel && !damagedVisible)
            {
                SetVisible(false);
                return;
            }

            // Мировое смещение не вращается вместе с моделью. Из результата WorldToScreenPoint дальше нужна
            // глубина для проверки стороны камеры и масштаба.
            Vector3 worldPosition = _target.position + _worldOffset;
            Vector3 screenPosition = camera.WorldToScreenPoint(worldPosition);

            // Отрицательная глубина означает точку позади камеры. Одних координат X и Y недостаточно, чтобы
            // отличить её от видимой точки.
            if (screenPosition.z <= 0f)
            {
                SetVisible(false);
                return;
            }

            SetVisible(true);
            Reposition(camera, worldPosition, screenPosition);
        }

        /// <summary>Переключает участие контейнера в отображении панели без создания нового элемента.</summary>
        /// <param name="visible">
        /// <c>true</c> включает режим <c>Flex</c>, <c>false</c> исключает блок из раскладки через
        /// <c>None</c>.
        /// </param>
        private void SetVisible(bool visible)
        {
            if (_container == null) return;
            _container.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>
        /// Помещает нижнюю середину полоски в проекцию мировой точки и подбирает масштаб по глубине.
        /// </summary>
        /// <param name="camera">Камера, получившая экранные координаты.</param>
        /// <param name="worldPosition">Положение владельца с учтённым смещением.</param>
        /// <param name="screenPosition">
        /// Проекция той же точки, компонент Z которой задаёт глубину перед камерой.
        /// </param>
        private void Reposition(Camera camera, Vector3 worldPosition, Vector3 screenPosition)
        {
            // Координаты экрана и панели могут иметь разный масштаб из-за PanelSettings. Используем
            // преобразование для конкретной панели, а не копируем экранные пиксели напрямую.
            Vector2 panelPosition = RuntimePanelUtils.CameraTransformWorldToPanel(
                _container.panel,
                worldPosition,
                camera);

            // При первом показе раскладка ещё может не вычислить размеры. Подставляем временные значения и
            // на следующем кадре читаем реальную ширину и высоту.
            float width = Resolve(_container.resolvedStyle.width, 100f);
            float height = Resolve(_container.resolvedStyle.height, 15f);

            _container.style.left = panelPosition.x - width * 0.5f;
            _container.style.top = panelPosition.y - height;

            // Чем дальше цель, тем меньше полоска. Нижняя граница знаменателя защищает от деления на почти
            // ноль, а итоговый масштаб ограничен диапазоном 0,1–2.
            float distanceScale = Mathf.Clamp(_baseDistance / Mathf.Max(screenPosition.z, 0.1f), 0.1f, 2f);
            _container.style.scale = new StyleScale(new Scale(new Vector2(distanceScale, distanceScale)));
        }

        /// <summary>Выбирает размер для кадра, в котором раскладка UI Toolkit могла ещё не завершиться.</summary>
        /// <param name="value">Значение из <c>resolvedStyle</c>.</param>
        /// <param name="fallback">Размер на время отсутствия валидного измерения.</param>
        /// <returns>Запасной размер для <c>NaN</c> или нуля, иначе измеренное значение.</returns>
        private static float Resolve(float value, float fallback) =>
            float.IsNaN(value) || value == 0f ? fallback : value;

        /// <summary>Отсоединяет полоску от модели и цели при выключении документа.</summary>
        private void OnDisable() => Detach();
    }
}
