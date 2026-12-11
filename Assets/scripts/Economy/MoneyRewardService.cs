using Game.Core.Events;
using Game.Events;
using Game.Upgrades; // <-- Добавили пространство имен для PlayerUpgrades
using UnityEngine;

namespace Game.Economy
{
    public sealed class MoneyRewardService
    {
        private readonly IEventBus _events;
        private readonly Wallet _wallet;
        private readonly PlayerUpgrades _upgrades;

        public MoneyRewardService(IEventBus events, Wallet wallet, PlayerUpgrades upgrades)
        {
            _events = events;
            _wallet = wallet;
            _upgrades = upgrades;

            _events.Subscribe<EnemyDiedEvent>(OnEnemyDied);
        }

        public void Dispose() => _events.Unsubscribe<EnemyDiedEvent>(OnEnemyDied);

        private void OnEnemyDied(EnemyDiedEvent e) 
        {
            float multiplier = _upgrades != null ? _upgrades.MoneyMultiplier : 1f;
            
            int finalReward = Mathf.RoundToInt(e.Reward * multiplier);
            
            _wallet.Add(finalReward);

        }
    }
}