using Game.Save;
using Game.Upgrades;
using UnityEngine;

namespace Game.Shop
{
    public sealed class ShopItem
    {
        public int Id {get;}
        public string DisplayName {get;}
        public int BasePrice {get;}
        public float PriceMultiplier { get; }
        public int CurrentPrice { get; private set; }
        public IUpgrageEffect Effect {get;}

        public ShopItem(int id, string displayName, int basePrice, int startPrice, IUpgrageEffect effect,  float priceMultiplier = 1.5f)
        {
            Id = id;
            DisplayName = displayName;
            BasePrice = basePrice;
            CurrentPrice = SaveService.GetShopPrice(id, startPrice);
            PriceMultiplier = priceMultiplier;
            Effect = effect;
        }

        public void IncreasePrice()
        {
            CurrentPrice = Mathf.RoundToInt(CurrentPrice * PriceMultiplier);
            SaveService.SaveShopPrice(Id, CurrentPrice);
        }
    }
}