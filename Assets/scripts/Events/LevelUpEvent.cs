namespace Game.Events
{
     public readonly struct LevelUpEvent
    {
        public readonly int NewLevel;
        public LevelUpEvent(int newLevel) => NewLevel = newLevel;
    }

    public readonly struct ExpChangedEvent
    {
        public readonly float CurrentExp;
        public readonly float ExpToNextLevel;
        public readonly int CurrentLevel;

        public ExpChangedEvent(float currentExp, float expToNextLevel, int currentLevel)
        {
            CurrentExp = currentExp;
            ExpToNextLevel = expToNextLevel;
            CurrentLevel = currentLevel;
        }

        
    }
}