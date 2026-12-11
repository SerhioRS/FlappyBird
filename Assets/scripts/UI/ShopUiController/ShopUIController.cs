using System.Collections.Generic;
using Game.Core.Events;
using Game.Economy;
using Game.Events;
using Game.Shop;
using UnityEngine;
using UnityEngine.UIElements;
using System.Linq;
using Game.Upgrades;
using Game.Units;

namespace Game.UI.ShopUIController
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class ShopUIController : MonoBehaviour
    {
        private IEventBus _events;
        private ShopService _shop;
        private Wallet _wallet;

        private Label _moneyLabel;
        private VisualElement _shopPanel;
        private VisualElement _itemsContainer;
        private Button _openBtn;
        private Button _closeBtn;

        private readonly Dictionary<int, Button> _buyButtons = new();

        private readonly Dictionary<int, Label> _priceLabels = new();
        private PlayerUpgrades _upgrades;
        private UnitService _unitService;
        private Label _statDamage;
        private Label _statFireRate;
        private Label _statUnits;
        private bool _isGameOver = false;

        // Метод Compose для вашего GameBootstrap
        public void Compose(IEventBus events, ShopService shop, Wallet wallet, PlayerUpgrades upgrades, UnitService unitService)
        {
            _events = events;
            _shop = shop;
            _wallet = wallet;
            _upgrades = upgrades;
            _unitService = unitService;

            var root = GetComponent<UIDocument>().rootVisualElement;

            _moneyLabel = root.Q<Label>("money-label");
            _shopPanel = root.Q<VisualElement>("shop-panel");
            _itemsContainer = root.Q<VisualElement>("shop-items-container");
            _openBtn = root.Q<Button>("open-shop-button");
            _closeBtn = root.Q<Button>("close-button");

            _moneyLabel.text = _wallet.Money.ToString();

            // Кнопки открытия/закрытия
            _openBtn.clicked += () => _shopPanel.style.display = DisplayStyle.Flex;
            _closeBtn.clicked += () => _shopPanel.style.display = DisplayStyle.None;

            _statDamage = root.Q<Label>("stat-damage");
            _statFireRate = root.Q<Label>("stat-firerate");
            _statUnits = root.Q<Label>("stat-units");

            // Заполняем магазин
            BuildShopItems();
            UpdateStatsDisplay();

            // Подписки на события
            _events.Subscribe<MoneyChangedEvent>(OnMoneyChanged);
            _events.Subscribe<ShopItemPurchasedEvent>(OnItemPurchased);
            _events.Subscribe<GameOverEvent>(OnGameOver);
        }

        private void OnGameOver(GameOverEvent e)
        {
            _isGameOver = true;
            // 1. Закрываем панель магазина, если она была открыта
            if (_shopPanel != null)
            {
                _shopPanel.style.display = DisplayStyle.None;
            }
            
            // 2. Прячем кнопку открытия магазина, чтобы игрок не мог его открыть
            if (_openBtn != null)
            {
                _openBtn.style.display = DisplayStyle.None;
            }

            // 3. Отписываемся от всех событий (игра закончена)
            _events?.Unsubscribe<MoneyChangedEvent>(OnMoneyChanged);
            _events?.Unsubscribe<ShopItemPurchasedEvent>(OnItemPurchased);
        }

        private void OnDisable()
        {
            _events?.Unsubscribe<MoneyChangedEvent>(OnMoneyChanged);
            _events?.Unsubscribe<ShopItemPurchasedEvent>(OnItemPurchased);
            _events?.Unsubscribe<GameOverEvent>(OnGameOver);
        }

        private void OnMoneyChanged(MoneyChangedEvent e)
        {
            _moneyLabel.text = e.Current.ToString();
            UpdateButtonsState(); // Обновляем доступность кнопок
        }

        private void OnItemPurchased(ShopItemPurchasedEvent e)
        {
            ShopItem item = _shop.GetItem(e.ItemId);
            if (item == null) return;

            // Обновляем текст цены
            if (_priceLabels.TryGetValue(e.ItemId, out Label priceLabel))
            {
                priceLabel.text = $"Цена: {item.CurrentPrice}";
            }

            // Обновляем доступность всех кнопок (так как цена выросла, денег может уже не хватать)
            UpdateStatsDisplay();
            UpdateButtonsState();
        }

          private void UpdateStatsDisplay()
        {
            if (_statDamage != null && _upgrades != null)
            {
                float dmgPercent = (_upgrades.DamageMultiplier - 1f) * 100f;
                _statDamage.text = $"Урон: +{Mathf.RoundToInt(dmgPercent)}%";
            }

            if (_statFireRate != null && _upgrades != null)
            {
                float fireRatePercent = (_upgrades.FireRateMultiplier - 1f) * 100f;
                _statFireRate.text = $"Скорострельность: +{Mathf.RoundToInt(fireRatePercent)}%";
            }

            if (_statUnits != null && _unitService != null)
            {
                _statUnits.text = $"Юниты: {_unitService.Count} / {_unitService.Max}";
            }

            // --- НОВОЕ: ВЫВОДИМ КРИТЫ В СТАТЫ (если у тебя есть для них Label, например "stat-crit") ---
            // Если лейблов нет, просто выведи в консоль для проверки
            if (_upgrades != null)
            {
                Debug.Log($"[ShopUI] Шанс крита: {_upgrades.CritChance * 100}%, Крит урон: x{_upgrades.CritMultiplier}");
            }
        }

        private void BuildShopItems()
        {
            _itemsContainer.Clear();
            _buyButtons.Clear();
            _priceLabels.Clear();

            

            foreach (var item in _shop.Items)
            {
                // 1. Создаем карточку
                var card = new VisualElement();
                card.AddToClassList("shop-item");

                // 2. Заголовок
                var title = new Label(item.DisplayName);
                title.AddToClassList("item-title");
                card.Add(title);

                // 3. Описание (можно добавить поле в ShopItem позже)
                var desc = new Label("Улучшение характеристик");
                desc.AddToClassList("item-desc");
                card.Add(desc);

                // 4. Цена
                var price = new Label($"Цена: {item.CurrentPrice}");
                price.AddToClassList("item-price");
                card.Add(price);
                _priceLabels[item.Id] = price;
                // 5. Кнопка покупки
                var buyBtn = new Button(() => _shop.TryBue(item.Id)) { text = "КУПИТЬ" };
                buyBtn.AddToClassList("buy-button");
                
                // Сохраняем кнопку, чтобы обновлять её состояние при нехватке денег
                _buyButtons[item.Id] = buyBtn;
                card.Add(buyBtn);

                // 6. Добавляем в контейнер
                _itemsContainer.Add(card);
            }

            UpdateButtonsState();
        }

        private void UpdateButtonsState()
        {
            foreach (var item in _shop.Items)
            {
               if (_buyButtons.TryGetValue(item.Id, out var btn))
                {
                    // Кнопка активна, если хватает денег И можно применить эффект
                    bool canBuy = _wallet.Money >= item.CurrentPrice && item.Effect.CanApply();
                    btn.SetEnabled(canBuy);
                }
            }
        }
    }
}