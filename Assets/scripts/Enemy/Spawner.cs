using UnityEngine;

public class Spawner : MonoBehaviour
{
   [SerializeField] private Enemy _spawnEnemy;
   [SerializeField] private float _interval = 2f, _randomOffset = 4f;
   [SerializeField] private Transform _playerTransform;

    private float _timer;

    private Player _player;

    private void Awake()
    {
        _player = FindAnyObjectByType<Player>();
    }

    private void Update()
        {
            _timer += Time.deltaTime;
            if (_timer >= _interval)
            {
                _timer = 0f;
                Spawn();
            }
    }

    private float RandOffset() {
        return Random.Range(-_randomOffset, _randomOffset);
    }

    

    private void Spawn() {
        Vector3 pos = transform.position;
        pos.z += RandOffset();
        
        Enemy newEnemy = Instantiate(_spawnEnemy, pos, Quaternion.identity);

        newEnemy.SetTarget(_playerTransform);
    }
}
