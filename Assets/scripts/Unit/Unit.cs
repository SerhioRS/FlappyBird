using System;
using Game.Configs;
using Game.Core;
using Game.Enemy;
using UnityEngine;
using Game.Player;

namespace Game.Units
{
    [RequireComponent(typeof(Collider))]
    public sealed class Unit : MonoBehaviour, IDamageable
    {
        [SerializeField] private UnitConfig _config;
        [SerializeField] private LayerMask _enemyLayer;
        [SerializeField] private float _modelYOffset;
       
        private Animator _unitAnim;
                                                       
        private float _hitPoints;
        public float HitPoints => _hitPoints;
        public event Action<Unit> Died;
        private void OnEnable() => _hitPoints = _config.HitPoints;
        private float _detectRadius;
        private Enemy.Enemy _currentTarget;

        private Player.Player _player;

         private static readonly int _horisontalMove = Animator.StringToHash("horisontalMove"); 


        public void Awake()
        {
            _detectRadius = _config.FindEnemyRadius * _config.FindEnemyRadius;
            _player = GetComponentInParent<Player.Player>();
            
            _unitAnim = GetComponent<Animator>();
        }

        private void UpdateTarget ()
        {
            if(_currentTarget != null)
            {
                float sqrDist = (_currentTarget.transform.position - transform.position).sqrMagnitude;
                
                if(sqrDist <= _detectRadius && _currentTarget.isActiveAndEnabled)
                {
                    return;
                }

                _currentTarget = null;
            }

            Collider[] hits = Physics.OverlapSphere(transform.position, _detectRadius, _enemyLayer);
             

            float closestSqrtDist = float.MaxValue;
            Enemy.Enemy closestEnemy = null;

            foreach (Collider hit in hits)
            {
                if (hit.TryGetComponent<Enemy.Enemy>(out Enemy.Enemy enemy))
                {
                    float sqrDist = (enemy.transform.position - transform.position).sqrMagnitude;
                    if(sqrDist < closestSqrtDist)
                    {
                        closestSqrtDist = sqrDist;
                        closestEnemy = enemy;
                    }
                }
            }
            _currentTarget = closestEnemy;
        }

        private void RotateTowardsTarget()
        {
            if (_currentTarget == null || !_currentTarget.isActiveAndEnabled){ 
                transform.rotation =  Quaternion.Euler(0f, -53.464f, 0f);
                return;
            }

            Vector3 direction = (_currentTarget.transform.position - transform.position).normalized;

            if (direction.sqrMagnitude < 0.0001f) return;

            Quaternion targetRotation = Quaternion.LookRotation(direction);

             if (Mathf.Abs(_modelYOffset) > 0.01f)
            {
                targetRotation *= Quaternion.Euler(0, _modelYOffset, 0);
            }
            
            targetRotation.z = 0f;
            targetRotation.x = 0f;

            Quaternion newRotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                600f * Time.deltaTime
            );

            transform.rotation = newRotation;
        }


        public void TakeDamage(float amount)
        {
            _hitPoints -= amount;
            if(_hitPoints <= 0) Died?.Invoke(this);
        }

        private void Update()
        {
             _unitAnim.SetFloat(_horisontalMove, _player.Rb.linearVelocity.magnitude); 

            UpdateTarget();
           
            RotateTowardsTarget();
        }

        private void OnDrawGizmos()
{
    if (Application.isPlaying && _currentTarget != null)
    {
        // Синяя линия — куда сейчас смотрит юнит (ось Z)
        Gizmos.color = Color.blue;
        Gizmos.DrawRay(transform.position, transform.forward * 3f);

        // Зеленая линия — куда он должен смотреть (на врага)
        Vector3 dir = (_currentTarget.transform.position - transform.position).normalized;
        dir.y = 0; 
        Gizmos.color = Color.green;
        Gizmos.DrawRay(transform.position, dir * 3f);
    }
}
    }
}