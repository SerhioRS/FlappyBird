using UnityEngine;

public class Buff : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.TryGetComponent<Bullet>(out Bullet bullet))
        {
            Destroy(bullet.gameObject);
            GameEvents.ChangeScore(+1);
        }

        if (other.gameObject.TryGetComponent<Unit>(out Unit unit))
        {    
            GameEvents.RaiseUnitPickedUp(unit);
            Destroy(gameObject);
        }
    }
}
