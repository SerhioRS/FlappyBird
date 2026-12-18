using Game.Configs;
using UnityEngine;

namespace Game.Upgrades
{
    /// <summary>
    /// Общая для отряда модель улучшений. Хранит покупные и уровневые слагаемые отдельно, чтобы перерасчёт
    /// уровня не стирал покупки и не прибавлял уровневый бонус повторно.
    /// </summary>
    /// <remarks>
    /// Урон и скорострельность читаются из модели во время игры. Скорость ведомого и максимум HP копируются в
    /// бойца при выдаче и обновлении характеристик.
    /// </remarks>
    public sealed class PlayerUpgrades
    {
        /// <summary>Сумма покупок урона в долях от базы, без начальной единицы.</summary>
        private float _shopDamageBonus = 0;
        /// <summary>Приобретённая часть коэффициента, который вычитается из задержки между выстрелами.</summary>
        private float _shopFireRateBonus = 0;

        /// <summary>Добавка к множителю урона, зависящая только от достигнутого уровня.</summary>
        private float _levelDamageBonus = 0f;
        /// <summary>Уровневая часть коэффициента скорострельности без базовой единицы.</summary>
        private float _levelFireRateBonus = 0f;
        /// <summary>Резервный бонус здоровья. Текущий <see cref="ApplyLevel"/> его не изменяет.</summary>
        private float _levelHealthBonus = 0f;
        /// <summary>Прибавка к базовой скорости ведомых; движение лидера читает другой конфиг.</summary>
        private float _levelMoveSpeedBonus = 0f;
        /// <summary>Надбавка к монетам за противника, не затрагивающая опыт.</summary>
        private float _levelMoneyBonus = 0f;

        /// <summary>Базовая вероятность с учётом роста по уровню, но без покупок.</summary>
        private float _baseCritChance = 0.05f;
        /// <summary>Критический множитель с учётом уровня, до прибавки магазина.</summary>
        private float _baseCritMultiplier = 1.5f;
        
        /// <summary>Прибавка к вероятности, накопленная без ограничения сверху.</summary>
        private float _shopCritChanceBonus = 0f;
        /// <summary>Добавка магазина к множителю критического попадания.</summary>
        private float _shopCritDamageBonus = 0f;

        /// <summary>
        /// Коэффициент обычного урона. Бонусы складываются: +0,1 за уровень и +0,1 за покупку дают 1,2.
        /// </summary>
        public float DamageMultiplier => 1f + _shopDamageBonus + _levelDamageBonus;

        /// <summary>
        /// Сумма единицы и надбавок. <c>UnitWeapon</c> вычитает это число из интервала, а не делит на него.
        /// </summary>
        public float FireRateMultiplier => 1f + _shopFireRateBonus + _levelFireRateBonus;

        /// <summary>
        /// Коэффициент скорости возвращения ведомых в строй. Не применяется в <c>PlayerMovement</c>.
        /// </summary>
        public float MoveSpeedMultiplier => 1f + _levelMoveSpeedBonus;

        /// <summary>Множитель монет, применяемый после расчёта награды по уровню противника.</summary>
        public float MoneyMultiplier => 1f + _levelMoneyBonus;

        /// <summary>
        /// Коэффициент максимума HP. Сейчас равен 1, поскольку уровневый бонус здоровья не заполняется.
        /// </summary>
        public float HealthMultiplier => 1f + _levelHealthBonus;

        /// <summary>Суммарная вероятность крита после ограничения диапазоном от 0 до 1.</summary>
        public float CritChance => Mathf.Clamp01(_baseCritChance + _shopCritChanceBonus);

        /// <summary>Во сколько раз увеличивается уже усиленный обычный урон при успешной проверке крита.</summary>
        public float CritMultiplier => _baseCritMultiplier + _shopCritDamageBonus;

        /// <summary>Только приобретённая часть бонуса урона для сохранения без повторного учёта уровня.</summary>
        public float ShopDamageBonus => _shopDamageBonus;

        /// <summary>Только приобретённая часть скорострельности, которую записывает экран перезапуска.</summary>
        public float ShopFireRateBonus => _shopFireRateBonus;

        /// <summary>Только приобретённая часть шанса крита для сохранения без повторного учёта базы.</summary>
        public float ShopCritChanceBonus => _shopCritChanceBonus;

        /// <summary>Только приобретённая часть критического множителя для сохранения без учёта базы.</summary>
        public float ShopCritDamageBonus => _shopCritDamageBonus;


        /// <summary>Читает исходные параметры критов до применения уровня и загрузки покупок.</summary>
        /// <param name="config">Конфиг отряда. При <c>null</c> уже имеющиеся значения остаются без изменений.</param>
        public void Init(UnitUpgradeConfig config)
        {
            if (config == null) return;
            _baseCritChance = config.BaseCritChance;
            _baseCritMultiplier = config.BaseCritMultiplier;
        }

        /// <summary>Увеличивает накопленную прибавку к базовому урону для всего отряда.</summary>
        /// <param name="amount">Доля базы: 0,1 добавляет 10% базового урона, а не 10% текущего результата.</param>
        public void AddDamage(float amount) => _shopDamageBonus += amount;

