using Game.Core.Events;
using Game.Economy;
using Game.Events;
using Game.Expiriance;
using Game.Save;
using Game.Upgrades;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Game.UI.GameOverUIController
{
    /// <summary>
    /// Управляет экраном поражения и двумя способами перезагрузки активной сцены. Показ панели не сохраняет
    /// прогресс: запись или удаление данных выполняется при выборе кнопки.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class GameOverUIController : MonoBehaviour
    {
        /// <summary>Шина для получения сигнала об удалении последнего бойца.</summary>
        private IEventBus _events;
        /// <summary>
        /// Элемент <c>root</c> из разметки экрана поражения, изначально скрытый через <c>display: none</c>.
        /// </summary>
        private VisualElement _root;
        /// <summary>Внутренняя панель, найденная по USS-классу <c>game-over-panel</c>.</summary>
        private VisualElement _panel;
        
        /// <summary>Текущий баланс, считываемый при перезапуске, а не при подключении UI.</summary>
        private Wallet _wallet;
        /// <summary>Модель бонусов и итоговых параметров критических попаданий для сохранения.</summary>
        private PlayerUpgrades _upgrades;
        /// <summary>Источник достигнутого уровня и оставшегося на нём опыта.</summary>
        private ExpirianceService _expService;

       /// <summary>
       /// Подключает документ, корневой элемент, кнопки и подписку на поражение. Ссылки на игровые модели
       /// сохраняются до выбора дальнейшего действия.
       /// </summary>
       /// <param name="events">Шина текущей сцены.</param>
       /// <param name="wallet">Кошелёк, баланс которого войдёт в снимок.</param>
       /// <param name="upgrades">Действующие улучшения игрока.</param>
       /// <param name="expService">Сервис, у которого считывается состояние прогресса.</param>
       public void Compose(IEventBus events, Wallet wallet, PlayerUpgrades upgrades, ExpirianceService expService)
{
    _events = events;
    _wallet = wallet;
    _upgrades = upgrades;
    _expService = expService;

    // Если сам документ не готов, сборка прекращается до подписки. В готовом документе контроллер
    // рассчитывает найти root и game-over-panel без дополнительных проверок.
    var document = GetComponent<UIDocument>();
    if (document == null || document.rootVisualElement == null) 
    {
        Debug.LogError("[GameOverUI] НЕТ UIDOCUMENT ИЛИ UXML!");
        return;
    }

    // Корень ищется по имени, а панель — по классу. Это разные запросы к дереву UI Toolkit, даже если
    // визуально оба элемента занимают один экран.
    _root = document.rootVisualElement.Q("root");
    _panel = _root.Q<VisualElement>(className: "game-over-panel");

    _root.pickingMode = PickingMode.Position;
    _panel.pickingMode = PickingMode.Position;

    // Обработчики различаются порядком работы с PlayerPrefs: один записывает состояние, другой стирает его.
    // Сцена в обоих случаях перезагружается та же.
    var restartBtn = _root.Q<Button>("restart-button");
    if (restartBtn != null)
    {
        restartBtn.clicked += () =>
        {
            Debug.Log("<color=green>КЛИК ПО RESTART СРАБОТАЛ!</color>");
            OnRestartClicked();
        };
    }

    var resetBtn = _root.Q<Button>("reset-button");
    if (resetBtn != null)
    {
        resetBtn.clicked += () =>
        {
            Debug.Log("<color=red>КЛИК ПО RESET СРАБОТАЛ!</color>");
            OnResetClicked();
        };
    }

    _events.Subscribe<GameOverEvent>(OnGameOver);
}

        /// <summary>Снимает подписку на поражение у отключённого контроллера.</summary>
        private void OnDisable()
        {
            _events?.Unsubscribe<GameOverEvent>(OnGameOver);
        }

        /// <summary>
        /// Показывает корневой элемент и планирует добавление класса <c>visible</c> через 50 мс. Игровое
        /// время и данные на диске не изменяются.
        /// </summary>
        /// <param name="e">Сообщение об опустевшем отряде, не содержащее снимка прогресса.</param>
        private void OnGameOver(GameOverEvent e)
        {
            // Показ интерфейса не является паузой: Time.timeScale здесь не меняется. Управление видимостью
            // остальных панелей остаётся за GameBootstrap.
            _root.style.display = DisplayStyle.Flex;
            
            // Отложенная смена класса выполняется планировщиком панели. Наличие визуального перехода
            // зависит от правил USS для этого класса.
            _panel.schedule.Execute(() => _panel.AddToClassList("visible")).StartingIn(50);
        }

        /// <summary>
        /// Записывает текущее состояние игрока, возвращает обычный масштаб времени и загружает активную сцену
        /// по индексу сборки.
        /// </summary>
        private void OnRestartClicked()
        {
            // Значения читаются именно в момент нажатия кнопки. Цены сохраняются отдельно при каждой
            // покупке, поэтому в этот снимок они не входят.
            SaveService.Save(
                _expService.Currentlevel, 
                _expService.CurrentExp, 
                _wallet.Money, 
                _upgrades.ShopDamageBonus, 
                _upgrades.ShopFireRateBonus,
                // Для урона и скорострельности выше переданы только бонусы магазина. Здесь же передаются
                // итоговые криты, хотя загрузка прибавит их к базе как бонусы.
                _upgrades.CritChance,
                _upgrades.CritMultiplier
            );

            // После загрузки новый GameBootstrap восстановит значения и создаст первый отряд заново.
            // Экземпляры и позиции бойцов не переносятся.
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>
        /// Удаляет сохранённый прогресс и цены перед новой загрузкой. Текущие модели при этом не записываются
        /// поверх очищенных значений.
        /// </summary>
        private void OnResetClicked()
        {
            // Отсутствие ключа денег после Clear снова разрешит стартовый капитал сцены. Отдельного
            // перехода в другую сцену для новой игры нет.
            SaveService.Clear();
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}