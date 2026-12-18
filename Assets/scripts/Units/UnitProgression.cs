using UnityEngine;

namespace Game.Units
{
    /// <summary>
    /// Личный прогресс одного бойца. Хранит уровень и остаток опыта внутри уровня, не завися от общего
    /// прогресса игрока и других участников отряда.
    /// </summary>
    public sealed class UnitProgression
    {
        /// <summary>Порог перехода с первого уровня на второй в очках опыта.</summary>
        private const float BaseExpRequired = 100f;

        /// <summary>Во сколько раз растёт каждый следующий порог.</summary>
        private const float ExpMultiplier = 1.7f;

        /// <summary>Текущий уровень бойца, начиная с первого.</summary>
        public int Level { get; private set; } = 1;

        /// <summary>Накопленный опыт внутри текущего уровня.</summary>
        public float CurrentExp { get; private set; }

        /// <summary>Полный порог перехода на следующий уровень для текущего уровня.</summary>
        public float ExpToNextLevel => BaseExpRequired * Mathf.Pow(ExpMultiplier, Level - 1);

        /// <summary>Сбрасывает прогресс к первому уровню при выдаче бойца из пула.</summary>
        public void Reset()
        {
            Level = 1;
            CurrentExp = 0f;
        }

        /// <summary>
        /// Добавляет опыт и поднимает уровень столько раз, сколько позволяет накопленная сумма.
        /// </summary>
        /// <param name="amount">Положительное количество опыта.</param>
        /// <returns>Число пройденных уровней за одно начисление.</returns>
        public int AddExp(float amount)
        {
            if (amount <= 0f) return 0;

            CurrentExp += amount;
            int gained = 0;
            while (CurrentExp >= ExpToNextLevel)
            {
                CurrentExp -= ExpToNextLevel;
                Level++;
                gained++;
            }

            return gained;
        }
    }
}
