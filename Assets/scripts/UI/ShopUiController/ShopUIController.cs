using System.Collections.Generic;
using Game.Core.Events;
using Game.Economy;
using Game.Events;
using Game.Shop;
using UnityEngine;
using UnityEngine.UIElements;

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

        // Метод Compose для вашего GameBootstrap
        public void Compose(IEventBus events, ShopService shop, Wallet wallet)
        {
            _events = events;
            _shop = shop;
            _wallet = wallet;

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

            // Заполняем магазин
            BuildShopItems();

            // Подписки на события
            _events.Subscribe<MoneyChangedEvent>(OnMoneyChanged);
            _events.Subscribe<ShopItemPurchasedEvent>(OnItemPurchased);
        }

        private void OnDisable()
        {
            _events?.Unsubscribe<MoneyChangedEvent>(OnMoneyChanged);
            _events?.Unsubscribe<ShopItemPurchasedEvent>(OnItemPurchased);
        }

        private void OnMoneyChanged(MoneyChangedEvent e)
        {
            _moneyLabel.text = e.Current.ToString();
            UpdateButtonsState(); // Обновляем доступность кнопок
        }

        private void OnItemPurchased(ShopItemPurchasedEvent e)
        {
            // Можно добавить визуальный эффект (вспышку) для купленного товара
            Debug.Log($"UI: Куплен предмет {e.ItemId}");
        }

        private void BuildShopItems()
        {
            _itemsContainer.Clear();
            _buyButtons.Clear();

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
                var price = new Label($"Цена: {item.Price}");
                price.AddToClassList("item-price");
                card.Add(price);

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
                    // Если денег не хватает, кнопка становится серой и неактивной
                    btn.SetEnabled(_wallet.Money >= item.Price);
                }
            }
        }
    }
}