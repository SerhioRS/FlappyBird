namespace Game.Core.Combat
{
    /// <summary>
    /// Всё, что может получить урон.
    /// </summary>
    public interface IDamageable
    {
        void TakeDamage(float amount);
    }
}
