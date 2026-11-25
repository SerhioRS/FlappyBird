using UnityEngine;

public class Gun : MonoBehaviour
{
   [SerializeField] private Transform _bulletSpawner;
   [SerializeField] private Bullet _bulletPrefab;
   [SerializeField] private float _interval = 0.5f, _shootForce = 4f;

    private Bullet _bullet;

    private float _timer;

   private void Awake() {
        _bullet = GetComponent<Bullet>();
   }

   private void Update() {
        _timer += Time.deltaTime;
        if (_timer >= _interval)
        {
            _timer = 0f;
            Shoot();
        }
   }
   
   private void Shoot(){
        Bullet bullet = Instantiate(_bulletPrefab, _bulletSpawner.position, Quaternion.identity);

        bullet.Launch(- Vector3.right, _shootForce);
   }
}
