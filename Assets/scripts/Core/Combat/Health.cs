using System;
using UnityEngine;

namespace Game.Core.Combat
{
    /// <summary>
    /// Хранит здоровье одной сущности и синхронно сообщает о его изменениях. Объект не управляет сценой:
    /// владелец связывает его с UI, переводит смерть в игровое событие и решает судьбу экземпляра.
    /// </summary>
    /// <remarks>
    /// Один экземпляр может пережить несколько выдач из пула. Новая жизнь начинается с <see cref="ResetTo"/>,
    /// а не с создания компонента или повторного подключения обработчиков.
    /// </remarks>
    public sealed class Health : IDamageable
    {
        /// <summary>
        /// Нижняя граница максимума HP. После инициализации знаменатель доли здоровья не равен нулю.
        /// </summary>
        private const float MinMaxValue = 0.0001f;

        /// <summary>Верхняя граница при восстановлении и знаменатель доли здоровья.</summary>
        private float _max;
        /// <summary>Оставшиеся очки в абсолютных единицах; дробная часть урона сохраняется.</summary>
        private float _current;
        /// <summary>Отличает ещё не настроенную модель от сущности, уже потерявшей всё здоровье.</summary>
        private bool _initialized;

        /// <summary>Передаёт саму модель после установки, изменения максимума, урона или лечения.</summary>
        public event Action<Health> Changed;

        /// <summary>Вызывается после уведомлений о последней потере HP, если здоровья не осталось.</summary>
        public event Action<Health> Died;

        /// <summary>Передаёт модель и фактически потерянные HP, а не весь запрошенный урон.</summary>
        public event Action<Health, float> Damaged;

        /// <summary>Настроенный максимум в очках здоровья; до первого <see cref="ResetTo"/> равен нулю.</summary>
        public float Max => _max;

        /// <summary>Текущее здоровье, которое уже видят получатели <see cref="Changed"/>.</summary>
        public float Current => _current;

        /// <summary>
        /// Признак инициализированной модели с положительным остатком HP. Активность объекта сцены не
        /// проверяется.
        /// </summary>
        public bool IsAlive => _initialized && _current > 0f;

        /// <summary>
        /// Отношение текущего здоровья к максимуму или 0 до инициализации.
        /// </summary>
        /// <remarks>
        /// После уменьшения максимума доля может превысить 1. Ширину заполнения ограничивает уже само
        /// представление.
        /// </remarks>
        public float Normalized => _initialized && _max > 0f ? _current / _max : 0f;

        /// <summary>
        /// Начинает новую жизнь с полным запасом здоровья и один раз вызывает <see cref="Changed"/>.
        /// </summary>
        /// <param name="max">Запрошенный максимум. Слишком малое значение заменяется положительным минимумом.</param>
        public void ResetTo(float max)
        {
            // Сначала устанавливаем все три поля: подписчик Changed может сразу прочитать IsAlive и
            // Normalized.
            _max = max > MinMaxValue ? max : MinMaxValue;
            _current = _max;
            _initialized = true;
            Changed?.Invoke(this);
        }

        /// <summary>
        /// Списывает очки до нижней границы 0. Сначала оповещает наблюдателей состояния, затем получателей
        /// урона и только после этого — обработчиков смерти.
        /// </summary>
        /// <param name="amount">
        /// Запрошенная потеря HP. Неположительные значения, урон до инициализации и повторный урон погибшему
        /// игнорируются.
        /// </param>
        public void TakeDamage(float amount)
        {
            if (!_initialized || amount <= 0f || !IsAlive) return;

            // Отнимаем не больше остатка. Например, при 3 HP и запросе на 8 событие Damaged получит 3:
            // именно столько здоровья потеряла сущность.
            float previous = _current;
            _current = _current - amount > 0f ? _current - amount : 0f;
            float actual = previous - _current;

            // Уведомления синхронные. Полоска получает уже изменённое значение, пока владелец ещё не успел
            // вернуть объект в пул по Died.
            Changed?.Invoke(this);

            if (actual > 0f)
            {
                Debug.Log($"[Health] Damaged: actual={actual}, hasSubscribers={Damaged != null}");
                Damaged?.Invoke(this, actual);
            }

            // Проверяем состояние после вызова слушателей, а не только величину входящего урона.
            if (!IsAlive) Died?.Invoke(this);
        }

        /// <summary>
        /// Меняет максимум без полного восстановления. Рост прибавляется к текущему здоровью, снижение не
        /// отнимает очки и не вызывает <see cref="Died"/>.
        /// </summary>
        /// <param name="newMax">Новый максимум в HP. До <see cref="ResetTo"/> вызов ничего не меняет.</param>
        public void SetMax(float newMax)
        {
            if (!_initialized) return;
            
            // Разница считается по прежнему пределу. При переходе с 20/30 на максимум 40 получится 30/40:
            // потерянные ранее 10 HP не возвращаются.
            float diff = newMax - _max;
            _max = newMax > MinMaxValue ? newMax : MinMaxValue;
            
            // Добавляем только положительную разницу. При уменьшении лимита здесь нет симметричного
            // ограничения текущего HP новым максимумом.
            if (diff > 0f)
            {
                _current += diff;
            }
            
            Changed?.Invoke(this);
        }

        /// <summary>
        /// Восстанавливает не больше недостающих HP живой сущности. Даже при полном запасе уведомляет
        /// наблюдателей об обработке запроса.
        /// </summary>
        /// <param name="amount">Количество восстанавливаемых HP; ноль и отрицательные значения игнорируются.</param>
        public void Heal(float amount)
        {
            if (!_initialized || amount <= 0f || !IsAlive) return;

            // Лечение не публикует Damaged и Died. Получателям Changed достаточно заново прочитать
            // отношение к максимуму.
            _current = _current + amount < _max ? _current + amount : _max;
            Changed?.Invoke(this);
        }
    }
}
