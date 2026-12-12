using System;
using Game.Units;
using UnityEngine;

namespace Game.Buffs
{
    /// <summary>
    /// Отрицательный эффект: сокращает отряд, не нанося урона моделям здоровья. Удаление последнего бойца
    /// может завершить игру.
    /// </summary>
    public sealed class RemoveUnitsEffect : IBuffEffect
    {
        /// <summary>Сервис, который определяет порядок удаления и обрабатывает опустевший отряд.</summary>
        private readonly IUnitService _units;

        /// <summary>Связывает эффект с составом текущей сцены.</summary>
        /// <param name="units">Сервис отряда для массового удаления.</param>
        /// <exception cref="ArgumentNullException">Сервис отряда не передан.</exception>
        public RemoveUnitsEffect(IUnitService units) =>
            _units = units ?? throw new ArgumentNullException(nameof(units));

        /// <summary>
        /// Передаёт модуль заряда как число удалений. Сервис начинает с конца списка и останавливается, если
        /// отряд опустел.
        /// </summary>
        /// <param name="score">Отрицательный заряд, например −2 означает удаление до двух бойцов.</param>
        /// <param name="origin">Место подбора. На порядок удаления не влияет, ближайший боец не выбирается.</param>
        public void Apply(int score, Vector3 origin) => _units.RemoveRange(Mathf.Abs(score));
    }
}
