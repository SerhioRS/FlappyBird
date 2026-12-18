using System.Collections.Generic;
using System.Collections;
using Game.Core.Events;
using Game.Economy;
using Game.Events;
using Game.Shop;
using UnityEngine;
using UnityEngine.UIElements;
using Game.Upgrades;
using Game.Units;

namespace Game.UI.ShopUIController
{
    /// <summary>
    /// Связывает каталог магазина и кошелёк с документом UI Toolkit. Статическая разметка задаёт панели и
    /// счётчики, а карточки создаются из зарегистрированных товаров. Проверка и выполнение покупки остаются в
    /// <c>ShopService</c>.
    /// </summary>
    /// <remarks>
    /// Уведомления о деньгах и о завершённой покупке приходят в разные моменты. Первый обработчик видит новый
    /// баланс, второй — применённый эффект и следующую цену.
    /// </remarks>
    [RequireComponent(typeof(UIDocument))]
    public sealed class ShopUIController : MonoBehaviour
    {
        /// <summary>Шина изменений баланса, подтверждений покупки и завершения игры.</summary>
        private IEventBus _events;
        /// <summary>Каталог и единственная точка проведения покупки по идентификатору товара.</summary>
        private ShopService _shop;
        /// <summary>Источник начального баланса и проверки доступности товара для отображения.</summary>
        private Wallet _wallet;
        /// <summary>Общие характеристики отряда для статистики над карточками.</summary>
        private PlayerUpgrades _upgrades;
        /// <summary>Источник текущего количества бойцов и максимума отряда.</summary>
        private UnitService _unitService;

        /// <summary>Корень документа, на который временно добавляются анимированные изменения баланса.</summary>
        private VisualElement _rootContainer;
        /// <summary>Постоянная метка итоговой суммы и точка отсчёта для всплывающих значений.</summary>
        private Label _moneyLabel;
        /// <summary>Блок со статистикой и карточками. Скрывается отдельно от счётчика монет.</summary>
        private VisualElement _shopPanel;
        /// <summary>Контейнер внутри прокручиваемого списка, заполняемый при сборке.</summary>
        private VisualElement _itemsContainer;
        /// <summary>Кнопка открытия панели магазина, доступная до поражения.</summary>
        private Button _openBtn;
        /// <summary>Кнопка скрытия панели без отмены совершённых покупок.</summary>
        private Button _closeBtn;

        /// <summary>Подпись суммарной надбавки к обычному урону в процентах.</summary>
        private Label _statDamage;
        /// <summary>Подпись надбавки к коэффициенту, не измерение фактической частоты выстрелов.</summary>
        private Label _statFireRate;
        /// <summary>Снимок численности отряда и лимита при последнем обновлении статистики.</summary>
        private Label _statUnits;
        /// <summary>Отображение итоговой вероятности с одним знаком после запятой.</summary>
        private Label _statCritChance;
        /// <summary>Отображение итогового множителя критического попадания.</summary>
        private Label _statCritDamage;

        /// <summary>Связь идентификатора позиции с кнопкой, которую нужно включить или выключить.</summary>
        private readonly Dictionary<int, Button> _buyButtons = new();
        /// <summary>Метки по идентификатору товара для обновления одной цены без перестройки витрины.</summary>
        private readonly Dictionary<int, Label> _priceLabels = new();

        /// <summary>
        /// Фиксирует получение сигнала поражения. Повторный доступ ограничивается скрытием элементов и
        /// отписками.
        /// </summary>
        private bool _isGameOver = false;

