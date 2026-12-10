using UnityEngine;

namespace Game.Stats
{
    public sealed class Coin : MonoBehaviour
    {
        private  decimal _coins = 100;
        
        public decimal Coins => _coins;

        public void Increment(decimal amount)
        {
            if(amount < 0)
            {
                Debug.LogError("error increment: amount < 0");
                return;
            }
            _coins += amount;
        }

        public void Decrement(decimal amount)
        {
            if (amount > _coins)
            {
                Debug.LogError("error decrement: amount > coins");
                return;
            }
            _coins -= amount;
        }

        
    }
}

