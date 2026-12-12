using Game.Events;

namespace Game.Expiriance
{
    /// <summary>
    /// Минимальный контракт прогресса игрока. Разделяет номер достигнутого уровня и накопленный внутри него
    /// опыт, не привязывая потребителя к формуле порога.
    /// </summary>
    public interface IExpiriance
    {
        /// <summary>Абсолютный номер уровня, начиная с 1 в новой игре.</summary>
        int Currentlevel {get;}

        /// <summary>Остаток опыта на текущем уровне, а не суммарная награда за всё время.</summary>
        float CurrentExp {get;}

        /// <summary>Прибавляет опыт и выполняет все переходы, для которых достигнут порог.</summary>
        /// <param name="amount">Количество полученного опыта; неположительные начисления не учитываются.</param>
        public void AddExp(float amount);
    }
}