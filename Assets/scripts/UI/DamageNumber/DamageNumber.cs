using System.Collections.Generic;
using Game.Core.Entities;
using Game.Core.Events;
using Game.Events;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.DamageNumber
{
    /// <summary>
    /// Слушает сообщения об уроне и создаёт для каждого принятого сообщения временную надпись в UI Toolkit.
    /// Точку в мире проецирует один раз, затем анимирует положение, размер и прозрачность уже в координатах
    /// панели.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class DamageNumberUIManager : MonoBehaviour
    {
        /// <summary>Общий USS-класс для абсолютного позиционирования и оформления чисел.</summary>
        private const string BaseClass = "damage-number";
        /// <summary>Дополнительный USS-класс выделенного попадания.</summary>
        private const string CriticalClass = "damage-critical";

        /// <summary>Полное время жизни надписи в игровых секундах.</summary>
        [SerializeField, Min(0.1f)] private float _duration = 0.9f;

        /// <summary>Итоговый подъём по вертикали в координатах панели.</summary>
        [SerializeField, Min(0f)] private float _riseDistance = 90f;

        /// <summary>Максимальный модуль случайного бокового отклонения за всё время показа.</summary>
        [SerializeField, Min(0f)] private float _driftRange = 45f;

        /// <summary>Начальный масштаб обычного числа относительно его размера по стилю.</summary>
        [SerializeField, Min(0.1f)] private float _startScale = 1.8f;

        /// <summary>Предел одновременно анимируемых надписей. Новые события сверх лимита пропускаются.</summary>
        [SerializeField, Min(1)] private int _maxActive = 64;

        /// <summary>Корневой элемент документа, в который добавляются новые надписи.</summary>
        private VisualElement _root;
        /// <summary>Камера, полученная один раз при подключении интерфейса.</summary>
        private Camera _camera;
        /// <summary>Шина для подписки и последующей отписки от запросов на числа урона.</summary>
        private IEventBus _events;

        /// <summary>Надписи, которым ещё нужно обновлять стили или которые пора убрать с панели.</summary>
        private readonly List<Active> _active = new();

        /// <summary>
        /// Состояние одной анимации в координатах панели. Не хранит ссылку на цель, которая за время показа
        /// может уже вернуться в пул.
        /// </summary>
        private sealed class Active
        {
            /// <summary>Временная метка, которой назначаются стили и которую нужно удалить из дерева.</summary>
            public Label Element;
            /// <summary>Проекция события на момент появления, без смещения от последующего движения камеры.</summary>
            public Vector2 StartPos;
            /// <summary>Знаковое горизонтальное смещение, выбранное один раз на весь срок жизни.</summary>
            public float DriftX;
            /// <summary>Накопленные игровые секунды с начала анимации.</summary>
            public float Elapsed;
            /// <summary>Исходный масштаб с поправкой на критическое попадание.</summary>
            public float StartScale;
        }

        /// <summary>Получает доступ к экранной панели и камере, затем подписывается на сообщения об уроне.</summary>
        /// <param name="events">Шина, на которой публикуют данные бойцы и обработчик попаданий.</param>
        /// <param name="cameras">Провайдер камеры для начальной проекции каждой надписи.</param>
        public void Compose(IEventBus events, ICameraProvider cameras)
        {
            _events = events;
            _camera = cameras.Camera;
            _root = GetComponent<UIDocument>().rootVisualElement;

            _events.Subscribe<DamageNumberEvent>(OnDamageNumber);
        }

       /// <summary>
       /// Прекращает приём событий и удаляет все активные метки, не дожидаясь истечения их индивидуальных
       /// таймеров.
       /// </summary>
       private void OnDisable()
        {
            _events?.Unsubscribe<DamageNumberEvent>(OnDamageNumber);

            // Очищаем обе стороны: удаление записей из списка само по себе не исключило бы добавленные
            // Label из визуального дерева UIDocument.
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                _active[i].Element?.RemoveFromHierarchy();
            }
            _active.Clear();
        }

        /// <summary>
        /// Фильтрует событие по доступности панели, лимиту и глубине точки, создаёт текст и запоминает начало
        /// его анимации.
        /// </summary>
        /// <param name="e">Мировая точка, число для округления и готовый признак выделения.</param>
        private void OnDamageNumber(DamageNumberEvent e)
        {
            if (_camera == null || _root == null || _root.panel == null) return;
            // При всплеске событий уже показанные надписи остаются до конца анимации. Ограничиваем только
            // создание новых элементов, не обработку самого урона.
            if (_active.Count >= _maxActive) return;

            // Проверяем только знак глубины: координаты за боковыми границами экрана отдельно не
            // отсекаются.
            Vector3 screen = _camera.WorldToScreenPoint(e.Position);
            if (screen.z <= 0f) return;

            // Переводим мировую точку сразу в систему координат нужной панели. Размер панели может не
            // совпадать с разрешением игрового окна.
            Vector2 panelPos = RuntimePanelUtils.CameraTransformWorldToPanel(
                _root.panel, e.Position, _camera);

            // Округление относится только к надписи. Выделение определяется издателем сообщения: здесь не
            // повторяются проверка критического попадания или расчёт урона.
            string amountText = e.IsCritical 
                ? $"{Mathf.RoundToInt(e.Amount)}!" 
                : $"{Mathf.RoundToInt(e.Amount)}";

            var label = new Label(amountText);
            label.AddToClassList(BaseClass);
            
            if (e.IsCritical) 
            {
                label.AddToClassList(CriticalClass);
            }

            label.style.left = panelPos.x;
            label.style.top = panelPos.y;
            
            // Смещение в процентах от собственного размера центрирует и однозначное, и многозначное число
            // без ожидания расчёта ширины текста.
            label.style.translate = new Translate(Length.Percent(-50), Length.Percent(-50));

            _root.Add(label);

            // Направление дрейфа выбирается один раз, поэтому метка движется плавно. Выделенное число
            // начинает анимацию на 20% крупнее обычного.
            _active.Add(new Active
            {
                Element = label,
                StartPos = panelPos,
                DriftX = Random.Range(-_driftRange, _driftRange),
                Elapsed = 0f,
                StartScale = _startScale * (e.IsCritical ? 1.2f : 1f)
            });
        }

        

        /// <summary>
        /// Продвигает анимации на время кадра и удаляет завершённые метки. Все кривые используют одну
        /// относительную шкалу времени от 0 до 1.
        /// </summary>
        private void Update()
        {
            if (_active.Count == 0) return;

            float dt = Time.deltaTime;

            // Обход с конца позволяет удалить текущую запись без пропуска следующей. Удаляем и элемент из
            // дерева UI, и его состояние из списка.
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                Active n = _active[i];
                n.Elapsed += dt;
                float t = n.Elapsed / _duration;

                if (t >= 1f)
                {
                    n.Element.RemoveFromHierarchy();
                    _active.RemoveAt(i);
                    continue;
                }

                // Ease-out cubic: быстрый старт, плавное торможение
                float eased = 1f - Mathf.Pow(1f - t, 3f);

                // В координатах панели положительная Y направлена вниз, поэтому подъём вычитаем. По
                // горизонтали используем линейное время, по вертикали — замедление к концу.
                float y = n.StartPos.y - eased * _riseDistance;
                float x = n.StartPos.x + n.DriftX * t;

                // За первую четверть времени масштаб возвращается к единице и больше не меняется.
                // Перемещение и прозрачность продолжают анимацию независимо.
                float scaleT = Mathf.Clamp01(t * 4f);
                float scale = Mathf.Lerp(n.StartScale, 1f, scaleT);

                // Первые 15% времени надпись проявляется, до 60% полностью видна, оставшиеся 40% плавно
                // исчезает.
                float alpha;
                if (t < 0.15f)
                    alpha = t / 0.15f;
                else if (t < 0.6f)
                    alpha = 1f;
                else
                    alpha = 1f - (t - 0.6f) / 0.4f;

                n.Element.style.left = x;
                n.Element.style.top = y;
                n.Element.style.scale = new StyleScale(new Scale(new Vector2(scale, scale)));
                n.Element.style.opacity = alpha;
            }
        }
    }
}