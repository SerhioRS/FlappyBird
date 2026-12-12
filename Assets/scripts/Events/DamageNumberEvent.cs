using UnityEngine;

namespace Game.Events
{
    /// <summary>
    /// Запрос на одно всплывающее число, а не команда на изменение HP. Для врага отправляется рассчитанный
    /// урон перед списанием, для бойца — фактическая потеря здоровья.
    /// </summary>
    public readonly struct DamageNumberEvent
    {
        /// <summary>Мировая точка вывода с уже учтённым вертикальным смещением.</summary>
        public readonly Vector3 Position;
        /// <summary>Величина до округления для надписи; UI не меняет это значение в модели здоровья.</summary>
        public readonly float Amount;
        /// <summary>
        /// Признак выделения числа. Для бойца это порог крупной потери HP, для врага — результат проверки
        /// крита.
        /// </summary>
        public readonly bool IsCritical;

        /// <summary>Сохраняет данные, достаточные для вывода числа без ссылки на пострадавший объект.</summary>
        /// <param name="position">Точка проекции в координатах мира.</param>
        /// <param name="amount">Отображаемое количество очков здоровья.</param>
        /// <param name="isCritical">
        /// Нужно ли применить выделенный стиль, увеличить начальный масштаб и добавить восклицательный знак.
        /// </param>
        public DamageNumberEvent(Vector3 position, float amount, bool isCritical = false){
            Position = position;
            Amount = amount;
            IsCritical = isCritical;
        }

    }
}