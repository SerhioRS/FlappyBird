using Game.Save;
using Game.Upgrades;
using UnityEngine;

namespace Game.Shop
{
    /// <summary>
    /// Описывает одну позицию каталога и хранит её изменяемую цену. Цена восстанавливается по идентификатору
    /// товара независимо от сохранения остальных характеристик игрока.
    /// </summary>
    public sealed class ShopItem
    {
        /// <summary>Постоянный ключ для выбора товара, кнопки UI и записи цены в <c>PlayerPrefs</c>.</summary>
        public int Id {get;}

        /// <summary>
        /// Подпись карточки. Величина улучшения задаётся объектом эффекта, а не разбирается из текста.
        /// </summary>
        public string DisplayName {get;}

        /// <summary>
        /// Справочная базовая цена из регистрации. Для первой покупки используется отдельный аргумент
        /// <c>startPrice</c>.
        /// </summary>
        public int BasePrice {get;}

        /// <summary>Коэффициент умножения текущей цены после каждой успешной покупки.</summary>
        public float PriceMultiplier { get; }

        /// <summary>Сколько монет потребуется для ближайшей покупки с учётом сохранённых повышений.</summary>
        public int CurrentPrice { get; private set; }

        /// <summary>Стратегия проверки доступности и применения одной покупки.</summary>
        public IUpgrageEffect Effect {get;}

        /// <summary>Создаёт позицию и определяет цену первой покупки в текущей сессии.</summary>
        /// <param name="id">Уникальный в каталоге идентификатор, сохраняемый между сессиями.</param>
        /// <param name="displayName">Название на экране магазина.</param>
        /// <param name="basePrice">Значение <see cref="BasePrice"/>, не участвующее в текущем списании.</param>
        /// <param name="startPrice">Стоимость первой покупки, если сохранённая цена ещё отсутствует.</param>
        /// <param name="effect">Реальное действие при покупке.</param>
        /// <param name="priceMultiplier">
        /// Множитель следующей цены. По умолчанию цена увеличивается в 1,5 раза до округления.
        /// </param>
        public ShopItem(int id, string displayName, int basePrice, int startPrice, IUpgrageEffect effect,  float priceMultiplier = 1.5f)
        {
            Id = id;
            DisplayName = displayName;
            BasePrice = basePrice;
            // Сохранённая стоимость имеет приоритет. Отсутствие ключа проверяет сам SaveService через
            // переданное значение по умолчанию.
            CurrentPrice = SaveService.GetShopPrice(id, startPrice);
            PriceMultiplier = priceMultiplier > 1f ? priceMultiplier : 1f;
            Effect = effect;
        }

        /// <summary>
        /// Пересчитывает и сразу сохраняет стоимость следующей покупки. Не списывает деньги и не применяет
        /// эффект.
        /// </summary>
        public void IncreasePrice()
        {
            // Каждый шаг начинается с уже округлённой текущей цены, а не с BasePrice. Например, для
            // начальной цены 50 первые значения будут 50, 75, 112. Двойная точность и ограничение сверху
            // не позволяют переполнению int сделать следующую цену отрицательной.
            double scaled = (double)CurrentPrice * PriceMultiplier;
            CurrentPrice = scaled >= int.MaxValue
                ? int.MaxValue
                : Mathf.Max(1, Mathf.RoundToInt((float)scaled));
            SaveService.SaveShopPrice(Id, CurrentPrice);
        }
    }
}