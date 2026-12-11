using System.Collections.Generic;
using System.Collections;
using Game.Core.Events;
using Game.Economy;
using Game.Events;
using Game.Shop;
using UnityEngine;
using UnityEngine.UIElements;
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
        private PlayerUpgrades _upgrades;
        private UnitService _unitService;

        // UI Элементы
        private VisualElement _rootContainer;
        private Label _moneyLabel;
        private VisualElement _shopPanel;
        private VisualElement _itemsContainer;
        private Button _openBtn;
        private Button _closeBtn;

        // Статы
        private Label _statDamage;
        private Label _statFireRate;
        private Label _statUnits;
        private Label _statCritChance;
        private Label _statCritDamage;

        private readonly Dictionary<int, Button> _buyButtons = new();
        private readonly Dictionary<int, Label> _priceLabels = new();

        private bool _isGameOver = false;

        public void Compose(IEventBus events, ShopService shop, Wallet wallet, PlayerUpgrades upgrades, UnitService unitService)
        {
            _events = events;
            _shop = shop;
            _wallet = wallet;
            _upgrades = upgrades;
            _unitService = unitService;

            var root = GetComponent<UIDocument>().rootVisualElement;

            // Находим элементы
            _rootContainer = root;
            _moneyLabel = root.Q<Label>("money-label");
            _shopPanel = root.Q<VisualElement>("shop-panel");
            _itemsContainer = root.Q<VisualElement>("shop-items-container");
            _openBtn = root.Q<Button>("open-shop-button");
            _closeBtn = root.Q<Button>("close-button");

            _statDamage = root.Q<Label>("stat-damage");
            _statFireRate = root.Q<Label>("stat-firerate");
            _statUnits = root.Q<Label>("stat-units");
            _statCritChance = root.Q<Label>("stat-crit-chance");
            _statCritDamage = root.Q<Label>("stat-crit-damage");

            _moneyLabel.text = _wallet.Money.ToString();

            // Кнопки
            _openBtn.clicked += () => _shopPanel.style.display = DisplayStyle.Flex;
            _closeBtn.clicked += () => _shopPanel.style.display = DisplayStyle.None;

            // Заполняем магазин
            BuildShopItems();
            UpdateStatsDisplay();

            // Подписки
            _events.Subscribe<MoneyChangedEvent>(OnMoneyChanged);
            _events.Subscribe<ShopItemPurchasedEvent>(OnItemPurchased);
            _events.Subscribe<GameOverEvent>(OnGameOver);
        }

        private void OnDisable()
        {
            _events?.Unsubscribe<MoneyChangedEvent>(OnMoneyChanged);
            _events?.Unsubscribe<ShopItemPurchasedEvent>(OnItemPurchased);
            _events?.Unsubscribe<GameOverEvent>(OnGameOver);
        }

        private void OnGameOver(GameOverEvent e)
        {
            _isGameOver = true;
            if (_shopPanel != null) _shopPanel.style.display = DisplayStyle.None;
            if (_openBtn != null) _openBtn.style.display = DisplayStyle.None;

            _events?.Unsubscribe<MoneyChangedEvent>(OnMoneyChanged);
            _events?.Unsubscribe<ShopItemPurchasedEvent>(OnItemPurchased);
        }

        private void OnMoneyChanged(MoneyChangedEvent e)
        {
            _moneyLabel.text = e.Current.ToString();
            UpdateButtonsState();

            // Запускаем анимацию, если баланс изменился (купили или получили деньги)
            if (e.Delta != 0)
            {
                StartCoroutine(AnimateMoneyDelta(e.Delta));
            }
        }

        // --- АНИМАЦИЯ ВСПЛЫВАЮЩИХ ЦИФР ---
        private IEnumerator AnimateMoneyDelta(int delta)
        {
            // Создаем текст
            var floatText = new Label(delta > 0 ? $"+{delta}" : delta.ToString());
            
            // Настройки стиля
            floatText.style.position = Position.Absolute;
            floatText.style.color = delta > 0 ? new StyleColor(new Color(0.2f, 1f, 0.2f)) : new StyleColor(new Color(1f, 0.2f, 0.2f)); // Зеленый / Красный
            floatText.style.fontSize = 32;
            floatText.style.unityFontStyleAndWeight = FontStyle.Bold;
            floatText.style.textShadow = new StyleTextShadow(new TextShadow { offset = new Vector2(2, 2), color = Color.black });
            
            // Отключаем клики по тексту, чтобы он не мешал нажимать кнопки
            floatText.pickingMode = PickingMode.Ignore; 

            // Получаем позицию панели денег на экране
            Rect moneyPanelRect = _moneyLabel.worldBound;
            
            // Ставим текст чуть левее панели с деньгами
            floatText.style.left = moneyPanelRect.x - 60; 
            floatText.style.top = moneyPanelRect.y;

            // Добавляем на самый верхний слой (чтобы не перекрывалось панелями)
            _rootContainer.Add(floatText);

            // Настройки анимации
            float duration = 0.8f;
            float elapsed = 0f;
            float startY = floatText.style.top.value.value;

            // Цикл анимации (всплытие и исчезновение)
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = elapsed / duration;

                // Двигаем вверх на 60 пикселей
                floatText.style.top = startY - (progress * 60f);
                
                // Плавно скрываем (от 1 до 0)
                floatText.style.opacity = 1f - progress;

                yield return null;
            }

            // Удаляем после завершения
            floatText.RemoveFromHierarchy();
        }

        private void OnItemPurchased(ShopItemPurchasedEvent e)
        {
            ShopItem item = _shop.GetItem(e.ItemId);
            if (item == null) return;

            if (_priceLabels.TryGetValue(e.ItemId, out Label priceLabel))
            {
                priceLabel.text = $"Цена: {item.CurrentPrice}";
            }

            UpdateStatsDisplay();
            UpdateButtonsState();
        }

        private void UpdateStatsDisplay()
        {
            if (_upgrades != null)
            {
                if (_statDamage != null)
                {
                    float dmgPercent = (_upgrades.DamageMultiplier - 1f) * 100f;
                    _statDamage.text = $"Урон: +{Mathf.RoundToInt(dmgPercent)}%";
                }

                if (_statFireRate != null)
                {
                    float fireRatePercent = (_upgrades.FireRateMultiplier - 1f) * 100f;
                    _statFireRate.text = $"Скорострельность: +{Mathf.RoundToInt(fireRatePercent)}%";
                }

                if (_statCritChance != null)
                {
                    _statCritChance.text = $"Шанс крита: {(_upgrades.CritChance * 100f):F1}%";
                }

                if (_statCritDamage != null)
                {
                    _statCritDamage.text = $"Крит. урон: x{_upgrades.CritMultiplier:F2}";
                }
            }

            if (_statUnits != null && _unitService != null)
            {
                _statUnits.text = $"Юниты: {_unitService.Count} / {_unitService.Max}";
            }
        }

        private void BuildShopItems()
        {
            _itemsContainer.Clear();
            _buyButtons.Clear();
            _priceLabels.Clear();

            foreach (var item in _shop.Items)
            {
                var card = new VisualElement();
                card.AddToClassList("shop-item");

                var title = new Label(item.DisplayName);
                title.AddToClassList("item-title");
                card.Add(title);

                var desc = new Label("Улучшение характеристик");
                desc.AddToClassList("item-desc");
                card.Add(desc);

                var price = new Label($"Цена: {item.CurrentPrice}");
                price.AddToClassList("item-price");
                card.Add(price);
                _priceLabels[item.Id] = price;

                var buyBtn = new Button(() => _shop.TryBue(item.Id)) { text = "КУПИТЬ" };
                buyBtn.AddToClassList("buy-button");
                
                _buyButtons[item.Id] = buyBtn;
                card.Add(buyBtn);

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
                    bool canBuy = _wallet.Money >= item.CurrentPrice && item.Effect.CanApply();
                    btn.SetEnabled(canBuy);
                }
            }
        }
    }
}