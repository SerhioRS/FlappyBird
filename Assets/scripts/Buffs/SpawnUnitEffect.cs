using System;
using Game.Units;
using UnityEngine;

namespace Game.Buffs
{
    /// <summary>
    /// Положительный эффект: добавляет не больше бойцов, чем позволяют заряд предмета и оставшиеся места, без
    /// обращения к магазину или кошельку.
    /// </summary>
    public sealed class SpawnUnitsEffect : IBuffEffect
    {
        /// <summary>Сервис отряда, предоставляющий актуальную численность и способ выдачи.</summary>
        private readonly IUnitService _units;

        /// <summary>Привязывает стратегию к отряду, который получит подкрепление.</summary>
        /// <param name="units">Сервис состава текущей сцены.</param>
        /// <exception cref="ArgumentNullException">Сервис отряда не передан.</exception>
        public SpawnUnitsEffect(IUnitService units) =>
            _units = units ?? throw new ArgumentNullException(nameof(units));

        /// <summary>
        /// Вычисляет число свободных мест и по одному запрашивает новых бойцов, не сохраняя лишний заряд.
        /// </summary>
        /// <param name="score">Положительное число запрошенных бойцов.</param>
        /// <param name="origin">Опорная точка спавна. Непустой отряд размещает пополнение вокруг лидера.</param>
        public void Apply(int score, Vector3 origin)
        {
            // Например, при 15 бойцах из 16 даже заряд +3 даёт только одного. Сам Spawn лимит не проверяет,
            // поэтому ограничение применяется до цикла.
            int count = Mathf.Min(score, _units.Max - _units.Count);

            // Каждый вызов сразу добавляет бойца в отряд. Следующий поиск позиции уже видит появившегося
            // соседа.
            for (int i = 0; i < count; i++)
            {
                _units.Spawn(origin);
            }
        }
    }
}
