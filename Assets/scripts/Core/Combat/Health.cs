using System;
using UnityEngine;

namespace Game.Core.Combat
{
    /// <summary>
    /// Здоровье сущности. Чистая логика без Unity-жизненного цикла:
    /// хранит текущее/максимальное значение и сообщает об изменениях и смерти.
    /// Не знает ни о пулах, ни о UI, ни о конфигах.
    /// </summary>
    public sealed class Health : IDamageable
    {
        private const float MinMaxValue = 0.0001f;

        private float _max;
        private float _current;
        private bool _initialized;

        public event Action<Health> Changed;
        public event Action<Health> Died;
        public event Action<Health, float> Damaged;

        public float Max => _max;
        public float Current => _current;
        public bool IsAlive => _initialized && _current > 0f;

        public float Normalized => _initialized && _max > 0f ? _current / _max : 0f;

        /// <summary>
        /// Задаёт максимум и восстанавливает здоровье (вызывается при выдаче из пула).
        /// </summary>
        public void ResetTo(float max)
        {
            _max = max > MinMaxValue ? max : MinMaxValue;
            _current = _max;
            _initialized = true;
            Changed?.Invoke(this);
        }

        public void TakeDamage(float amount)
        {
            if (!_initialized || amount <= 0f || !IsAlive) return;

            float previous = _current;
            _current = _current - amount > 0f ? _current - amount : 0f;
            float actual = previous - _current;

            Changed?.Invoke(this);

            if (actual > 0f)
            {
                Debug.Log($"[Health] Damaged: actual={actual}, hasSubscribers={Damaged != null}");
                Damaged?.Invoke(this, actual);
            }

            if (!IsAlive) Died?.Invoke(this);
        }

        public void SetMax(float newMax)
        {
            if (!_initialized) return;
            
            float diff = newMax - _max;
            _max = newMax > MinMaxValue ? newMax : MinMaxValue;
            
            if (diff > 0f)
            {
                _current += diff;
            }
            
            Changed?.Invoke(this);
        }

        public void Heal(float amount)
        {
            if (!_initialized || amount <= 0f || !IsAlive) return;

            _current = _current + amount < _max ? _current + amount : _max;
            Changed?.Invoke(this);
        }
    }
}