        /// <summary>
        /// Получает ссылки на элементы по именам UXML, показывает начальный баланс, привязывает кнопки,
        /// строит каталог и подписывается на изменения.
        /// </summary>
        /// <param name="events">Шина, общая с магазином и кошельком.</param>
        /// <param name="shop">Уже заполненный каталог товаров.</param>
        /// <param name="wallet">Модель текущего баланса.</param>
        /// <param name="upgrades">Загруженные коэффициенты игрока.</param>
        /// <param name="unitService">Сервис отряда, предоставляющий численность и лимит.</param>
        public void Compose(IEventBus events, ShopService shop, Wallet wallet, PlayerUpgrades upgrades, UnitService unitService)
        {
            _events = events;
            _shop = shop;
            _wallet = wallet;
            _upgrades = upgrades;
            _unitService = unitService;

            var root = GetComponent<UIDocument>().rootVisualElement;

            // Сохраняем ссылки один раз. Имена элементов должны совпадать с ShopUI.uxml: панель, кнопки и
            // метка баланса далее используются напрямую.
            _rootContainer = root;
            _moneyLabel = root.Q<Label>("money-label");
            _shopPanel = root.Q<VisualElement>("shop-panel");
            _itemsContainer = root.Q<VisualElement>("shop-items-container");
            _openBtn = root.Q<Button>("open-shop-button");
            _closeBtn = root.Q<Button>("close-button");

            _statDamage = root.Q<Label>("stat-damage");
            _statFireRate = root.Q<Label>("stat-firerate");
            _statUnits = root.Q<Label>("stat-units");
            _statCritChance = root.Q<Label>("stat-crit-chance");
            _statCritDamage = root.Q<Label>("stat-crit-damage");

            // При создании кошелька MoneyChangedEvent не посылается. Начальное значение читаем
            // непосредственно из модели до подписки на последующие операции.
            _moneyLabel.text = Mathf.Max(0, _wallet.Money).ToString();

            // Открытие меняет только display: пауза и обновление статистики здесь не запрашиваются. Подпись
            // «(B)» в UXML не регистрирует клавиатурную команду.
            _openBtn.clicked += () => _shopPanel.style.display = DisplayStyle.Flex;
            _closeBtn.clicked += () => _shopPanel.style.display = DisplayStyle.None;

            // Создаём карточки из текущего каталога, а статистику читаем отдельным проходом. При обычной
            // сборке сцены это происходит ещё до Spawn первого бойца.
            BuildShopItems();
            UpdateStatsDisplay();

            // Подписки разделены: начисление за врага меняет только деньги и доступность кнопок, а покупка
            // дополнительно меняет цену и статистику.
            _events.Subscribe<MoneyChangedEvent>(OnMoneyChanged);
            _events.Subscribe<ShopItemPurchasedEvent>(OnItemPurchased);
            _events.Subscribe<GameOverEvent>(OnGameOver);
        }

        /// <summary>
        /// Удаляет подписки на события сессии, чтобы отключённый документ не обновлял метки и не запускал
        /// корутины.
        /// </summary>
        private void OnDisable()
        {
            _events?.Unsubscribe<MoneyChangedEvent>(OnMoneyChanged);
            _events?.Unsubscribe<ShopItemPurchasedEvent>(OnItemPurchased);
            _events?.Unsubscribe<GameOverEvent>(OnGameOver);
        }

        /// <summary>
        /// Закрывает витрину, скрывает вход в магазин и прекращает обработку экономических событий.
        /// </summary>
        /// <param name="e">Сигнал об опустевшем отряде.</param>
        private void OnGameOver(GameOverEvent e)
        {
            _isGameOver = true;
            if (_shopPanel != null) _shopPanel.style.display = DisplayStyle.None;
            if (_openBtn != null) _openBtn.style.display = DisplayStyle.None;

            // Панель остаётся объектом документа до отключения со стороны GameBootstrap. Ранние отписки
            // прекращают обновлять её уже во время показа экрана поражения.
            _events?.Unsubscribe<MoneyChangedEvent>(OnMoneyChanged);
            _events?.Unsubscribe<ShopItemPurchasedEvent>(OnItemPurchased);
        }