        /// <summary>Прибавляет один шаг магазина к коэффициенту скорострельности.</summary>
        /// <param name="amount">
        /// Абсолютная прибавка к <see cref="FireRateMultiplier"/>, без преобразования из процентов.
        /// </param>
        public void AddFireRate(float amount) => _shopFireRateBonus += amount;

        /// <summary>Увеличивает слагаемое вероятности, не ограничивая само накопленное число.</summary>
        /// <param name="amount">
        /// Доля единицы: 0,05 прибавляет пять процентных пунктов до ограничения <see cref="CritChance"/>.
        /// </param>
        public void AddCritChance(float amount) => _shopCritChanceBonus += amount;

        /// <summary>Увеличивает множитель критического урона на постоянную величину.</summary>
        /// <param name="amount">Например, 0,25 переводит 1,5 в 1,75, а не умножает его на 1,25.</param>
        public void AddCritDamage(float amount) => _shopCritDamageBonus += amount;

        /// <summary>Множитель урона для личного уровня бойца: покупки плюс шаг из конфига.</summary>
        /// <param name="level">Личный уровень атакующего бойца.</param>
        /// <param name="config">Конфиг роста; при <c>null</c> учитываются только покупки.</param>
        public float GetDamageMultiplier(int level, UnitUpgradeConfig config)
        {
            float levelBonus = config != null ? config.GetDamageMultiplier(level) - 1f : 0f;
            return 1f + _shopDamageBonus + levelBonus;
        }

        /// <summary>Коэффициент скорострельности для личного уровня бойца без общего уровня игрока.</summary>
        public float GetFireRateMultiplier(int level, UnitUpgradeConfig config)
        {
            float levelBonus = config != null ? config.GetFireRateMultiplier(level) - 1f : 0f;
            return 1f + _shopFireRateBonus + levelBonus;
        }

        /// <summary>Множитель скорости ведомого для его личного уровня.</summary>
        public float GetMoveSpeedMultiplier(int level, UnitUpgradeConfig config)
        {
            return config != null ? config.GetMoveSpeedMultiplier(level) : 1f;
        }

        /// <summary>Шанс крита бойца с учётом его личного уровня, базы конфига и покупок.</summary>
        public float GetCritChance(int level, UnitUpgradeConfig config)
        {
            float chance = config != null
                ? config.GetCritChance(level, config.BaseCritChance)
                : _baseCritChance;
            return Mathf.Clamp01(chance + _shopCritChanceBonus);
        }

        /// <summary>Критический множитель бойца с учётом его личного уровня и покупок.</summary>
        public float GetCritMultiplier(int level, UnitUpgradeConfig config)
        {
            float multiplier = config != null
                ? config.GetCritMultiplier(level, config.BaseCritMultiplier)
                : _baseCritMultiplier;
            return multiplier + _shopCritDamageBonus;
        }

        /// <summary>
        /// Заменяет уровневые слагаемые расчётом для конкретного уровня. Повторный вызов с теми же данными не
        /// накапливает надбавки.
        /// </summary>
        /// <param name="level">Абсолютный уровень, а не число переходов после последнего вызова.</param>
        /// <param name="config">
        /// Источник баз и шагов. Без конфига метод оставляет текущие коэффициенты без изменений.
        /// </param>
        public void ApplyLevel(int level, UnitUpgradeConfig config)
        {
            if (config == null) return;

            // Конфиг возвращает полный коэффициент, например 1,2. Поля хранят только превышение над базой
            // (0,2), потому что публичные свойства уже прибавляют единицу.
            _levelDamageBonus = config.GetDamageMultiplier(level) - 1f;
            _levelFireRateBonus = config.GetFireRateMultiplier(level) - 1f;
            _levelMoveSpeedBonus = config.GetMoveSpeedMultiplier(level) - 1f;
            _levelMoneyBonus = config.GetMoneyMultiplier(level) - 1f;
            
            // У критов своя база, она не обязана быть равна 1. Берём исходные значения конфига, а не
            // прошлый результат, и учитываем магазин только в свойствах.
            _baseCritChance = config.GetCritChance(level, config.BaseCritChance);
            _baseCritMultiplier = config.GetCritMultiplier(level, config.BaseCritMultiplier);
        }

        /// <summary>
        /// Заменяет покупные слагаемые значениями из сохранения, не вызывая повторную оплату или повышение
        /// цен.
        /// </summary>
        /// <param name="dmg">Сохранённая надбавка к урону.</param>
        /// <param name="fireRate">Сохранённая прибавка к скорострельности.</param>
        /// <param name="savedCritChance">Число, которое будет прибавлено к базовому шансу.</param>
        /// <param name="savedCritDamage">Число, которое будет прибавлено к базовому критическому множителю.</param>
        public void LoadBonuses(float dmg, float fireRate, float savedCritChance, float savedCritDamage)
        {
            // Присваиваем, а не суммируем: повторная загрузка одного снимка в этот объект не должна удвоить
            // сохранённые значения.
            _shopDamageBonus = dmg;
            _shopFireRateBonus = fireRate;
            
            // Здесь ожидаются именно добавки. При перезапуске GameOverUIController сохраняет итоговые
            // криты, поэтому при следующем чтении свойств база будет учтена ещё раз.
            _shopCritChanceBonus = savedCritChance;
            _shopCritDamageBonus = savedCritDamage;
        }
    }
}