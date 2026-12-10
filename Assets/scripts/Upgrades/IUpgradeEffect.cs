namespace Game.Upgrades
{
    public interface IUpgrageEffect
    {
        void Apply();
        bool CanApply();
    }
}