        /// <summary>
        /// Подставляет новый баланс, проверяет доступность всех кнопок и отдельно анимирует знаковую разницу.
        /// </summary>
        /// <param name="e">Итог кошелька после начисления или списания и изменение за эту операцию.</param>
        private void OnMoneyChanged(MoneyChangedEvent e)
        {
            // Метка никогда не показывает минус: модель уже гарантирует неотрицательный баланс, а кламп
            // защищает UI от устаревшего или некорректного снимка события.
            _moneyLabel.text = Mathf.Max(0, e.Current).ToString();
            UpdateButtonsState();

            // Временная надпись отражает только последнюю операцию и не меняет постоянную метку. Несколько
            // корутин могут идти параллельно.
            if (e.Delta != 0)
            {
                StartCoroutine(AnimateMoneyDelta(e.Delta));
            }
        }

        /// <summary>
        /// Показывает зелёный приход или красный расход рядом со счётчиком. За 0,8 игровой секунды надпись
        /// поднимается и исчезает.
        /// </summary>
        /// <param name="delta">
        /// Разница баланса: положительное значение выводится с плюсом, отрицательное уже содержит минус.
        /// </param>
        /// <returns>Корутина для покадрового изменения стилей и удаления временного элемента в конце.</returns>
        private IEnumerator AnimateMoneyDelta(int delta)
        {
            // Создаём отдельный Label на операцию. Абсолютное позиционирование исключает его из обычного
            // потока и не сдвигает соседние элементы магазина.
            var floatText = new Label(delta > 0 ? $"+{delta}" : delta.ToString());
            
            floatText.style.position = Position.Absolute;
            floatText.style.color = delta > 0 ? new StyleColor(new Color(0.2f, 1f, 0.2f)) : new StyleColor(new Color(1f, 0.2f, 0.2f));
            floatText.style.fontSize = 32;
            floatText.style.unityFontStyleAndWeight = FontStyle.Bold;
            floatText.style.textShadow = new StyleTextShadow(new TextShadow { offset = new Vector2(2, 2), color = Color.black });
            
            // Проходящий поверх кнопки текст не должен перехватывать указатель или мешать повторной
            // покупке.
            floatText.pickingMode = PickingMode.Ignore; 

            // worldBound уже выражен в координатах панели. Ставим начальную точку левее счётчика, добавляя
            // метку в корень, а не в скрываемый список товаров.
            Rect moneyPanelRect = _moneyLabel.worldBound;
            
            floatText.style.left = moneyPanelRect.x - 60; 
            floatText.style.top = moneyPanelRect.y;

            _rootContainer.Add(floatText);

            // Сохраняем исходную высоту отдельно. Тогда каждое положение можно вычислять от начала, а не
            // накапливать смещение и зависеть от количества кадров.
            float duration = 0.8f;
            float elapsed = 0f;
            float startY = floatText.style.top.value.value;

            // Прогресс — доля прошедшего времени. За весь проход координата Y уменьшается на 60 единиц
            // панели, а непрозрачность падает от 1 до 0.
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = elapsed / duration;

                floatText.style.top = startY - (progress * 60f);
                
                floatText.style.opacity = 1f - progress;

                yield return null;
            }

            // Пустая прозрачная метка оставалась бы в визуальном дереве, поэтому по завершении удаляем сам
            // элемент.
            floatText.RemoveFromHierarchy();
        }

        /// <summary>
        /// Перечитывает изменившуюся цену, обновляет характеристики и повторно оценивает доступность каждой
        /// позиции.
        /// </summary>
        /// <param name="e">Идентификатор уже оплаченного и применённого эффекта.</param>
        private void OnItemPurchased(ShopItemPurchasedEvent e)
        {
            ShopItem item = _shop.GetItem(e.ItemId);
            if (item == null) return;

            // Событие несёт только ключ. Стоимость читаем из товара после IncreasePrice, поэтому
            // отображается цена следующей покупки, не сумма последнего списания.
            if (_priceLabels.TryGetValue(e.ItemId, out Label priceLabel))
            {
                priceLabel.text = $"Цена: {item.CurrentPrice}";
            }

            // Повторная проверка нужна даже после MoneyChangedEvent: найм мог занять последнее место, а
            // товар мог стать дороже.
            UpdateStatsDisplay();
            UpdateButtonsState();
        }

