using Game.Events;

namespace Game.Expiriance
{
    public interface IExpiriance
    {
        int Currentlevel {get;}
        float CurrentExp {get;}
        public void AddExp(float amount);
    }
}