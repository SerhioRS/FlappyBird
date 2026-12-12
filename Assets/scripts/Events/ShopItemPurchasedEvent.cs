namespace Game.Events
{
    /// <summary>
    /// Подтверждение успешной покупки. Публикуется уже после списания, применения эффекта и сохранения
    /// следующей цены, поэтому UI может перечитать состояние товара.
    /// </summary>
    public readonly struct ShopItemPurchasedEvent
    {
        /// <summary>Идентификатор позиции каталога, общий для товара, его UI и ключа цены.</summary>
        public readonly int ItemId;

        /// <summary>Указывает, какую карточку нужно обновить после покупки.</summary>
        /// <param name="itemId">Идентификатор купленного товара, не его индекс в отображаемом списке.</param>
        public ShopItemPurchasedEvent(int itemId) => ItemId = itemId;
    }
}