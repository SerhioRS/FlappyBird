using UnityEngine;

public class BuffSpawner : MonoBehaviour
{
   [SerializeField] private Buff _buffPrefab;
   [SerializeField] private float _spawnIntervalRange = 10f, 
    _interval = 3f, _spawnPointRangeX = 2f; 

    [SerializeField] private int  _minScoreRange = -3, _maxScoreRange = 1;
   
   private float _timer;

   private void Spawn() {
        float spawnPointRandomOffset = Random.Range(-_spawnPointRangeX, _spawnPointRangeX);
        
        Vector3 pos = transform.position;

        pos.z += spawnPointRandomOffset;

        Instantiate(_buffPrefab, pos, Quaternion.identity);

        _buffPrefab.GetComponent<Buffs>().SetStartScore(Random.Range(_minScoreRange, _maxScoreRange)); 
        
   }

   private void Update() {
        _timer += Time.deltaTime;

        if (_timer >= _interval)
        {
            _timer = 0f;
            Spawn();
            _interval = Random.Range(1f, _spawnIntervalRange);
        }
            
   }
}
