using Game.Core.Entities;
using Game.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.Minimap
{

    /// <summary>
    /// Показывает отряд и противников относительно текущего лидера. Контроллер с заданным интервалом
    /// запрашивает перерисовку, а вложенный элемент UI Toolkit строит точки по данным реестров.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class MinimapController : MonoBehaviour
    {
        /// <summary>Горизонтальная дистанция в единицах мира от центра до края радара.</summary>
        [Header("Настройки миникарты")]
        [SerializeField] private float _worldRadius = 25f;

        /// <summary>Радиус обычной отметки в единицах панели, не диаметр и не радиус в мире.</summary>
        [SerializeField] private float _dotSize = 6f;

        /// <summary>Минимальное число игровых секунд между запросами перерисовки.</summary>
        [SerializeField] private float _updateInterval = 0.05f; 

        /// <summary>Общий индекс; отдельные списки маркеров между кадрами не поддерживаются.</summary>
        private EntityIndex _entities;
        /// <summary>Ориентир для поворота радара по горизонтальному углу обзора.</summary>
        private Camera _camera;

        /// <summary>Именованный элемент <c>minimap-container</c>, определяющий доступное место в документе.</summary>
        private VisualElement _minimapContainer;
        /// <summary>
        /// Элемент, рисующий точки за один проход без ьотделных объектов сцены для каждого маркера.
        /// </summary>
        private MinimapDrawer _drawer;

        /// <summary>Накопленная длительность кадров до следующей попытки обновить радар.</summary>
        private float _timer;

        /// <summary>
        /// Находит контейнер в UXML и добавляет в него рисующий элемент. При отсутствии контейнера выводит
        /// ошибку и прекращает настройку.
        /// </summary>
        /// <param name="entities">Индекс мира с текущими реестрами отряда и противников.</param>
        /// <param name="cam">Камера, по углу Y которой ориентируется карта.</param>
        public void Compose(EntityIndex entities, Camera cam)
        {
            _entities = entities;
            _camera = cam;

            // Поиск выполняется по имени элемента, не по имени USS-класса. Размеры контейнера должны быть
            // заданы разметкой или подключённым стилем.
            var root = GetComponent<UIDocument>().rootVisualElement;
            _minimapContainer = root.Q<VisualElement>("minimap-container");

            if (_minimapContainer == null)
            {
                Debug.LogError("Minimap container not found in UXML!");
                return;
            }

            // Дочерний элемент занимает свободное место родителя. Конкретные размеры для проекции читаются
            // только при построении графики, после расчёта раскладки.
            _drawer = new MinimapDrawer();
            _drawer.style.flexGrow = 1; 
            _minimapContainer.Add(_drawer);
        }

        /// <summary>
        /// Через указанный интервал передаёт слою рисования актуальную опору и параметры обзора, затем
        /// помечает его для перерисовки.
        /// </summary>
        private void Update()
        {
            if (_entities == null || _drawer == null) return;

            // За один кадр планируется не более одной перерисовки, даже если прошло несколько интервалов.
            // Фактическая генерация содержимого происходит в UI Toolkit.
            _timer += Time.deltaTime;
            if (_timer < _updateInterval) return;
            _timer = 0f;

            // При пустом реестре нет опоры, поэтому новый кадр карты не запрашивается. Этот выход сам по
            // себе не очищает и не скрывает прежнее изображение.
            if (_entities.Units.Items.Count == 0) return;
            
            // Читаем первого бойца заново, чтобы при смене лидера сместить центр без подписки на событие
            // смерти.
            Transform playerTransform = _entities.Units.Items[0].transform;

            // Передаём ссылки, а не копии координат всех участников. Фактические позиции будут прочитаны во
            // время отрисовки.
            _drawer.Entities = _entities;
            _drawer.Player = playerTransform;
            _drawer.Camera = _camera;
            _drawer.WorldRadius = _worldRadius;
            _drawer.DotSize = _dotSize;

            _drawer.MarkDirtyRepaint();
        }

        /// <summary>
        /// Строит содержимое радара средствами <c>Painter2D</c>. Плоскость XZ преобразуется в координаты
        /// панели с компенсацией поворота камеры вокруг Y.
        /// </summary>
        private class MinimapDrawer : VisualElement
        {
            /// <summary>Реестры, перечитываемые при генерации графики.</summary>
            public EntityIndex Entities;
            /// <summary>Трансформ текущего лидера, относительно которого вычисляются все смещения.</summary>
            public Transform Player;
            /// <summary>Источник угла поворота; позиция и наклон камеры на масштаб не влияют.</summary>
            public Camera Camera;
            /// <summary>Горизонтальная граница отображения сущностей, включая саму границу.</summary>
            public float WorldRadius;
            /// <summary>Радиус маркера. Для отметки лидера дополнительно умножается на 1,5.</summary>
            public float DotSize;

            /// <summary>
            /// Подключает построение векторного содержимого к запросу перерисовки элемента UI Toolkit.
            /// </summary>
            public MinimapDrawer()
            {
                generateVisualContent += OnGenerateVisualContent;
            }

            /// <summary>
            /// Вычисляет центр и масштаб карты и рисует группы в порядке наложения: отряд, противники, затем
            /// лидер поверх центра.
            /// </summary>
            /// <param name="mgc">Контекст текущей отрисовки с инструментом <c>Painter2D</c>.</param>
            private void OnGenerateVisualContent(MeshGenerationContext mgc)
            {
                if (Entities == null || Player == null || Camera == null) return;

                var painter = mgc.painter2D;
                Vector2 center = new Vector2(contentRect.width / 2f, contentRect.height / 2f);
                
                // Половина ширины панели соответствует заданному радиусу мира. Например, при доступной
                // ширине 200 и радиусе 25 одна мировая единица занимает 4 единицы панели.
                if (WorldRadius <= 0.01f) return;
                float scale = (contentRect.width / 2f) / WorldRadius;

                // Используются только реестры бойцов и противников. Бонусы и геометрия сцены на радар не
                // выводятся.
                DrawEntities(painter, Entities.Units.Items, center, scale, Color.cyan);

                DrawEntities(painter, Entities.Enemies.Items, center, scale, Color.red);

                // Первый боец уже был нарисован вместе с остальными. Более крупный зелёный круг поверх него
                // обозначает выбранную точку отсчёта.
                painter.fillColor = Color.green;
                painter.BeginPath();
                painter.Arc(center, DotSize * 1.5f, 0f, 360f);
                painter.Fill();
            }

            /// <summary>Рисует все активные компоненты одной группы внутри радиуса без учёта их высоты.</summary>
            /// <typeparam name="T">
            /// Тип компонента реестра. Для проекции достаточно <c>Transform</c> и активности объекта.
            /// </typeparam>
            /// <param name="painter">Инструмент текущего прохода UI Toolkit.</param>
            /// <param name="entities">Представление одного из реестров мира.</param>
            /// <param name="center">Локальный центр рисующего элемента.</param>
            /// <param name="scale">Единицы панели на одну единицу расстояния в мире.</param>
            /// <param name="color">Цвет заливки всех маркеров группы.</param>
            private void DrawEntities<T>(Painter2D painter, System.Collections.Generic.IReadOnlyList<T> entities, Vector2 center, float scale, Color color) where T : Component
            {
                if (entities == null) return;
                painter.fillColor = color;
                
                // Обратный поворот вокруг вертикали переводит мировые смещения в систему осей камеры.
                // Одинаковое вращение для всей группы вычисляется вне цикла.
                float camYaw = Camera.transform.eulerAngles.y;
                Quaternion rotation = Quaternion.Euler(0, -camYaw, 0);

                for (int i = 0; i < entities.Count; i++)
                {
                    var entity = entities[i];
                    
                    // Пропускаем уничтоженные и выключенные объекты, включая неактивных потомков. Проверка
                    // основана на активности в иерархии, а не на количестве HP.
                    if (entity == null || !entity.gameObject.activeInHierarchy) continue;

                    // Отбрасываем вертикаль до проверки расстояния: прыжок или разница высот не должны
                    // менять положение маркера или выводить его за край.
                    Vector3 offset = entity.transform.position - Player.position;
                    Vector2 pos2D = new Vector2(offset.x, offset.z);

                    if (pos2D.magnitude > WorldRadius) continue;

                    // В UI координата Y растёт вниз. Минус перед Z направляет движение вперёд к верхнему
                    // краю карты после компенсации поворота камеры.
                    Vector3 rotatedPos = rotation * new Vector3(pos2D.x, 0, pos2D.y);
                    Vector2 uiPos = center + new Vector2(rotatedPos.x, -rotatedPos.z) * scale;

                    painter.BeginPath();
                    painter.Arc(uiPos, DotSize, 0f, 360f);
                    painter.Fill();
                }
            }
        }
    }
}