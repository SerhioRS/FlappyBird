using Game.Core.Entities;
using Game.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.MiniMap
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class MinimapController : MonoBehaviour
    {
        [Header("Настройки миникарты")]
        [SerializeField] private float _worldRadius = 25f; // Радиус обзора в метрах
        [SerializeField] private float _dotSize = 6f;      // Размер точек
        [SerializeField] private float _updateInterval = 0.05f; 

        private EntityIndex _entities;
        private Camera _camera;

        private VisualElement _minimapContainer;
        private MinimapDrawer _drawer;

        private float _timer;

        public void Compose(EntityIndex entities, Camera cam)
        {
            _entities = entities;
            _camera = cam;

            var root = GetComponent<UIDocument>().rootVisualElement;
            _minimapContainer = root.Q<VisualElement>("minimap-container");

            if (_minimapContainer == null)
            {
                Debug.LogError("Minimap container not found in UXML!");
                return;
            }

            _drawer = new MinimapDrawer();
            _drawer.style.flexGrow = 1; 
            _minimapContainer.Add(_drawer);
        }

        private void Update()
        {
            if (_entities == null || _drawer == null) return;

            _timer += Time.deltaTime;
            if (_timer < _updateInterval) return;
            _timer = 0f;

            // Если юнитов больше нет (все умерли), не обновляем миникарту
            if (_entities.Units.Items.Count == 0) return;
            
            Transform playerTransform = _entities.Units.Items[0].transform;

            // Передаем данные в Drawer
            _drawer.Entities = _entities;
            _drawer.Player = playerTransform;
            _drawer.Camera = _camera;
            _drawer.WorldRadius = _worldRadius;
            _drawer.DotSize = _dotSize;

            _drawer.MarkDirtyRepaint();
        }

        private class MinimapDrawer : VisualElement
        {
            public EntityIndex Entities;
            public Transform Player;
            public Camera Camera;
            public float WorldRadius;
            public float DotSize;

            public MinimapDrawer()
            {
                generateVisualContent += OnGenerateVisualContent;
            }

            private void OnGenerateVisualContent(MeshGenerationContext mgc)
            {
                if (Entities == null || Player == null || Camera == null) return;

                var painter = mgc.painter2D;
                Vector2 center = new Vector2(contentRect.width / 2f, contentRect.height / 2f);
                
                if (WorldRadius <= 0.01f) return;
                float scale = (contentRect.width / 2f) / WorldRadius;

                // 1. Рисуем Юнитов (Синие точки)
                DrawEntities(painter, Entities.Units.Items, center, scale, Color.cyan);

                // 2. Рисуем Врагов (Красные точки)
                DrawEntities(painter, Entities.Enemies.Items, center, scale, Color.red);

                // 3. Рисуем Игрока (Зеленая точка по центру)
                painter.fillColor = Color.green;
                painter.BeginPath();
                painter.Arc(center, DotSize * 1.5f, 0f, 360f);
                painter.Fill();
            }

            private void DrawEntities<T>(Painter2D painter, System.Collections.Generic.IReadOnlyList<T> entities, Vector2 center, float scale, Color color) where T : Component
            {
                if (entities == null) return;
                painter.fillColor = color;
                
                float camYaw = Camera.transform.eulerAngles.y;
                Quaternion rotation = Quaternion.Euler(0, -camYaw, 0);

                for (int i = 0; i < entities.Count; i++)
                {
                    var entity = entities[i];
                    
                    // ГЛАВНЫЙ ФИКС: Если объект мертв (null) или выключен (в пуле), мы его пропускаем
                    if (entity == null || !entity.gameObject.activeInHierarchy) continue;

                    Vector3 offset = entity.transform.position - Player.position;
                    Vector2 pos2D = new Vector2(offset.x, offset.z);

                    if (pos2D.magnitude > WorldRadius) continue;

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