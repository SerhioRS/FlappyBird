using Game.Configs;
using Game.Core;
using Game.Weapons;
using UnityEngine;

namespace Game.Units
{
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(UnitHealth))]
    [RequireComponent(typeof(UnitCombat))]
    [RequireComponent(typeof(UnitFollow))]
    public sealed class Unit : MonoBehaviour
    {
        [SerializeField] private UnitConfig _config;
        [SerializeField] private LayerMask _enemyLayer;

        private UnitHealth _health;
        private UnitCombat _combat;
        private UnitFollow _follow;
        private Gun _gun;

        public bool IsAlive => _health != null && _health.IsAlive;

        private void Awake()
        {
            _health = GetComponent<UnitHealth>();
            _combat = GetComponent<UnitCombat>();
            _follow = GetComponent<UnitFollow>();
            _gun = GetComponentInChildren<Gun>(true);
        }

        public void Initialize(
            GameEvents events,
            Transform anchor,
            Vector3 formationOffset,
            UnitConfig config = null)
        {
            UnitConfig resolvedConfig = config != null ? config : _config;
            _health.Initialize(events, resolvedConfig);
            _combat.Initialize(events, resolvedConfig, _enemyLayer);
            _follow.Initialize(events, anchor, formationOffset);
            _gun?.Initialize(events, transform);
        }

        public void SetFormationOffset(Vector3 offset) => _follow.SetFormationOffset(offset);
    }
}
