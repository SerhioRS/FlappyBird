# Архитектура игрового кода

Рефакторинг привёл проект к сервисной архитектуре с единым принципом ответственности (SRP)
и событийной связью между системами. Главное правило: **в рантайме никто не ищет компоненты**
(`GetComponent`, `TryGetComponent`, `GetComponentInChildren`, `Camera.main` в апдейте, `Q<>` каждый кадр,
`FindObjectsOfType`). Всё, что нужно, либо приходит из инспектора, либо берётся из реестров.

## Слои

```
Core/                 — инфраструктура без знания о геймплее
  Combat/             — Health (чистая логика), IDamageable
  Entities/           — EntityRegistry<T>, EntityIndex, ICameraProvider/CameraProvider
  Events/             — EventBus + IEventBus
  Loop/               — IGameLoop, GameLoop (единственный Update/FixedUpdate)
  Motion/             — Facing (поворот), IMovementSpeedProvider
  Pooling/            — PrefabPool<T>

Events/               — доменные события: UnitDiedEvent, EnemyDiedEvent, BuffCollectedEvent

Units/                — Unit (представление), IUnitService, UnitService, UnitPlacement, UnitTargetingService
Enemies/              — Enemy (представление), EnemyService, EnemyChaseBehaviour
Weapons/              — UnitWeapon (hitscan-луч), WeaponHit, IWeaponHitHandler + UnitWeaponHitHandler
Buffs/                — BuffPickup (предмет), BuffService (спавн+реакция), IBuffEffect + эффекты
Player/               — Player (сборка), PlayerMovement (движение), IPlayerInput + KeyboardPlayerInput
UI/HealthBar/         — HealthBarView (UI), IHealthBarFactory + HealthBarFactory
Blood/                — BloodDecalSpawner
Bootstrap/            — GameBootstrap (композиционный корень)
```

## Ключевые решения

### 1. События вместо прямых вызовов
Юнит и враг **не знают**, кто их создал и кто вернёт их в пул. Они публикуют
`UnitDiedEvent` / `EnemyDiedEvent`, а сервисы на них подписываются.
Бонус публикует `BuffCollectedEvent`, а `BuffService` решает, какой `IBuffEffect` применить.

### 2. Сервисы владеют жизненным циклом
`UnitService`, `EnemyService`, `BuffService` — единственные точки создания и уничтожения своих сущностей.
Спавн, пул, реестр и таймеры живут там, а не в компонентах сущностей.

### 3. Реестры вместо поиска компонентов
`EntityIndex` содержит `EntityRegistry<Unit>`, `EntityRegistry<Enemy>`, `EntityRegistry<BuffPickup>`.
Коллайдер → владелец определяется через `TryGetOwner(gameObject)` (подъём по родителям, словарь).
Поиск ближайшей цели — `FindNearest` по списку, без `Physics.OverlapSphere` каждый кадр.

### 4. Игровой цикл как зависимость
`IGameLoop` публикует `Updated` / `FixedUpdated`. Сервисы подписываются и не наследуют
MonoBehaviour ради `Update`. `Time.deltaTime` читается только в `GameLoop` и в представлениях.

### 5. Композиционный корень
`GameBootstrap` — единственное место, где создаются `EventBus`, `EntityIndex`, `CameraProvider`,
эффекты и хит-хендлеры, и где сервисы получают зависимости через `Compose(...)` / `Dispose()`.

### 6. Стрельба без префабов (hitscan)
Каждый выстрел `UnitWeapon` — это один `Physics.RaycastNonAlloc` из `_muzzle` вперёд
на дистанцию `WeaponConfig.Range`, без инстанцирования, Rigidbody и пула снарядов.
Попадания сортируются по дистанции и передаются в `IWeaponHitHandler` как `WeaponHit`
(урон, направление, коллайдер, точка и нормаль из `RaycastHit`), пока выстрел не будет израсходован.
Правила боя не изменились: свои юниты луч проходит насквозь, бонус заряжается,
а урон, `EntityHitEvent` (кровь), числа урона и стаггер применяются только к живым врагам
из `EntityRegistry<Enemy>`. Импакт использует точные точку и нормаль луча,
поэтому дополнительный рейкаст из позиции пули больше не нужен.

## Что изменилось по сравнению с исходным кодом

| Было | Стало |
|---|---|
| `Controller` + `KeyboardPlayerInput` (дубль логики ввода) | только `IPlayerInput` → `KeyboardPlayerInput` |
| `Player.FixedUpdate` сам двигал тело | `Player` собирает, `PlayerMovement` двигает |
| `Unit` искал врагов через `Physics.OverlapSphere` каждый кадр | `UnitTargetingService` + реестр, один проход |
| `Unit`/`Enemy` сами уменьшали HP и вызывали `Died` | `Health` (чистая логика) + события |
| `Enemy` искал юнитов перебором детей игрока | `EnemyChaseBehaviour` + `EntityRegistry<Unit>` |
| `Gun` наносил урон через `TryGetComponent<IDamageable>` | `IWeaponHitHandler` + реестры |
| `Bullet` сам решал, кого бить, и сам спавнил кровь при любом коллайдере | `Bullet` только летит; правила — в хит-хендлере |
| Пуля-префаб с Rigidbody, пулом и `OnTriggerEnter` на каждый выстрел | hitscan: `RaycastNonAlloc` без аллокаций, правила — в хит-хендлере |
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
оружию достаточно `_muzzle` и `WeaponConfig`.
