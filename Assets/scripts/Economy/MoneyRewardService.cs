using Game.Core.Events;
using Game.Events;

namespace Game.Economy
{
    public sealed class MoneyRewardService
    {
        private readonly IEventBus _events;
        private readonly Wallet _wallet;

        public MoneyRewardService(IEventBus events, Wallet wallet)
        {
            _events = events;
            _wallet = wallet;

            _events.Subscribe<EnemyDiedEvent>(OnEnemyDied);
        }

        public void Dispose() => _events.Unsubscribe<EnemyDiedEvent>(OnEnemyDied);

        private void OnEnemyDied(EnemyDiedEvent e) => _wallet.Add(e.Reward);
    }
}