using System;
using Game.Core;
using Game.Units;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Game.Weapons
{
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(Collider))]
    public sealed class Bullet : MonoBehaviour
    {
        private float _damage;
        private float _lifetime;
        private float _timer;
        private bool _active;
        private Action<Bullet> _release;

        [SerializeField] private GameObject _bloodBurstPrefub;

        public void Init(float damage, float lifetime, Action<Bullet> release)
        {
            _damage = damage;
            _lifetime = lifetime;
            _release = release;
            _timer = 0f;
            _active = true;
        }

        public void Launch(Vector3 direction, float force)
        {
            Rigidbody rb = GetComponent<Rigidbody>();
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.AddForce(direction.normalized * force, ForceMode.Impulse);
        }

        public void Return()
        {
            if (!_active) return;
            _active = false;
            _release?.Invoke(this);
        }

        private void Update()
        {
            if (!_active) return;
            _timer += Time.deltaTime;
            if (_timer >= _lifetime) Return();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_active) return;
            if (other.TryGetComponent<Unit>(out _)) return;

            if (other.TryGetComponent<IDamageable>(out var target))
            {
                if (_bloodBurstPrefub != null)
                {
                    Vector3 direction = transform.forward;

                    if(Physics.Raycast(transform.position - direction, direction, out RaycastHit hit, 2f))
                    {
                        GameObject blood = Instantiate(_bloodBurstPrefub, hit.point, Quaternion.LookRotation(hit.normal)); 
                        Destroy(blood, 2f);  
                    }
                    
                }
                else
                {
                     Instantiate(_bloodBurstPrefub, transform.position, Quaternion.identity);
                }

                target.TakeDamage(_damage);
                Return();
            }
        }
    }
}