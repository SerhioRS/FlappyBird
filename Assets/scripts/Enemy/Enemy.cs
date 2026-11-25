using UnityEngine;

public class Enemy : MonoBehaviour
{
    [SerializeField] private float _moveSpeed, _damage, _hitPoints = 3;
    private Transform _targetPoint;
    private Rigidbody _rb;

    public float Damage => _damage;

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
    }

    
    private void OnCollisionEnter(Collision other)
    {
        if (other.gameObject.TryGetComponent<Bullet>(out Bullet bullet)) {
            Destroy(bullet.gameObject);

            TakeDamage(bullet.Damage);

            if(_hitPoints <= 0 ){
                Destroy(gameObject);
            }
        }
    }
}