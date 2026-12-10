using UnityEngine;

namespace Game.Buffs
{
    /// <summary>
    /// Эффект бонуса. Отдельная стратегия под каждый исход,
    /// чтобы сервис бонусов не разрастался условиями.
    /// </summary>
    public interface IBuffEffect
    {
        void Apply(int score, Vector3 origin);
    }
}
