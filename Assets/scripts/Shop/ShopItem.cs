using Game.Upgrades;

namespace Game.Shop
{
    public sealed class ShopItem
    {
        public int Id {get;}
        public string DisplayName {get;}
        public int Price {get;}
        public IUpgrageEffect Effect {get;}

        public ShopItem(int id, string displayName, int price, IUpgrageEffect effect)
        {
            Id = id;
            DisplayName = displayName;
            Price = price;
            Effect = effect;
        }
    }
}