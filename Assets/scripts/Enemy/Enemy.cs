using UnityEngine;

public class Enemy : MonoBehaviour
{
    [SerializeField] private float _moveSpeed, _damage, _hitPoints = 3, attackInterval = 1.4f;
    private Transform _targetPoint;
    private Rigidbody _rb;

    public float Damage => _damage;
    public float AttackInterval => attackInterval;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
    }

    private void FixedUpdate()
    {
        if (_targetPoint == null) return;

        Vector3 direction = (_targetPoint.position - transform.position).normalized;
        _rb.MovePosition(transform.position + direction * _moveSpeed * Time.fixedDeltaTime);
    }

    public void SetTarget(Transform target) {
        _targetPoint = target;
    }

    private void TakeDamage(float damage) {
        _hitPoints -= damage;

        if(_hitPoints <= 0 ){
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.TryGetComponent<Bullet>(out Bullet bullet)) {
            Destroy(bullet.gameObject);

            TakeDamage(bullet.Damage);
        }
    }
}