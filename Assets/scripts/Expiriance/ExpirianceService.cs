using System;
using Game.Core.Events;
using Game.Events;
using UnityEngine;

namespace Game.Expiriance
{
    public sealed class ExpirianceService: IExpiriance, IDisposable
    {
        private readonly IEventBus _events;

        private readonly float _baseExpRequired = 100f;
        private readonly float _expMultiplier = 1.7f;

        public int Currentlevel {get; private set;} = 1;
        public float CurrentExp {get; private set;} = 0f;

        public float ExpToNextLevl => _baseExpRequired * Mathf.Pow(_expMultiplier, Currentlevel -1);

       public ExpirianceService(IEventBus events, int startLevel = 1, float startExp = 0f)
        {
            _events = events;
            Currentlevel = startLevel;
            CurrentExp = startExp;
        }

        public void PublishCurrentState()
        {
            _events.Publish(new ExpChangedEvent(CurrentExp, ExpToNextLevl, Currentlevel));
        }

        public void AddExp(float amount)
        {
            if (amount <= 0) return;
            CurrentExp += amount;

            while (CurrentExp >= ExpToNextLevl)
            {
                CurrentExp -= ExpToNextLevl;
                Currentlevel++;

                _events.Publish(new LevelUpEvent(Currentlevel));
            }
            _events.Publish(new ExpChangedEvent(CurrentExp, ExpToNextLevl, Currentlevel));
        }

        public void Dispose()
        {
            
        }
    }
}