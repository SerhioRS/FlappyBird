using UnityEngine;

public class Unit : MonoBehaviour
{
    [SerializeField] private float _hitPoints = 3;
    [SerializeField] private Unit _unitPrefab;
    
    public void Spawn(Transform spawnPoint, int count) {
        Player player = spawnPoint.GetComponentInParent<Player>();
        for (int i = 0; i < count; i++){
            Vector3 newSpawnPoint = new Vector3(spawnPoint.position.x, spawnPoint.position.y, spawnPoint.position.z - 0.3f * (i + 1));
            Instantiate(_unitPrefab, newSpawnPoint, Quaternion.identity, player.transform);
        }
    }

    private void Damage(float damage) {
        _hitPoints -= damage;

        if (_hitPoints <= 0) {
            Destroy(gameObject);
        }
    }
    
    void OnCollisionEnter(Collision other)
    {
        if(other.gameObject.TryGetComponent<Enemy>(out Enemy enemy)) {
            Damage(enemy.Damage);
        }
    }
}