        /// <summary>
        /// Форматирует текущее состояние модели и состава для существующих меток. Метод вызывается при сборке
        /// и подтверждении покупки, но не подписан на отдельные изменения уровня или состава.
        /// </summary>
        private void UpdateStatsDisplay()
        {
            if (_upgrades != null)
            {
                if (_statDamage != null)
                {
                    // Единица соответствует базовым 100%. Вычитаем её, чтобы показать только добавку от
                    // уровня и приобретений, а не полный множитель.
                    float dmgPercent = (_upgrades.DamageMultiplier - 1f) * 100f;
                    _statDamage.text = $"Урон: +{Mathf.RoundToInt(dmgPercent)}%";
                }

                if (_statFireRate != null)
                {
                    // Отображение округлено до целого процента. Небольшой шаг магазина может не изменить
                    // надпись, хотя таймер уже читает новое значение.
                    float fireRatePercent = (_upgrades.FireRateMultiplier - 1f) * 100f;
                    _statFireRate.text = $"Скорострельность: +{Mathf.RoundToInt(fireRatePercent)}%";
                }

                // Вероятность показываем как процент, а отношение критического урона к обычному — как
                // множитель. У них разный смысл и разные форматы.
                if (_statCritChance != null)
                {
                    _statCritChance.text = $"Шанс крита: {(_upgrades.CritChance * 100f):F1}%";
                }

                if (_statCritDamage != null)
                {
                    _statCritDamage.text = $"Крит. урон: x{_upgrades.CritMultiplier:F2}";
                }
            }

            // Используем реальный состав, а не число купленных бойцов: пополнение и потери могут
            // происходить и без действий в магазине.
            if (_statUnits != null && _unitService != null)
            {
                _statUnits.text = $"Юниты: {_unitService.Count} / {_unitService.Max}";
            }
        }

        /// <summary>
        /// Создаёт по одной карточке на позицию в порядке регистрации и кэширует изменяемые элементы по
        /// идентификаторам.
        /// </summary>
        private void BuildShopItems()
        {
            // Убираем старые дочерние элементы и обе таблицы ссылок вместе. Иначе при повторной сборке
            // часть обновлений могла бы попасть в уже удалённую карточку.
            _itemsContainer.Clear();
            _buyButtons.Clear();
            _priceLabels.Clear();

            foreach (var item in _shop.Items)
            {
                // Карточки создаются в C#, а внешний вид задаётся классами из ShopStyles.uss. В UXML
                // достаточно контейнера для всего списка.
                var card = new VisualElement();
                card.AddToClassList("shop-item");

                var title = new Label(item.DisplayName);
                title.AddToClassList("item-title");
                card.Add(title);

                var desc = new Label("Улучшение характеристик");
                desc.AddToClassList("item-desc");
                card.Add(desc);

                var price = new Label($"Цена: {item.CurrentPrice}");
                price.AddToClassList("item-price");
                card.Add(price);
                _priceLabels[item.Id] = price;

                // При клике передаётся идентификатор, а не цена на момент построения. Сервис заново получит
                // текущую цену и проверит применимость эффекта.
                var buyBtn = new Button(() => _shop.TryBue(item.Id)) { text = "КУПИТЬ" };
                buyBtn.AddToClassList("buy-button");
                
                _buyButtons[item.Id] = buyBtn;
                card.Add(buyBtn);

                _itemsContainer.Add(card);
            }

            // После создания всех кнопок один общий проход выставляет начальное состояние каждой из них.
            UpdateButtonsState();
        }

        /// <summary>
        /// Включает кнопку, только если хватает монет и эффект применим. Не заменяет проверку самого сервиса
        /// при нажатии.
        /// </summary>
        private void UpdateButtonsState()
        {
            foreach (var item in _shop.Items)
            {
               if (_buyButtons.TryGetValue(item.Id, out var btn))
                {
                    // Например, при заполненном отряде найм недоступен даже с большим балансом, но числовые
                    // улучшения по-прежнему можно купить.
                    bool canBuy = _wallet.Money >= item.CurrentPrice && item.Effect.CanApply();
                    btn.SetEnabled(canBuy);
                }
            }
        }
    }
}