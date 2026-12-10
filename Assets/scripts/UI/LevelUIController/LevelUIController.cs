using Game.Core.Events;
using Game.Events;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.LevelUIController
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class LevelUIController : MonoBehaviour
    {
        private IEventBus _events;
        
        private Label _currentLevelLabel;
        private Label _nextLevelLabel;
        private Label _expTextLabel;
        private VisualElement _expFill;
        private VisualElement _levelContainer;

        public void Compose(IEventBus events)
        {
            _events = events;
            var root = GetComponent<UIDocument>().rootVisualElement;

            // Кэшируем элементы (без Q<> в Update)
            _currentLevelLabel = root.Q<Label>("current-level-label");
            _nextLevelLabel = root.Q<Label>("next-level-label");
            _expTextLabel = root.Q<Label>("exp-text-label");
            _expFill = root.Q<VisualElement>("exp-bar-fill");
            _levelContainer = root.Q<VisualElement>("level-bar-container");

            // Подписки
            _events.Subscribe<ExpChangedEvent>(OnExpChanged);
            _events.Subscribe<LevelUpEvent>(OnLevelUp);
        }

        private void OnDisable()
        {
            _events?.Unsubscribe<ExpChangedEvent>(OnExpChanged);
            _events?.Unsubscribe<LevelUpEvent>(OnLevelUp);
        }

        private void OnExpChanged(ExpChangedEvent e)
        {
            // 1. Обновляем текст (например: 45 / 100 EXP)
            _expTextLabel.text = $"{e.CurrentExp:0.###} / {e.ExpToNextLevel:0.###} EXP";
            
            // 2. Обновляем бейджи уровней
            _currentLevelLabel.text = e.CurrentLevel.ToString();
            _nextLevelLabel.text = (e.CurrentLevel + 1).ToString();

            // 3. Считаем процент заполнения (от 0 до 1) и переводим в %
            float fillPercent = Mathf.Clamp01(e.CurrentExp / e.ExpToNextLevel) * 100f;
            
            // Благодаря transition в USS — полоска поедет плавно
            _expFill.style.width = Length.Percent(fillPercent);

            // 4. Красим полоску в золотой при почти полном заполнении
            if (fillPercent >= 90f)
                _expFill.style.backgroundColor = new Color(1f, 0.84f, 0f); // Gold (#FFD700)
            else
                _expFill.style.backgroundColor = new Color(0f, 0.9f, 1f); // Cyan (#00E5FF)
        }

        private void OnLevelUp(LevelUpEvent e)
        {
            // Красивый эффект пульсации при повышении уровня
            _levelContainer.AddToClassList("level-up-pulse");
            
            // Убираем класс через 0.2 секунды, чтобы анимация откатилась назад
            _levelContainer.schedule.Execute(() => 
            {
                _levelContainer.RemoveFromClassList("level-up-pulse");
            }).StartingIn(200);
            
            Debug.Log($"<color=yellow>UI: Level Up animation triggered for Level {e.NewLevel}</color>");
        }
    }
}