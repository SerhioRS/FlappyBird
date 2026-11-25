using UnityEngine;

public class Unit : MonoBehaviour
{
    [SerializeField] private float _hitPoints = 3;
    public void Damage(float damage)
    {
        _hitPoints -= damage;
        if (_hitPoints <= 0)
        {
            GameEvents.RaiseUnitDied(this);
        }
    }
    
    void OnCollisionEnter(Collision other)
    {
        if(other.gameObject.TryGetComponent<Enemy>(out Enemy enemy)) {
            Damage(enemy.Damage);
        }
    }
}
