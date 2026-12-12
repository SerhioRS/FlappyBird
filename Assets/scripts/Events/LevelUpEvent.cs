namespace Game.Events
{
     /// <summary>
     /// Сигнал об одном пройденном пороге опыта. При крупной награде несколько таких событий могут прийти до
     /// единственного итогового <see cref="ExpChangedEvent"/>.
     /// </summary>
     public readonly struct LevelUpEvent
    {
        /// <summary>Достигнутый уровень после увеличения счётчика, а не величина прироста.</summary>
        public readonly int NewLevel;

        /// <summary>
        /// Фиксирует очередной достигнутый уровень для отряда, сложности противников и анимации UI.
        /// </summary>
        /// <param name="newLevel">Текущий абсолютный уровень игрока после перехода.</param>
        public LevelUpEvent(int newLevel) => NewLevel = newLevel;
    }

    /// <summary>
    /// Снимок шкалы прогресса. Используется и для первой отрисовки загруженного состояния, и после
    /// распределения новой награды по уровням.
    /// </summary>
    public readonly struct ExpChangedEvent
    {
        /// <summary>Накопленный опыт внутри текущего уровня после вычета уже пройденных порогов.</summary>
        public readonly float CurrentExp;
        /// <summary>Полный порог этого уровня, а не оставшееся до перехода количество опыта.</summary>
        public readonly float ExpToNextLevel;
        /// <summary>Номер уровня, которому относятся оба значения опыта.</summary>
        public readonly int CurrentLevel;

        /// <summary>Передаёт согласованные данные для меток уровней, текста и доли заполнения шкалы.</summary>
        /// <param name="currentExp">Остаток опыта на текущем уровне.</param>
        /// <param name="expToNextLevel">Знаменатель при расчёте заполнения.</param>
        /// <param name="currentLevel">Достигнутый на момент публикации уровень.</param>
        public ExpChangedEvent(float currentExp, float expToNextLevel, int currentLevel)
        {
            CurrentExp = currentExp;
            ExpToNextLevel = expToNextLevel;
            CurrentLevel = currentLevel;
        }

        
    }
}