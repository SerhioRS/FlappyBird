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
    [RequireComponent(typeof(UIDocument))]
    public sealed class GameOverUIController : MonoBehaviour
    {
        private IEventBus _events;
        private VisualElement _root;
        private VisualElement _panel;
        
        private Wallet _wallet;
        private PlayerUpgrades _upgrades;
        private ExpirianceService _expService;

       public void Compose(IEventBus events, Wallet wallet, PlayerUpgrades upgrades, ExpirianceService expService)
{
    _events = events;
    _wallet = wallet;
    _upgrades = upgrades;
    _expService = expService;

    var document = GetComponent<UIDocument>();
    if (document == null || document.rootVisualElement == null) 
    {
        Debug.LogError("[GameOverUI] НЕТ UIDOCUMENT ИЛИ UXML!");
        return;
    }

    _root = document.rootVisualElement.Q("root");
    _panel = _root.Q<VisualElement>(className: "game-over-panel");

    // Принудительно разрешаем клики для всей иерархии
    _root.pickingMode = PickingMode.Position;
    _panel.pickingMode = PickingMode.Position;

    var restartBtn = _root.Q<Button>("restart-button");
    if (restartBtn != null) 
    {
        restartBtn.pickingMode = PickingMode.Position;
        // Уничтожаем блокировку клика текстом внутри кнопки
        restartBtn.Query<VisualElement>().ForEach(e => e.pickingMode = PickingMode.Ignore);
        restartBtn.clicked += () => {
            Debug.Log("<color=green>КЛИК ПО RESTART СРАБОТАЛ!</color>");
            OnRestartClicked();
        };
    }

    var resetBtn = _root.Q<Button>("reset-button");
    if (resetBtn != null) 
    {
        resetBtn.pickingMode = PickingMode.Position;
        resetBtn.Query<VisualElement>().ForEach(e => e.pickingMode = PickingMode.Ignore);
        resetBtn.clicked += () => {
            Debug.Log("<color=red>КЛИК ПО RESET СРАБОТАЛ!</color>");
            OnResetClicked();
        };
    }

    _events.Subscribe<GameOverEvent>(OnGameOver);
}

        private void OnDisable()
        {
            _events?.Unsubscribe<GameOverEvent>(OnGameOver);
        }

        private void OnGameOver(GameOverEvent e)
        {
            //Time.timeScale = 0f; // Останавливаем игру
            _root.style.display = DisplayStyle.Flex;
            
            // Запускаем анимацию появления (добавляем класс)
            _panel.schedule.Execute(() => _panel.AddToClassList("visible")).StartingIn(50);
        }

        private void OnRestartClicked()
        {
            // 1. Сохраняем прогресс перед перезагрузкой
            SaveService.Save(
                _expService.Currentlevel, 
                _expService.CurrentExp, 
                _wallet.Money, 
                _upgrades.ShopDamageBonus, 
                _upgrades.ShopFireRateBonus
            );

            // 2. Возвращаем время и перезагружаем сцену
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void OnResetClicked()
        {
            SaveService.Clear();
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}