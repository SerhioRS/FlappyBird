using System;
using Game.Core.Events;
using Game.Events;
using UnityEngine;

namespace Game.Expiriance
{
    /// <summary>
    /// Распределяет опыт между уровнями с геометрически растущими порогами. Публикует каждое повышение
    /// отдельно, а итоговое состояние шкалы — один раз за начисление.
    /// </summary>
    public sealed class ExpirianceService: IExpiriance, IDisposable
    {
        /// <summary>Шина для уведомлений об изменении прогресса; собственных подписок у сервиса нет.</summary>
        private readonly IEventBus _events;

        /// <summary>Порог перехода с первого уровня на второй в очках опыта.</summary>
        private readonly float _baseExpRequired = 100f;
        /// <summary>Во сколько раз каждый следующий порог больше предыдущего.</summary>
        private readonly float _expMultiplier = 1.7f;

        /// <summary>Достигнутый уровень. Во время объявления повышения уже содержит новый номер.</summary>
        public int Currentlevel {get; private set;} = 1;

        /// <summary>Прогресс внутри текущего уровня после вычитания предыдущих порогов.</summary>
        public float CurrentExp {get; private set;} = 0f;

        /// <summary>
        /// Полная стоимость текущего уровня: <c>100 × 1,7^(уровень − 1)</c>. Для остатка до перехода нужно
        /// вычесть <see cref="CurrentExp"/>.
        /// </summary>
        public float ExpToNextLevl => _baseExpRequired * Mathf.Pow(_expMultiplier, Currentlevel -1);

       /// <summary>
       /// Принимает стартовое состояние как есть. Конструктор не вызывает повышение и не рассылает начальный
       /// прогресс.
       /// </summary>
       /// <param name="events">Шина подписчиков на уровень и опыт.</param>
       /// <param name="startLevel">Начальный уровень, обычно значение из <c>SaveService</c>.</param>
       /// <param name="startExp">Остаток внутри начального уровня.</param>
       public ExpirianceService(IEventBus events, int startLevel = 1, float startExp = 0f)
        {
            _events = events;
            Currentlevel = startLevel;
            CurrentExp = startExp;
        }

        /// <summary>
        /// Отправляет снимок без изменения счётчиков и без <c>LevelUpEvent</c>. Вызывается после подключения
        /// шкалы опыта к шине.
        /// </summary>
        public void PublishCurrentState()
        {
            _events.Publish(new ExpChangedEvent(CurrentExp, ExpToNextLevl, Currentlevel));
        }

        /// <summary>Зачисляет награду и переносит остаток через любое число достигнутых порогов.</summary>
        /// <param name="amount">
        /// Положительное количество очков. Для нуля или отрицательной величины сообщений нет.
        /// </param>
        public void AddExp(float amount)
        {
            if (amount <= 0) return;
            CurrentExp += amount;

            // Это цикл, а не одиночная проверка: например, 300 очков с нуля покрывают пороги 100 и 170 и
            // оставляют 30 на третьем уровне.
            while (CurrentExp >= ExpToNextLevl)
            {
                // Вычитаем порог до увеличения номера уровня. Свойство ExpToNextLevl пересчитывается при
                // каждом чтении, и после инкремента оно вернёт уже другую стоимость.
                CurrentExp -= ExpToNextLevl;
                Currentlevel++;

                // Промежуточные уровни важны для отряда, сложности и анимации. Их получатели отработают
                // синхронно до следующей проверки условия цикла.
                _events.Publish(new LevelUpEvent(Currentlevel));
            }
            // Одна публикация обновляет UI сразу конечными значениями, даже если за одну награду сменилось
            // несколько уровней.
            _events.Publish(new ExpChangedEvent(CurrentExp, ExpToNextLevl, Currentlevel));
        }

        /// <summary>
        /// Завершает работу по контракту <c>IDisposable</c>. Собственных ресурсов и подписок нет: получение
        /// наград подключает и отключает <c>GameBootstrap</c>.
        /// </summary>
        public void Dispose()
        {
            
        }
    }
}