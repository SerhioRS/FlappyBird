using System.Collections.Generic;
using Game.Core.Events;
using Game.Economy;
using Game.Events;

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
        
        public bool TryBue(int itemId)
        {
            ShopItem item = _items.Find(i => i.Id == itemId);
            if(item == null) return false;
            if(!_wallet.TrySpend(item.Price)) return false;

            item.Effect.Apply();
            _events.Publish(new ShopItemPurchasedEvent(itemId));
            return false;
        }
    }
}