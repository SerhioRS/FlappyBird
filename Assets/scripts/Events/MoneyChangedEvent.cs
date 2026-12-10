namespace Game.Events
{
    public readonly struct MoneyChangedEvent
    {
        public readonly int Current;
        public readonly int Delta;

        public MoneyChangedEvent(int current, int delta)
        {
            Current = current;
            Delta = delta;
        }
    }
}