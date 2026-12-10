using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.HealthBar
{
    public sealed class HealthBarPositioner : MonoBehaviour
    {
        [SerializeField] private Transform _target;
        
        // В инспекторе ОБЯЗАТЕЛЬНО поставь Y = 2.5, а X и Z оставь нулями!
        [SerializeField] private Vector3 _worldOffset = new Vector3(0f, 2.5f, 0f); 
        
        [SerializeField] [Range(0, 100)] private float _healthPercent = 100f;
        [SerializeField] private float _baseDistance = 15f; 

        private float _maxHp;
        private UIDocument _uiDocument;
        private VisualElement _rootElement;
        private VisualElement _healthBarContainer;
        private VisualElement _healthBarFill;

        private void OnEnable() {
            _uiDocument = GetComponent<UIDocument>();
            if(_uiDocument == null) return;

            _rootElement = _uiDocument.rootVisualElement;
            
            _healthBarContainer = _rootElement.Q<VisualElement>(className: "health-container");
            _healthBarFill = _rootElement.Q<VisualElement>(className: "line-fill") ?? _rootElement.Q<VisualElement>("line-fill");

            if (_healthBarContainer == null) _healthBarContainer = _rootElement;

            if (_healthBarContainer != null)
            {
                _healthBarContainer.style.position = Position.Absolute;
            }
        }

        public void SetTarget(Transform target, float maxHp)
        {
            _target = target;
            _maxHp = maxHp;
            _healthPercent = 100f;
        }

        public void Decrement(float value)
        {
            if(_maxHp <= 0) return;
            _healthPercent -= (value / _maxHp) * 100;
            _healthPercent = Mathf.Clamp(_healthPercent, 0, 100); 
        }

        private void LateUpdate()
        {
            if (_target == null || _healthBarContainer == null || _healthBarContainer.panel == null || Camera.main == null) return;

            Vector3 worldPostion = _target.position + _worldOffset;
            Vector3 screenPos = Camera.main.WorldToScreenPoint(worldPostion);

            if(screenPos.z < 0)
            {
                _healthBarContainer.style.display = DisplayStyle.None;
                return;
            }
            _healthBarContainer.style.display = DisplayStyle.Flex;

            Vector2 panelPos = RuntimePanelUtils.CameraTransformWorldToPanel(
                _healthBarContainer.panel,
                worldPostion,
                Camera.main
            );

            float width = _healthBarContainer.resolvedStyle.width;
            float height = _healthBarContainer.resolvedStyle.height;
            
            if (float.IsNaN(width) || width == 0) width = 100f;
            if (float.IsNaN(height) || height == 0) height = 15f;

            _healthBarContainer.style.left = panelPos.x - (width / 2f);
            _healthBarContainer.style.top = panelPos.y - height;

            float distanceScale = _baseDistance / Mathf.Max(screenPos.z, 0.1f); 
            distanceScale = Mathf.Clamp(distanceScale, 0.1f, 2f); 
            _healthBarContainer.style.scale = new StyleScale(new Scale(new Vector2(distanceScale, distanceScale)));

            if(_healthBarFill != null)
            {
                _healthBarFill.style.width = Length.Percent(_healthPercent);
            }
        }
    }
}