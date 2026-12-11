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
    /// Полоска здоровья над объектом. Три обязанности строго разделены:
    /// построение UI один раз, проекция мира в экран и отрисовка значения.
    /// Никаких Q&lt;&gt;()-поисков в рантайме — элементы кэшируются.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class HealthBarView : MonoBehaviour
    {
        private const string ContainerClassName = "health-container";
        private const string FillClassName = "line-fill";

        [SerializeField] private UIDocument _document;
        [SerializeField] private Vector3 _worldOffset = new(0f, 1.3f, 0f);
        [SerializeField, Min(0.1f)] private float _baseDistance = 15f;

        private Health _health;
        private Transform _target;
        private ICameraProvider _cameras;

        private VisualElement _container;
        private VisualElement _fill;

        private bool _isDamaged;

         private IEventBus _events;

        [SerializeField, Min(0f)] private float _hideAfterSeconds = 3f;  
        private float _hideAt = float.MaxValue;

        /// <summary>
        /// Привязывает полоску к здоровью и к трансформу его владельца.
        /// </summary>
        public void Attach(Transform target, Health health, ICameraProvider cameras,  IEventBus events)
        {
            if(_health != null) _health.Changed -= OnHealthChanged;

            _health = health;
            _cameras = cameras;
            _target = target;
             _events = events;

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
                _events.Subscribe<GameOverEvent>(OnGameOver); // <--- ПОДПИСЫВАЕМСЯ
            }

            CacheElements();
            Refresh(health);
        }

         private void OnGameOver(GameOverEvent e)
        {
            // Полностью скрываем документ
            if (_document != null && _document.rootVisualElement != null)
            {
               SetVisible(false);
            }
            _isDamaged = false; // Останавливаем логику обновления
        }

        private void OnHealthChanged(Health health) => Refresh(health);

        public void Refresh(Health health)
        {
            if (health == null) return;

            SetPercent(health.Normalized);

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

        public void Detach()
        {
            if (_health != null)
                _health.Changed -= OnHealthChanged;

            _health = null;
            _target = null;
            _cameras = null;
            _container = null;
            _fill = null;
            _isDamaged = false;
        }

        private void SetPercent(float normalized)
        {
            if (_fill == null) return;

            _fill.style.width = Length.Percent(Mathf.Clamp01(normalized) * 100f);
        }

        private void CacheElements()
        {
            if (_document == null) return;

            VisualElement root = _document.rootVisualElement;
            if (root == null) return;
             root.pickingMode = PickingMode.Ignore; 
            _container = root.Q<VisualElement>(className: ContainerClassName);
            _fill = root.Q<VisualElement>(className: FillClassName);

            if (_container == null) _container = root;

            _container.style.position = Position.Absolute;
             _container.style.display = DisplayStyle.None;
        }

        private void LateUpdate()
        {
            Camera camera = _cameras?.Camera;
            if (_target == null || _container == null || _container.panel == null || camera == null) return;

             if (!_isDamaged || Time.time > _hideAt)
            {
                SetVisible(false);
                return;
            }

            Vector3 worldPosition = _target.position + _worldOffset;
            Vector3 screenPosition = camera.WorldToScreenPoint(worldPosition);

            if (screenPosition.z <= 0f)
            {
                SetVisible(false);
                return;
            }

            SetVisible(true);
            Reposition(camera, worldPosition, screenPosition);
        }

        private void SetVisible(bool visible)
        {
            if (_container == null) return;
            _container.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void Reposition(Camera camera, Vector3 worldPosition, Vector3 screenPosition)
        {
            Vector2 panelPosition = RuntimePanelUtils.CameraTransformWorldToPanel(
                _container.panel,
                worldPosition,
                camera);

            float width = Resolve(_container.resolvedStyle.width, 100f);
            float height = Resolve(_container.resolvedStyle.height, 15f);

            _container.style.left = panelPosition.x - width * 0.5f;
            _container.style.top = panelPosition.y - height;

            float distanceScale = Mathf.Clamp(_baseDistance / Mathf.Max(screenPosition.z, 0.1f), 0.1f, 2f);
            _container.style.scale = new StyleScale(new Scale(new Vector2(distanceScale, distanceScale)));
        }

        private static float Resolve(float value, float fallback) =>
            float.IsNaN(value) || value == 0f ? fallback : value;

        private void OnDisable() => Detach();
    }
}
