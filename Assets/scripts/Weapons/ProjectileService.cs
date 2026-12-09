using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Weapons
{
    /// <summary>
    /// Owns projectile pooling. Guns only decide when to fire, while bullets only
    /// decide when they should be returned.
    /// </summary>
    public sealed class ProjectileService : IDisposable
    {
        private readonly GameEvents _events;
        private readonly PrefabPool<Bullet> _pool;
        private readonly HashSet<Bullet> _activeBullets = new();

        public ProjectileService(GameEvents events, Bullet bulletPrefab)
        {
            _events = events;
            _pool = new PrefabPool<Bullet>(bulletPrefab, null, capacity: 32, maxSize: 512);
            _events.WeaponFired += OnWeaponFired;
            _events.ProjectileReleased += OnProjectileReleased;
            _events.GameStarted += OnGameStarted;
        }

        private void OnWeaponFired(WeaponFireRequest request)
        {
            if (!_events.IsRunning) return;

            Bullet bullet = _pool.Get();
            bullet.transform.SetParent(null);
            bullet.transform.SetPositionAndRotation(request.Position, request.Rotation);
            bullet.Initialize(_events, request.Damage, request.Lifetime);
            bullet.Launch(request.Direction, request.Speed);
            _activeBullets.Add(bullet);
        }

        private void OnProjectileReleased(Bullet bullet)
        {
            if (!_activeBullets.Remove(bullet)) return;
            _pool.Release(bullet);
        }

        private void OnGameStarted()
        {
            if (_activeBullets.Count == 0) return;

            Bullet[] bullets = new Bullet[_activeBullets.Count];
            _activeBullets.CopyTo(bullets);
            foreach (Bullet bullet in bullets) bullet.Return();
        }

        public void Dispose()
        {
            _events.WeaponFired -= OnWeaponFired;
            _events.ProjectileReleased -= OnProjectileReleased;
            _events.GameStarted -= OnGameStarted;
        }
    }
}
