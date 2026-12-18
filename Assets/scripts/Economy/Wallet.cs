using Game.Core.Events;
using Game.Events;

namespace Game.Economy
{
    /// <summary>
    /// Единый баланс сессии. Изменяется только через начисление и проверенное списание. После успешной
    /// операции публикует итог и знаковую разницу, но не пишет в <c>PlayerPrefs</c>.
    /// </summary>
    public sealed class Wallet
    {
        /// <summary>Канал, по которому UI получает результат уже совершённой операции.</summary>
        private readonly IEventBus _events;

        /// <summary>Сумма доступных монет. Внешние потребители могут читать её, но не менять напрямую.</summary>
        public int Money {get; private set;}

        /// <summary>
        /// Устанавливает исходный баланс без рассылки события: при сборке UI читает свойство
        /// <see cref="Money"/>.
        /// </summary>
        /// <param name="events">Шина уведомлений о последующих изменениях.</param>
        /// <param name="initial">Стартовая или восстановленная сумма, переданная без дополнительной проверки.</param>
        public Wallet(IEventBus events, int initial = 0)
        {
            _events = events;
            // Отрицательный баланс недопустим даже при повреждённом сохранении: счётчик и покупки
            // стартуют с нуля, а не наследуют ошибку прошлой сессии.
            Money = initial < 0 ? 0 : initial;
        }

        /// <summary>Начисляет положительное число монет и публикует приход.</summary>
        /// <param name="amount">
        /// Сумма дохода. При нуле или отрицательном значении баланс и подписчики не затрагиваются.
        /// </param>
        public void Add(int amount)
        {
            if(amount <= 0 ) return;
            
            // Сначала изменяем источник данных, затем оповещаем UI. Внутри обработчика значение Money
            // совпадает с Current из сообщения. Сложение через long не даёт переполнению int превратить
            // баланс в отрицательный; упор в int.MaxValue сохраняет знак и конечность суммы.
            long sum = (long)Money + amount;
            int updated = sum > int.MaxValue ? int.MaxValue : (int)sum;
            int delta = updated - Money;
            if (delta <= 0) return;

            Money = updated;
            _events.Publish(new MoneyChangedEvent(Money, delta));
        }

        /// <summary>
        /// Проверяет стоимость и наличие средств до изменения баланса. Отказ не публикует сообщение.
        /// </summary>
        /// <param name="amount">Положительная цена в монетах; передаётся без знака минус.</param>
        /// <returns>
        /// <c>true</c>, если сумма списана. При недостатке средств или некорректной цене — <c>false</c>.
        /// </returns>
        public bool TrySpend(int amount)
        {
            // Проверка до вычитания гарантирует неотрицательный остаток: списание возможно только из
            // имеющейся суммы и ровно до нуля включительно.
            if(amount <= 0) return false;
            if(Money < amount) return false;

            // Отрицательным становится только Delta в событии. Баланс можно потратить до нуля, а слушателям
            // не нужно угадывать направление операции по предыдущему значению.
            Money -= amount;
            _events.Publish(new MoneyChangedEvent(Money, -amount));
            
            return true;
        }
    }
}