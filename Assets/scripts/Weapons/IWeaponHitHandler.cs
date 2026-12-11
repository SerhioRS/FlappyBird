namespace Game.Weapons
{
    /// <summary>
    /// Решение о попадании выстрела-луча: фильтрация целей и нанесение урона.
    /// Отделяет стрельбу (UnitWeapon) от правил боя.
    /// </summary>
    public interface IWeaponHitHandler
    {
        /// <summary>
        /// Возвращает true, если попадание принято и луч дальше не идёт
        /// (эквивалент возврата пули в пул после столкновения).
        /// </summary>
        bool TryConsume(in WeaponHit hit);
    }
}
