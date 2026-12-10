using UnityEngine;

namespace Game.Events
{
    /// <summary>
    /// Бонус подобран. Несёт только данные; кто и как применит эффект — решает сервис бонусов.
    /// </summary>
    public readonly struct BuffCollectedEvent
    {
        public readonly int Score;
        public readonly Vector3 Position;

        public BuffCollectedEvent(int score, Vector3 position)
        {
            Score = score;
            Position = position;
        }
    }
}
