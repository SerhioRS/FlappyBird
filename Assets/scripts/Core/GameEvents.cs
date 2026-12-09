using System;
using Game.Buffs;
using Game.Enemy;
using Game.Units;
using Game.Weapons;
using UnityEngine;

namespace Game.Core
{
    public enum GameState
    {
        Running,
        Won,
        Lost
    }

    public enum GameResult
    {
        Win,
        Lose
    }

    public readonly struct PlayerMoveInput
    {
        public readonly float Horizontal;

        public PlayerMoveInput(float horizontal) => Horizontal = horizontal;
    }

    public readonly struct DamageRequest
    {
        public readonly IDamageable Target;
        public readonly float Amount;
        public readonly Vector3 Position;

        public DamageRequest(IDamageable target, float amount, Vector3 position)
        {
            Target = target;
            Amount = amount;
            Position = position;
        }
    }

    public readonly struct ArmyChangeRequest
    {
        public readonly int Amount;
        public readonly Vector3 Position;

        public ArmyChangeRequest(int amount, Vector3 position)
        {
            Amount = amount;
            Position = position;
        }
    }

    public readonly struct WeaponFireRequest
    {
        public readonly Vector3 Position;
        public readonly Quaternion Rotation;
        public readonly Vector3 Direction;
        public readonly float Damage;
        public readonly float Speed;
        public readonly float Lifetime;

        public WeaponFireRequest(
            Vector3 position,
            Quaternion rotation,
            Vector3 direction,
            float damage,
            float speed,
            float lifetime)
        {
            Position = position;
            Rotation = rotation;
            Direction = direction;
            Damage = damage;
            Speed = speed;
            Lifetime = lifetime;
        }
    }

    public readonly struct ImpactRequest
    {
        public readonly Vector3 Position;
        public readonly Vector3 Normal;

        public ImpactRequest(Vector3 position, Vector3 normal)
        {
            Position = position;
            Normal = normal;
        }
    }

    public readonly struct BuffHitRequest
    {
        public readonly BuffPickup Pickup;
        public readonly Bullet Bullet;

        public BuffHitRequest(BuffPickup pickup, Bullet bullet)
        {
            Pickup = pickup;
            Bullet = bullet;
        }
    }

    public readonly struct GameSnapshot
    {
        public readonly GameState State;
        public readonly float Remaining;
        public readonly int Units;
        public readonly int Kills;

        public GameSnapshot(GameState state, float remaining, int units, int kills)
        {
            State = state;
            Remaining = remaining;
            Units = units;
            Kills = kills;
        }
    }

    /// <summary>
    /// A scene-scoped event bus. Publishers do not know who handles their events,
    /// and handlers do not call each other directly.
    /// </summary>
    public sealed class GameEvents
    {
        public bool IsRunning { get; private set; }

        public event Action StartRequested;
        public event Action GameStarted;
        public event Action<GameResult> GameEnded;
        public event Action<PlayerMoveInput> PlayerMoved;
        public event Action<DamageRequest> DamageRequested;
        public event Action<Unit> UnitDied;
        public event Action<Enemy> EnemyDied;
        public event Action<ArmyChangeRequest> ArmyChangeRequested;
        public event Action<int> ArmyChanged;
        public event Action<WeaponFireRequest> WeaponFired;
        public event Action<Bullet> ProjectileReleased;
        public event Action<ImpactRequest> ImpactOccurred;
        public event Action<BuffHitRequest> BuffHitRequested;
        public event Action<BuffPickup> BuffReleased;
        public event Action<GameSnapshot> SnapshotChanged;

        public void RequestStart() => StartRequested?.Invoke();

        public void Begin()
        {
            if (IsRunning) return;

            IsRunning = true;
            GameStarted?.Invoke();
        }

        public void End(GameResult result)
        {
            if (!IsRunning) return;

            IsRunning = false;
            GameEnded?.Invoke(result);
        }

        public void PublishPlayerMove(float horizontal) =>
            PlayerMoved?.Invoke(new PlayerMoveInput(horizontal));

        public void RequestDamage(IDamageable target, float amount, Vector3 position) =>
            DamageRequested?.Invoke(new DamageRequest(target, amount, position));

        public void PublishUnitDied(Unit unit) => UnitDied?.Invoke(unit);
        public void PublishEnemyDied(Enemy enemy) => EnemyDied?.Invoke(enemy);

        public void RequestArmyChange(int amount, Vector3 position) =>
            ArmyChangeRequested?.Invoke(new ArmyChangeRequest(amount, position));

        public void PublishArmyChanged(int count) => ArmyChanged?.Invoke(count);

        public void PublishWeaponFire(
            Vector3 position,
            Quaternion rotation,
            Vector3 direction,
            float damage,
            float speed,
            float lifetime) =>
            WeaponFired?.Invoke(new WeaponFireRequest(
                position, rotation, direction, damage, speed, lifetime));

        public void PublishProjectileReleased(Bullet bullet) =>
            ProjectileReleased?.Invoke(bullet);

        public void PublishImpact(Vector3 position, Vector3 normal) =>
            ImpactOccurred?.Invoke(new ImpactRequest(position, normal));

        public void RequestBuffHit(BuffPickup pickup, Bullet bullet) =>
            BuffHitRequested?.Invoke(new BuffHitRequest(pickup, bullet));

        public void PublishBuffReleased(BuffPickup pickup) =>
            BuffReleased?.Invoke(pickup);

        public void PublishSnapshot(GameSnapshot snapshot) =>
            SnapshotChanged?.Invoke(snapshot);
    }
}
