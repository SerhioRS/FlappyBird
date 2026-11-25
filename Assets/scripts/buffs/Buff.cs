using UnityEngine;

public class Buff : MonoBehaviour
{

   private void OnTriggerEnter(Collider other)
{
    if (other.gameObject.TryGetComponent<Bullet>(out Bullet bullet))
    {
        Destroy(bullet.gameObject);
        FindFirstObjectByType<Buffs>()?.IncrementScore();
    }

    if (other.gameObject.TryGetComponent<Unit>(out Unit unit))
    {
        Buffs buffs = FindFirstObjectByType<Buffs>();
       
        if (buffs != null)
        {
            unit.Spawn(unit.transform, buffs.CurrentScore);
        }
    }
}
}
