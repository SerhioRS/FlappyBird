using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Bullet : MonoBehaviour
{
    [SerializeField] private float _lifetime = 5f, _damage = 1f;
    private Rigidbody _rb;

    public float Damage => _damage;


    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
    }

    private void Start()
    {
        Destroy(gameObject, _lifetime);
    }

    public void Launch(Vector3 direction, float force)
    {
        _rb.AddForce(direction.normalized * force, ForceMode.Impulse);
    }
}
