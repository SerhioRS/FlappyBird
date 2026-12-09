using System;

namespace Game.Core
{
    /// <summary>
    /// The only place that turns a damage request into a call on a damageable target.
    /// Collisions and projectiles merely report what happened.
    /// </summary>
    public sealed class DamageHandler : IDisposable
    {
        private readonly GameEvents _events;

        public DamageHandler(GameEvents events)
        {
            _events = events;
            _events.DamageRequested += OnDamageRequested;
        }

        private void OnDamageRequested(DamageRequest request)
        {
            if (request.Amount <= 0f) return;
            request.Target?.TakeDamage(request.Amount);
        }

        public void Dispose() => _events.DamageRequested -= OnDamageRequested;
    }
}
