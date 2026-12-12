using Game.Core.Events;
using Game.Events;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.LevelUIController
{
    /// <summary>
    /// Показывает прогресс игрока без покадрового опроса сервиса опыта. Снимок прогресса задаёт текст, цвет и
    /// ширину, а событие перехода уровня отдельно запускает визуальный акцент.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class LevelUIController : MonoBehaviour
    {
        /// <summary>Шина событий прогресса для регистрации и снятия обработчиков.</summary>
        private IEventBus _events;
        
        /// <summary>Метка достигнутого уровня в начале шкалы.</summary>
        private Label _currentLevelLabel;
        /// <summary>Метка ближайшего следующего уровня в конце шкалы.</summary>
        private Label _nextLevelLabel;
        /// <summary>Текущее количество опыта и полный порог на одном уровне.</summary>
        private Label _expTextLabel;
        /// <summary>Внутренняя часть шкалы, которой задаются процент ширины и цвет.</summary>
        private VisualElement _expFill;
        /// <summary>Внешний блок, к которому на время повышения применяется USS-класс акцента.</summary>
        private VisualElement _levelContainer;

        /// <summary>Запоминает именованные элементы разметки и подключает две независимые реакции на опыт.</summary>
        /// <param name="events">Шина, на которую начальное состояние будет отправлено после сборки UI.</param>
        public void Compose(IEventBus events)
        {
            _events = events;
            var root = GetComponent<UIDocument>().rootVisualElement;

            // Все пять имён соответствуют LevelUI.uxml. Обработчики используют найденные элементы напрямую,
            // поэтому разметка должна быть готова до первого события.
            _currentLevelLabel = root.Q<Label>("current-level-label");
            _nextLevelLabel = root.Q<Label>("next-level-label");
            _expTextLabel = root.Q<Label>("exp-text-label");
            _expFill = root.Q<VisualElement>("exp-bar-fill");
            _levelContainer = root.Q<VisualElement>("level-bar-container");

            // Первичный ExpChangedEvent заполнит шкалу без эффекта повышения. LevelUpEvent создаётся только
            // при прохождении порога за новое начисление.
            _events.Subscribe<ExpChangedEvent>(OnExpChanged);
            _events.Subscribe<LevelUpEvent>(OnLevelUp);
        }

        /// <summary>Отписывает отключённую шкалу от обновлений прогресса и от сигналов повышения.</summary>
        private void OnDisable()
        {
            _events?.Unsubscribe<ExpChangedEvent>(OnExpChanged);
            _events?.Unsubscribe<LevelUpEvent>(OnLevelUp);
        }

        /// <summary>
        /// Обновляет обе границы уровня, подпись опыта, заполнение и подсветку последних десяти процентов
        /// шкалы.
        /// </summary>
        /// <param name="e">Согласованные значения текущего уровня, остатка опыта и полного порога.</param>
        private void OnExpChanged(ExpChangedEvent e)
        {
            // Выводим до трёх дробных знаков только при необходимости. Округлённое текстовое значение не
            // используется для расчёта заполнения.
            _expTextLabel.text = $"{e.CurrentExp:0.###} / {e.ExpToNextLevel:0.###} EXP";
            
            _currentLevelLabel.text = e.CurrentLevel.ToString();
            _nextLevelLabel.text = (e.CurrentLevel + 1).ToString();

            // ExpToNextLevel содержит весь порог, не недостающий опыт. Ограничиваем долю до перевода в
            // проценты, чтобы заполнение не вышло за пределы фона.
            float fillPercent = Mathf.Clamp01(e.CurrentExp / e.ExpToNextLevel) * 100f;
            
            _expFill.style.width = Length.Percent(fillPercent);

            // Порог подсветки сравнивается в процентах. После перехода уровня остаток обычно снова невелик,
            // и следующая публикация вернёт обычный цвет.
            if (fillPercent >= 90f)
                _expFill.style.backgroundColor = new Color(1f, 0.84f, 0f); // Gold (#FFD700)
            else
                _expFill.style.backgroundColor = new Color(0f, 0.9f, 1f); // Cyan (#00E5FF)
        }

        /// <summary>
        /// Временно добавляет класс акцента к контейнеру. Новые числа поступят через отдельный снимок опыта.
        /// </summary>
        /// <param name="e">Уровень, переход на который зарегистрирован сервисом опыта.</param>
        private void OnLevelUp(LevelUpEvent e)
        {
            _levelContainer.AddToClassList("level-up-pulse");
            
            // Планировщик UI Toolkit принимает задержку в миллисекундах. Снятие класса через 200 мс
            // возвращает контейнер к основному стилю без корутины игрового времени.
            _levelContainer.schedule.Execute(() => 
            {
                _levelContainer.RemoveFromClassList("level-up-pulse");
            }).StartingIn(200);
            
            Debug.Log($"<color=yellow>UI: Level Up animation triggered for Level {e.NewLevel}</color>");
        }
    }
}