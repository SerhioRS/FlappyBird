using UnityEngine;

namespace Game.Save
{
    /// <summary>
    /// Читает и записывает локальные значения <c>PlayerPrefs</c>. Снимок игрока и цены позиций сохраняются в
    /// разные моменты; наличие ключа баланса определяет старт новой игры.
    /// </summary>
    /// <remarks>
    /// Состав отряда, позиции, таймеры, текущие противники и здоровье в этот набор не входят. Методы чтения
    /// не создают отсутствующие ключи.
    /// </remarks>
    public static class SaveService
    {
        /// <summary>Целочисленный номер достигнутого уровня.</summary>
        private const string KEY_LEVEL = "Save_Level";
        /// <summary>Остаток опыта внутри сохранённого уровня.</summary>
        private const string KEY_EXP = "Save_Exp";
        /// <summary>Баланс и одновременно признак существования сохранённой суммы для <c>GameBootstrap</c>.</summary>
        private const string KEY_MONEY = "Save_Money";
        /// <summary>Накопленный бонус магазина к множителю урона без единицы и уровня.</summary>
        private const string KEY_DMG = "Save_DmgBonus";
        /// <summary>Накопленная прибавка магазина к коэффициенту скорострельности.</summary>
        private const string KEY_FIRERATE = "Save_FireRateBonus";
        
        /// <summary>Значение шанса, которое загрузка интерпретирует как добавку к базовой вероятности.</summary>
        private const string KEY_CRIT_CHANCE = "Save_CritChanceBonus";
        /// <summary>Значение критического множителя, которое загрузка интерпретирует как добавку к базе.</summary>
        private const string KEY_CRIT_DAMAGE = "Save_CritDamageBonus";

        /// <summary>
        /// Записывает семь показателей одной сессии и сохраняет изменения на устройстве. Отдельные цены
        /// товаров этим вызовом не пересчитываются.
        /// </summary>
        /// <param name="level">Текущий уровень игрока.</param>
        /// <param name="exp">Оставшийся на этом уровне опыт.</param>
        /// <param name="money">Сумма монет к началу следующей сессии.</param>
        /// <param name="dmgBonus">Только приобретённая прибавка к урону.</param>
        /// <param name="fireRateBonus">Только приобретённая прибавка к коэффициенту скорострельности.</param>
        /// <param name="critChanceBonus">
        /// Значение для ключа шанса крита. Экран перезапуска передаёт итоговый шанс.
        /// </param>
        /// <param name="critDamageBonus">
        /// Значение для ключа критического множителя. Экран перезапуска передаёт итоговый множитель.
        /// </param>
        public static void Save(int level, float exp, int money, float dmgBonus, float fireRateBonus, float critChanceBonus, float critDamageBonus)
        {
            // Сохраняем уровень и остаток раздельно, поэтому на следующем запуске не требуется повторно
            // проигрывать цепочку повышений.
            PlayerPrefs.SetInt(KEY_LEVEL, level);
            PlayerPrefs.SetFloat(KEY_EXP, exp);
            // В сохранение не попадает отрицательный остаток даже при вызове из внешнего кода.
            PlayerPrefs.SetInt(KEY_MONEY, Mathf.Max(0, money));
            PlayerPrefs.SetFloat(KEY_DMG, dmgBonus);
            PlayerPrefs.SetFloat(KEY_FIRERATE, fireRateBonus);
            
            // Записываем аргументы без вычитания базы. LoadBonuses позднее трактует их как прибавки, хотя
            // экран поражения передаёт суммарные значения критов.
            PlayerPrefs.SetFloat(KEY_CRIT_CHANCE, critChanceBonus);
            PlayerPrefs.SetFloat(KEY_CRIT_DAMAGE, critDamageBonus);
            
            // Одна запись на диск завершает обновление всего набора. Смена сцены на экране поражения
            // запрашивается после возврата из Save.
            PlayerPrefs.Save();
        }

        /// <summary>Читает достигнутый уровень без публикации событий.</summary>
        /// <returns>Сохранённый номер или 1 для нового игрока.</returns>
        public static int GetLevel() => PlayerPrefs.GetInt(KEY_LEVEL, 1);

        /// <summary>Загружает прогресс внутри уровня.</summary>
        /// <returns>Сохранённое количество очков либо 0.</returns>
        public static float GetExp() => PlayerPrefs.GetFloat(KEY_EXP, 0f);

