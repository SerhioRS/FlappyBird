using System.Collections.Generic;
using Game.Core.Events;
using Game.Economy;
using Game.Events;
using UnityEngine;

namespace Game.Shop
{
    public sealed class ShopService
    {
        private readonly List<ShopItem> _items = new();
        private readonly Wallet _wallet;
        private readonly IEventBus _events;

        public IReadOnlyList<ShopItem> Items => _items;

        public ShopService(Wallet wallet, IEventBus events)
        {
            _wallet = wallet;
            _events = events;
        }

        public void Register(ShopItem item) => _items.Add(item);

        public ShopItem GetItem(int id)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].Id == id) return _items[i];
            }
            return null;
        }
        
        public bool TryBue(int itemId)
       {
            ShopItem item = GetItem(itemId);
            if (item == null) return false;

            // Проверяем, можно ли вообще применить (например, не забит ли лимит юнитов)
            if (!item.Effect.CanApply()) 
            {
                Debug.Log("Лимит достигнут или эффект невозможен!");
                return false; 
            }

            // Только теперь списываем деньги
            if (!_wallet.TrySpend(item.CurrentPrice)) return false;

            item.Effect.Apply();
            item.IncreasePrice();
            _events.Publish(new ShopItemPurchasedEvent(itemId));
            return true;
        }
    }
}