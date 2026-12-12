using System.Collections.Generic;
using Game.Core.Events;
using Game.Economy;
using Game.Events;
using UnityEngine;

namespace Game.Shop
{
    /// <summary>
    /// Ведёт каталог и задаёт последовательность покупки: найти позицию, проверить эффект, оплатить,
    /// применить, повысить цену и сообщить UI об успехе.
    /// </summary>
    public sealed class ShopService
    {
        /// <summary>Позиции в порядке регистрации, который используется для построения витрины.</summary>
        private readonly List<ShopItem> _items = new();
        /// <summary>Источник истины для проверки и однократного списания цены.</summary>
        private readonly Wallet _wallet;
        /// <summary>Шина подтверждений о завершённых покупках.</summary>
        private readonly IEventBus _events;

        /// <summary>Доступное для чтения представление текущего каталога без копирования элементов.</summary>
        public IReadOnlyList<ShopItem> Items => _items;

        /// <summary>Создаёт пустой каталог. Наполнение и выбор эффектов выполняет <c>GameBootstrap</c>.</summary>
        /// <param name="wallet">Баланс игрока, общий с сервисом наград.</param>
        /// <param name="events">Шина, которую слушает контроллер магазина.</param>
        public ShopService(Wallet wallet, IEventBus events)
        {
            _wallet = wallet;
            _events = events;
        }

        /// <summary>Добавляет позицию в конец витрины без проверки уникальности идентификатора.</summary>
        /// <param name="item">Настроенный товар с эффектом и уже загруженной ценой.</param>
        public void Register(ShopItem item) => _items.Add(item);

        /// <summary>Ищет позицию по постоянному идентификатору, а не по номеру карточки.</summary>
        /// <param name="id">Ключ из регистрации товара.</param>
        /// <returns>Первый товар с этим ключом либо <c>null</c>, если он не зарегистрирован.</returns>
        public ShopItem GetItem(int id)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].Id == id) return _items[i];
            }
            return null;
        }
        
        /// <summary>
        /// Проводит покупку по актуальной цене, повторяя проверки независимо от доступности кнопки в UI.
        /// </summary>
        /// <remarks>
        /// Проверки отказа выполняются до применения эффекта. После списания код последовательно вызывает
        /// эффект и повышение цены без механизма отката.
        /// </remarks>
        /// <param name="itemId">Идентификатор выбранной позиции.</param>
        /// <returns>
        /// <c>false</c> при неизвестном товаре, недоступном эффекте или отказе кошелька; <c>true</c> после
        /// публикации подтверждения.
        /// </returns>
        public bool TryBue(int itemId)
       {
            ShopItem item = GetItem(itemId);
            if (item == null) return false;

            // Состояние могло измениться после отрисовки кнопок. Например, последнее место в отряде уже
            // занято бонусом. Отказ до TrySpend не затронет баланс и цену.
            if (!item.Effect.CanApply()) 
            {
                Debug.Log("Лимит достигнут или эффект невозможен!");
                return false; 
            }

            // Списание синхронно вызывает MoneyChangedEvent. Когда UI впервые пересчитает доступность,
            // эффект ещё не применён и цена товара всё ещё старая.
            if (!_wallet.TrySpend(item.CurrentPrice)) return false;

            // Лишь после оплаты меняется отряд или улучшение. IncreasePrice запишет следующую цену в
            // PlayerPrefs до того, как UI перечитает карточку по ShopItemPurchasedEvent.
            item.Effect.Apply();
            item.IncreasePrice();
            _events.Publish(new ShopItemPurchasedEvent(itemId));
            return true;
        }
    }
}