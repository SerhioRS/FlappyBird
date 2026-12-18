using Game.Core.Events;
using Game.Events;
using Game.Upgrades;
using UnityEngine;

namespace Game.Economy
{
    /// <summary>
    /// Преобразует сообщение о гибели противника в одно начисление монет. Не управляет опытом или удалением
    /// врага: это отдельные реакции на тот же <c>EnemyDiedEvent</c>.
    /// </summary>
    public sealed class MoneyRewardService
    {
        /// <summary>Шина, на которой хранится подписка на награды за противников.</summary>
        private readonly IEventBus _events;
        /// <summary>Тот же кошелёк, из которого магазин списывает стоимость покупок.</summary>
        private readonly Wallet _wallet;
        /// <summary>Источник множителя дохода на момент получения награды.</summary>
        private readonly PlayerUpgrades _upgrades;

        /// <summary>Запоминает зависимости и сразу регистрирует обработчик гибели врага.</summary>
        /// <param name="events">Шина текущей сцены.</param>
        /// <param name="wallet">Кошелёк получателя наград.</param>
        /// <param name="upgrades">Коэффициенты игрока; без них применяется множитель 1.</param>
        public MoneyRewardService(IEventBus events, Wallet wallet, PlayerUpgrades upgrades)
        {
            _events = events;
            _wallet = wallet;
            _upgrades = upgrades;

            // При штатном порядке сборки эта подписка идёт раньше начисления опыта. Даже если награда
            // повышает уровень, монеты считаются с коэффициентом до повышения.
            _events.Subscribe<EnemyDiedEvent>(OnEnemyDied);
        }

        /// <summary>Снимает подписку на награды. Уже зачисленные деньги остаются в кошельке.</summary>
        public void Dispose() => _events.Unsubscribe<EnemyDiedEvent>(OnEnemyDied);

        /// <summary>
        /// Умножает готовую денежную награду противника на бонус игрока, округляет и передаёт результат
        /// кошельку.
        /// </summary>
        /// <param name="e">Значение <c>Reward</c> уже включает коэффициент сложности врага.</param>
        private void OnEnemyDied(EnemyDiedEvent e) 
        {
            // Повторно коэффициент врага здесь не применяем. Округление двухступенчатое: сначала в
            // Enemy.OnDied, затем после применения MoneyMultiplier.
            float multiplier = _upgrades != null ? _upgrades.MoneyMultiplier : 1f;
            // Расчёт через double с насыщением защищает кошелёк от RoundToInt-переполнения на высоких
            // уровнях: награда не может неожиданно стать отрицательной или бесконечной.
            double scaledReward = e.Reward * (double)multiplier;
            int finalReward;
            if (double.IsNaN(scaledReward) || scaledReward <= 0d) finalReward = 0;
            else if (scaledReward >= int.MaxValue) finalReward = int.MaxValue;
            else finalReward = (int)System.Math.Round(scaledReward);

            Debug.Log($"<color=orange>[MoneyService]</color> Пришло событие смерти! Награда от врага: {e.Reward}. Множитель игрока: {multiplier}. К начислению: {finalReward}");

            // Wallet.Add отклонит неположительную сумму. При успешном начислении он сам отправит
            // MoneyChangedEvent до возврата из этого обработчика.
            _wallet.Add(finalReward);
        }
    }
}