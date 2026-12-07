using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.HealthBar
{
    public sealed class HealthBarPositioner : MonoBehaviour
    {
        [SerializeField] private Transform _target;
        [SerializeField] private Vector3 _worldOffset = new Vector3(0f, 2f, 0f);
        [SerializeField] [Range(0, 100)] private float _healthPercent = 100f;
        private float _maxHp;
        private UIDocument _uiDocument;
        private VisualElement _rootElement;
        private VisualElement _healthBarFill;

        private void OnEnable() {
            _uiDocument = GetComponent<UIDocument>();
            if(_uiDocument == null) return;

            _rootElement = _uiDocument.rootVisualElement;
            _rootElement.style.position = Position.Absolute;
            _healthBarFill = _rootElement.Q<VisualElement>("line-fill");

            _rootElement.style.position = Position.Absolute;
            _rootElement.style.translate = new StyleTranslate(new Translate(Length.Percent(-50), Length.Percent(-100), 0));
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
            float lostPrecent = (value / _maxHp) * 100;
            _healthPercent -= lostPrecent;
            _healthPercent = Mathf.Clamp(_healthPercent, 0, 100); 
        }
        
        public void SetValue(float value)
        {
            _maxHp = value;

        }

        private void LateUpdate()
        {
            if (_target == null || _rootElement?.panel == null) return;

            Vector3 worldPostion = _target.position + _worldOffset;

            Vector3 screenPos = Camera.main.WorldToScreenPoint(worldPostion);

            if(screenPos.z < 0)
            {
                _rootElement.style.display = DisplayStyle.None;
                return;
            }

            _rootElement.style.display = DisplayStyle.Flex;

            Vector2 panelPosition = RuntimePanelUtils.ScreenToPanel(
                _rootElement.panel,
                new Vector2(screenPos.x, screenPos.y)
            );

            _rootElement.style.left = panelPosition.x;
            _rootElement.style.top = panelPosition.y;

            if(_healthBarFill != null)
            {
                _healthBarFill.style.width = Length.Percent(_healthPercent);
            }
        }


    }

}
