using System;
using Game.Core;
using UnityEngine;

namespace Game.Weapons
{
    /// <summary>Creates visual effects without making projectiles depend on VFX.</summary>
    public sealed class ImpactEffectService : IDisposable
    {
        private readonly GameEvents _events;
        private readonly GameObject _prefab;

        public ImpactEffectService(GameEvents events, GameObject prefab)
        {
            _events = events;
            _prefab = prefab;
            _events.ImpactOccurred += OnImpactOccurred;
        }

        private void OnImpactOccurred(ImpactRequest request)
        {
            if (_prefab == null) return;

            Quaternion rotation = request.Normal.sqrMagnitude > 0.0001f
                ? Quaternion.LookRotation(request.Normal)
                : Quaternion.identity;
            GameObject effect = Object.Instantiate(_prefab, request.Position, rotation);
            Object.Destroy(effect, 2f);
        }

        public void Dispose() => _events.ImpactOccurred -= OnImpactOccurred;
    }
}
