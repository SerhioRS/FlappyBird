namespace Game.Events
{
    public readonly struct ShopItemPurchasedEvent
    {
        public readonly int ItemId;
        public ShopItemPurchasedEvent(int itemId) => ItemId = itemId;
    }
}