        /// <summary>
        /// Читает остаток монет. Выбор стартового капитала при отсутствии ключа выполняется в
        /// <c>GameBootstrap</c>.
        /// </summary>
        /// <returns>Сохранённая сумма либо 0, что само по себе не отличает пустой кошелёк от новой игры.</returns>
        public static int GetMoney() => Mathf.Max(0, PlayerPrefs.GetInt(KEY_MONEY, 0));

        /// <summary>Читает накопленную прибавку к урону из магазина.</summary>
        /// <returns>Доля базового урона сверх уровня, по умолчанию 0.</returns>
        public static float GetDmgBonus() => PlayerPrefs.GetFloat(KEY_DMG, 0f);

        /// <summary>Читает приобретённую добавку к коэффициенту скорострельности.</summary>
        /// <returns>Сохранённая сумма шагов покупки или 0.</returns>
        public static float GetFireRateBonus() => PlayerPrefs.GetFloat(KEY_FIRERATE, 0f);
        
        /// <summary>
        /// Читает значение шанса для передачи в <c>PlayerUpgrades.LoadBonuses</c> без нормализации.
        /// </summary>
        /// <returns>Значение из ключа критического шанса или 0.</returns>
        public static float GetCritChanceBonus() => PlayerPrefs.GetFloat(KEY_CRIT_CHANCE, 0f);

        /// <summary>Читает сохранённую величину критического множителя без поправки на его базу.</summary>
        /// <returns>Значение из ключа критического урона или 0.</returns>
        public static float GetCritDamageBonus() => PlayerPrefs.GetFloat(KEY_CRIT_DAMAGE, 0f);

        /// <summary>
        /// Удаляет ключи прогресса и цен с идентификаторами от 1 до 20, не стирая чужие настройки. Не
        /// изменяет уже созданные объекты в памяти.
        /// </summary>
        public static void Clear()
        {
            // После удаления ключа денег при следующей сборке будет выбран стартовый баланс. Сам текущий
            // Wallet здесь не изменяется.
            PlayerPrefs.DeleteKey(KEY_LEVEL);
            PlayerPrefs.DeleteKey(KEY_EXP);
            PlayerPrefs.DeleteKey(KEY_MONEY);
            PlayerPrefs.DeleteKey(KEY_DMG);
            PlayerPrefs.DeleteKey(KEY_FIRERATE);
            PlayerPrefs.DeleteKey(KEY_CRIT_CHANCE);
            PlayerPrefs.DeleteKey(KEY_CRIT_DAMAGE);

            // У магазина по отдельному ключу на позицию. Диапазон фиксирован: сохранённая цена товара с
            // идентификатором вне 1–20 останется на устройстве.
            for (int i = 1; i <= 20; i++)
            {
                PlayerPrefs.DeleteKey($"Save_ShopPrice_{i}");
            }

            PlayerPrefs.Save();
        }

        /// <summary>Загружает стоимость ближайшей покупки по идентификатору товара.</summary>
        /// <param name="itemId">Постоянный номер позиции каталога.</param>
        /// <param name="defaultPrice">Стартовая стоимость для ещё не купленного товара.</param>
        /// <returns>Цена из <c>PlayerPrefs</c> или переданная стартовая цена, если ключа нет.</returns>
        public static int GetShopPrice(int itemId, int defaultPrice)
        {
            // Некорректная отрицательная цена из старого сохранения заменяется положительной стартовой.
            return Mathf.Max(1, PlayerPrefs.GetInt($"Save_ShopPrice_{itemId}", Mathf.Max(1, defaultPrice)));
        }

        /// <summary>
        /// Сохраняет стоимость следующей покупки немедленно, независимо от перезапуска и общего снимка
        /// прогресса.
        /// </summary>
        /// <param name="itemId">Идентификатор, который использует и <see cref="GetShopPrice"/>.</param>
        /// <param name="price">Новая цена после умножения и округления.</param>
        public static void SaveShopPrice(int itemId, int price)
        {
            // Запись происходит после каждой покупки. Даже если выйти до нажатия кнопки перезапуска, эта
            // цена уже сохранена, в отличие от текущего баланса и улучшений.
            PlayerPrefs.SetInt($"Save_ShopPrice_{itemId}", Mathf.Max(1, price));
            PlayerPrefs.Save();
        }
    }
}