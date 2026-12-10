using Game.Core.Events;
using Game.Events;

namespace Game.Economy
{
    public sealed class Wallet
    {
        private readonly IEventBus _events;

        public int Money {get; private set;}

        public Wallet(IEventBus events, int initial = 0)
        {
            _events = events;
            Money = initial;
        }

        public void Add(int amount)
        {
            if(amount <= 0 ) return;
            
            Money += amount;

            _events.Publish(new MoneyChangedEvent(Money, amount));
        }

        public bool TrySpend(int amount)
        {
            if(amount <= 0) return false;
            if(Money < amount) return false;

            Money  -= amount;
            _events.Publish(new MoneyChangedEvent(Money, -amount));
            
            return true;
        }
    }
}