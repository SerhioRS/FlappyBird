# Архитектура игрового кода

Краткая карта исходников и история рефакторинга. В [корневом README](../../README.md)
отдельно разобраны [игровые механики](../../README.md#gameplay), [реализация](../../README.md#implementation),
[устройство Core](../../README.md#core) и [связь Core с остальными Game.*](../../README.md#bridge).

Сервисы ведут реестры и получают зависимости при сборке сцены. Это сокращает поиск компонентов,
но не исключает его: например, `Unit` и `Enemy` получают коллайдеры в `Awake`, а `UnitWeapon.Fire`
проверяет `GetComponentInParent<Enemy>()` для локального эффекта уже после определения результата попадания.

## Слои

```
Core/                 — инфраструктура без знания о геймплее
  Combat/             — Health (чистая логика), IDamageable
  Entities/           — EntityRegistry<T>, ICameraProvider/CameraProvider
  Events/             — EventBus + IEventBus
  Loop/               — IGameLoop, GameLoop (рассылка кадровых и физических тиков)
  Motion/             — Facing (поворот), IMovementSpeedProvider
  Pooling/            — PrefabPool<T>

World/                — EntityIndex: специализация реестров Core для Unit, Enemy и BuffPickup
Events/               — доменные события: гибель, попадания, предметы, экономика, прогресс, конец игры
Configs/              — типы ScriptableObject для ассетов из Assets/Settings

Units/                — Unit (представление), UnitLocomotion (процедурная походка), IUnitService, UnitService, UnitPlacement, UnitTargetingService, UnitFollowService
Enemies/              — Enemy (представление), EnemyService, EnemyChaseBehaviour
Weapons/              — UnitWeapon (hitscan-луч), WeaponHit, IWeaponHitHandler + UnitWeaponHitHandler
Buffs/                — BuffPickup (предмет), BuffService (спавн+реакция), IBuffEffect + эффекты
Player/               — Player (сборка), PlayerMovement (движение), IPlayerInput + KeyboardPlayerInput
Economy/              — Wallet, MoneyRewardService
Expiriance/           — IExpiriance, ExpirianceService (уровни и остаток опыта)
Shop/, Upgrades/      — каталог, условия покупки, эффекты и общие характеристики отряда
Save/                 — SaveService (PlayerPrefs)
UI/                   — полоски HP, числа урона, магазин, шкала уровня, миникарта, экран поражения
Blood/                — BloodDecalSpawner, BloodDecal
Bootstrap/            — GameBootstrap (композиционный корень)
```

## Ключевые решения

### 1. События для уведомлений, прямые вызовы для команд
Юнит и враг **не знают**, кто их создал и кто вернёт их в пул. Они публикуют
`UnitDiedEvent` / `EnemyDiedEvent`, а сервисы на них подписываются.
Бонус публикует `BuffCollectedEvent`, а `BuffService` решает, какой `IBuffEffect` применить.
Если нужен ответ до продолжения операции, используется прямой вызов, например `Wallet.TrySpend`.
См. [карту издателей и подписчиков](../../README.md#events).

### 2. Сервисы владеют жизненным циклом
`UnitService`, `EnemyService` и `BuffService` выдают экземпляры, ведут реестры и возвращают объекты в пулы.
Таймеры появления находятся в сервисах. Атака врага, срок жизни предмета и ожидание выстрела
отсчитываются в соответствующих компонентах.

### 3. Реестры вместо поиска компонентов
`EntityIndex` содержит `EntityRegistry<Unit>`, `EntityRegistry<Enemy>`, `EntityRegistry<BuffPickup>`.
Коллайдер → владелец определяется через `TryGetOwner(gameObject)` (подъём по родителям, словарь).
Для погони `EnemyChaseBehaviour` вызывает `FindNearest`. Для наведения бойцов
`UnitTargetingService` делает собственный проход по списку врагов примерно раз в 0,1 с.

### 4. Игровой цикл как зависимость
`GameLoop` реализует `IGameLoop` и рассылает `Updated` / `FixedUpdated`. Сервисы сцены могут быть
`MonoBehaviour`, но получать тики через подписку. У компонентов боя, предметов и UI есть собственные
методы Unity и корутины. См. [порядок обновлений](../../README.md#ticks).

### 5. Композиционный корень
`GameBootstrap` создаёт `EventBus`, `EntityIndex`, `CameraProvider` и общие модели сессии,
передаёт их компонентам сцены через `Compose(...)` и конструкторам объектов C#. Сервисы сами
настраивают выданные сущности. Подписки снимаются в `Dispose`, `OnDisable` или `OnDestroy`
в зависимости от владельца.

### 6. Стрельба без префаба снаряда (hitscan)
`UnitWeapon` запрашивает пересечения через `Physics.RaycastNonAlloc` из `_muzzle` на дистанцию
`WeaponConfig.Range`, сортирует заполненную часть буфера и передаёт результаты в `IWeaponHitHandler`.
Свои бойцы пропускаются, бонус заряжается, живой противник получает урон, а прочее препятствие
останавливает луч. `EntityHitEvent` публикуется и для противника, и для окружения; флаг `IsEnemy`
различает эти ветки. Если нормаль исходного попадания почти нулевая, `ResolveImpact` делает
дополнительный короткий запрос для визуального эффекта. [Все ветки обработки](../../README.md#targeting).

### 7. Анимация: клипы Animator плюс процедурные наложения
`StrafeAnim.controller` содержит только клипы покоя и стрейфа. `Unit` раскладывает скорость тела на
продольную и поперечную составляющие относительно взгляда модели: поперечная включает стрейф, а
продольную обрабатывает `UnitLocomotion` — шаг вперёд и назад без отдельных клипов. Ориентация модели
определяется по костям бёдер в позе префаба, поэтому поправка `_modelYawOffset` не влияет на расчёт.
Запись костей выполняется в `LateUpdate`, уже после вычисления Animator.

Гибель врага тоже процедурная: `Enemy.PlayDeathSequence` фиксирует позу, отключает физику и коллайдеры
и заваливает зомби на спину с последующим проваливанием в землю. `EnemyService` возвращает объект в пул
только после окончания этой анимации, поэтому награды по-прежнему начисляются синхронно в момент смерти.

## Что изменилось по сравнению с исходным кодом

| Было | Стало |
|---|---|
| `Controller` + `KeyboardPlayerInput` (дубль логики ввода) | только `IPlayerInput` → `KeyboardPlayerInput` |
| `Player.FixedUpdate` сам двигал тело | `Player` собирает, `PlayerMovement` двигает |
| `Unit` искал врагов через `Physics.OverlapSphere` каждый кадр | `UnitTargetingService` + один проход по врагам на каждого бойца за интервал |
| `Unit`/`Enemy` сами уменьшали HP и вызывали `Died` | `Health` (чистая логика) + события |
| `Enemy` искал юнитов перебором детей игрока | `EnemyChaseBehaviour` + `EntityRegistry<Unit>` |
| `Gun` наносил урон через `TryGetComponent<IDamageable>` | `IWeaponHitHandler` + реестры |
| `Bullet` сам решал, кого бить, и сам спавнил кровь при любом коллайдере | Правила — в `UnitWeaponHitHandler`, эффекты — в компонентах и подписчиках событий |
| Пуля-префаб с Rigidbody, пулом и `OnTriggerEnter` на каждый выстрел | hitscan: `RaycastNonAlloc` с переиспользуемым буфером, без летящего объекта |
| `HealthBarPositioner` делал `Q<>` каждый кадр и лез в `Camera.main` | `HealthBarView` кэширует элементы, камера из `ICameraProvider` |
| `UnitService` держал пул и логику расстановки | `UnitPlacement` отдельно |
| `EnemySpawner`/`BuffSpawner` дублировали пул+таймер | `EnemyService`/`BuffService` |
| `BloodDecalSpawner` проверял `GetComponent<Enemy>()` | проверка по реестрам |

## Как расширять

* **Новый тип события** — `readonly struct` в `Events/`, публикация в представлении, подписка в сервисе.
* **Новое поведение врага** — отдельный класс-поведение, сервис тикает его в `FixedUpdated`.
* **Новый эффект бонуса** — реализация `IBuffEffect`, внедряется в `BuffService.Compose`.
* **Новая цель для оружия** — расширить `UnitWeaponHitHandler` (правила) или добавить свой `IWeaponHitHandler`.
* **Новый UI над сущностью** — фабрика по образцу `IHealthBarFactory`.

## Замечание по ссылкам в сцене

GUID-ы скриптов сохранены при переименованиях (`Unit`, `Enemy`, `UnitService`,
`EnemyService`, `BuffService`, `BuffPickup`, `HealthBarView`, `GameBootstrap`), поэтому
сцена и префабы продолжают ссылаться на те же ассеты. Новые компоненты (`GameLoop`,
`UnitTargetingService`) добавлены в сцену на объект `GameDi` и проброшены в бутстрап.
`Bullet.cs` и `Bullet.prefab` удалены: ссылки на префаб пули убраны из префабов юнитов,
а `UnitWeapon` получает обработчик попаданий и улучшения через `Unit.Compose`.

Наличие скрипта в проекте само по себе не означает, что он подключён. В частности, в сохранённой
`SampleScene` не назначена обязательная ссылка `_minimap`. Перед запуском проверьте
[привязки в Inspector](../../README.md#scene-checks).
