---
aliases:
  - Доставка груза — практикум Transform
tags:
  - unity/transform
  - unity/practice
  - курс/модуль-02
---

# Практикум по Transform: доставка груза

[[Structure|Карта курса]] · [[Transform|← Теория и шпаргалка]] · [[#Проверки и диагностика|Проверки]]

**Результат:** робот подбирает груз, поворачивается, довозит его до платформы и передаёт ей без скачка. Робот отъезжает — груз остаётся на платформе. Платформа поворачивается — груз едет вместе с ней. Вы проверите не только цифры на экране, но и родителя, ориентацию и собственные оси. В этом практикуме перемещения дискретные: мы изучаем преобразования, а не физику или анимацию.

![План маршрута: подбор, доставка к Dock и проверка после отъезда](figures/tr-route.svg)

> [!info] Условия опыта
> План — мировые X и Z, высота каждой точки крепления 1. Корни имеют единичный масштаб. Положительный поворот вокруг Y на 90° переводит +Z в +X. На платформе Dock сначала направлен вдоль −X; нос груза в момент передачи направлен вдоль +X. Поэтому совпадающие позиции **не** означают совпадающую ориентацию.

## Сборка робота и платформы

Используйте отдельную сцену из [[Transform#Учебная сцена|основной заметки]] или создайте новую. В последнем случае создайте пустой `Lab`, кубы `Robot`, `Platform`, `Cargo` и пустые `Socket`, `Dock`. Имена в таблице нужны для удобства, код работает со ссылками Inspector. Вложите детей до ввода локальных значений.

| Объект | Родитель | Локальная Position | Локальная Rotation | Scale |
|---|---|---|---|---|
| Robot | нет | `(2; 0; 3)` | `(0; 90; 0)` | `(1; 1; 1)` |
| Socket | Robot | `(0; 1; 2)` | `(0; 0; 0)` | `(1; 1; 1)` |
| Platform | нет | `(10; 0; 6)` | `(0; −90; 0)` | `(1; 1; 1)` |
| Dock | Platform | `(0; 1; 2)` | `(0; 0; 0)` | `(1; 1; 1)` |
| Cargo | нет | `(4; 1; 3)` | `(0; 90; 0)` | `(1; 1; 1)` |
| Lab | нет | `(0; 0; 0)` | `(0; 0; 0)` | `(1; 1; 1)` |

Если кубы пересекают воображаемую землю, это не мешает расчёту: здесь начало корня находится на высоте ноль. Визуальную геометрию можно сместить и масштабировать через детей, не трогая логический корень и опоры. Уберите существующие `BoxCollider`, если не хотите отвлекаться на них: физика здесь не участвует. Окрасьте робота и груз в разные цвета, чтобы видеть результат.

### Корпус, датчик и нос

1. Внутри `Robot` создайте пустой `YawPivot` на локальной позиции `(0; 1; 0)` с нулевым вращением и единичным масштабом. Внутри него создайте `PitchPivot` с нулевой локальной позой и единичным масштабом.
2. Внутри `PitchPivot` создайте визуальный куб `SensorVisual`, локальная позиция `(0; 0; 0.5)`, scale `(0.2; 0.2; 1)`, rotation ноль. Длинная грань указывает вдоль локальной +Z. `Socket` остаётся отдельным ребёнком Robot, а не ребёнком датчика.
3. Поверните `YawPivot` локально вокруг Y на 30°: должен повернуться только датчик. Поверните `PitchPivot` вокруг X на −20°: нос поднимется. Верните оба поворота в ноль. Компонент проверки маршрута не управляет датчиком.
4. Если нужен видимый нос груза, добавьте маленький куб ребёнком `Cargo` с локальной позицией `(0; 0; 0.65)` и масштабом `(0.2; 0.2; 0.3)`. Его поворот должен быть нулевым. Это метка направления, не новая точка крепления.

### Камера

Назначьте камере положение, с которого виден весь маршрут. Для удобного верхнего вида можно использовать `(6; 18; 5)`, rotation `(90; 0; 0)`, orthographic, size 8. При таком виде верх изображения соответствует +Z, а верх камеры остаётся ориентированным вдоль +Z мира. Камера должна быть отдельным корнем, не дочерним объектом Robot. Выключите конкурирующие контроллеры камеры. Включите Gizmos, если нужны отладочные линии.

Чтобы отдельно испытать сглаженное сопровождение, используйте полный компонент [[Transform#Следование и LateUpdate|CourierCamera из теории]]. Установите Target = Robot и по желанию включите Follow Heading. Не используйте его во время автоматической проверки статичной верхней камеры ниже: сглаживание завершится позже того же кадра, а скрипт проверяет именно независимость ориентации камеры при передаче.

## Сначала предскажите

| Этап | Robot: позиция и курс | Груз: мировая позиция | Родитель груза |
|---|---|---|---|
| 0 · начало | `(2; 0; 3)`, +90° | `(4; 1; 3)` | нет |
| 1 · подбор | без изменения | `(4; 1; 3)` | Socket |
| 2 · разворот и первый участок | `(2; 0; 6)`, 0° | `(2; 1; 8)` | Socket |
| 3 · прибытие | `(6; 0; 6)`, +90° | `(8; 1; 6)` | Socket |
| 4 · передача | без изменения | `(8; 1; 6)` | Dock |
| 5 · отъезд | `(4; 0; 6)`, +90° | `(8; 1; 6)` | Dock |
| 6 · поворот платформы | без изменения | `(10; 1; 8)` | Dock |

Как получить последнюю строку? Начало платформы `(10; 0; 6)`, её новый курс 0°, а Dock по-прежнему находится локально в `(0; 1; 2)`. Следовательно, Dock и груз находятся на два метра вперёд по мировой Z и на метр вверх. Мировой курс груза после передачи был +90°; локальный относительно платформы/Dock с курсом −90° — 180°. Когда платформа повернётся до 0°, мировой курс груза станет 180°, то есть его нос укажет вдоль −Z.

## Компонент пошаговой проверки

Создайте **отдельный** `TransformDeliveryLab.cs`, назначьте компонент на `Lab`. В Inspector заполните `Robot`, `Socket`, `Platform`, `Dock`, `Cargo`, `View Camera`. Камера — компонент `Camera`, остальные поля — соответствующие Transform. Войдите в Play Mode. В меню компонента выберите **0 Reset**, затем **1 Pick Up**, **2 Move North**, **3 Arrive**, **4 Deliver**, **5 Back Away**, **6 Turn Platform**. Консоль сообщает `PASS` или `FAIL` для каждого критерия. Команды защищены от неверного порядка.

```csharp
using UnityEngine;

public sealed class TransformDeliveryLab : MonoBehaviour
{
    [SerializeField] private Transform _robot;
    [SerializeField] private Transform _socket;
    [SerializeField] private Transform _platform;
    [SerializeField] private Transform _dock;
    [SerializeField] private Transform _cargo;
    [SerializeField] private Camera _viewCamera;

    private int _stage = -1;
    private Quaternion _cameraRotation;
    private const float PositionTolerance = 0.001f;
    private const float AngleTolerance = 0.1f;

    private bool Ready()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("Войдите в Play Mode перед запуском опыта.", this);
            return false;
        }
        if (_robot == null || _socket == null || _platform == null ||
            _dock == null || _cargo == null || _viewCamera == null)
        {
            Debug.LogError("Назначьте пять Transform и камеру в Inspector.", this);
            return false;
        }
        return true;
    }

    private bool AtStage(int expected)
    {
        if (!Ready()) return false;
        if (_stage == expected) return true;
        Debug.LogError($"Нужен этап {expected}, сейчас {_stage}. Начните с 0 Reset.", this);
        return false;
    }

    private void Check(bool result, string description)
    {
        if (result) Debug.Log($"PASS: {description}", this);
        else Debug.LogError($"FAIL: {description}", this);
    }

    private void CheckPosition(Transform item, Vector3 expected, string name)
    {
        float error = Vector3.Distance(item.position, expected);
        Check(error <= PositionTolerance,
            $"{name}: ожидалось {expected}, получено {item.position}, ошибка {error:F4}");
    }

    private void CheckRotation(Transform item, Quaternion expected, string name)
    {
        float error = Quaternion.Angle(item.rotation, expected);
        Check(error <= AngleTolerance, $"{name}: ошибка вращения {error:F3}°");
    }

    private void CheckCamera()
    {
        Check(Quaternion.Angle(_viewCamera.transform.rotation, _cameraRotation) <= AngleTolerance,
            "Камера сохранила исходную ориентацию и не наследовала крен");
    }

    private void SetSocket(Transform socket, Transform parent)
    {
        socket.SetParent(parent, false);
        socket.SetLocalPositionAndRotation(new Vector3(0f, 1f, 2f), Quaternion.identity);
        socket.localScale = Vector3.one;
    }

    [ContextMenu("0 Reset")]
    private void ResetLab()
    {
        if (!Ready()) return;
        // Стенд предполагает независимые корни Robot и Platform.
        if (_robot.parent != null || _platform.parent != null ||
            _viewCamera.transform.IsChildOf(_robot) || _viewCamera.transform.IsChildOf(_platform))
        {
            Debug.LogError("Robot, Platform и камера должны быть независимыми корнями.", this);
            return;
        }
        _cargo.SetParent(null, false);
        _robot.localScale = Vector3.one;
        _platform.localScale = Vector3.one;
        _robot.SetPositionAndRotation(new Vector3(2f, 0f, 3f), Quaternion.Euler(0f, 90f, 0f));
        _platform.SetPositionAndRotation(new Vector3(10f, 0f, 6f), Quaternion.Euler(0f, -90f, 0f));
        SetSocket(_socket, _robot);
        SetSocket(_dock, _platform);
        _cargo.localScale = Vector3.one;
        _cargo.SetPositionAndRotation(_socket.position, _socket.rotation);
        _cameraRotation = _viewCamera.transform.rotation;
        _stage = 0;
        CheckPosition(_socket, new Vector3(4f, 1f, 3f), "Socket в начале");
        CheckPosition(_dock, new Vector3(8f, 1f, 6f), "Dock в начале");
        Check(Mathf.Abs(Vector3.Distance(_socket.position, _dock.position) - 5f) < PositionTolerance,
            "Расстояние между креплениями равно 5");
        CheckRotation(_cargo, Quaternion.Euler(0f, 90f, 0f), "Начальный курс груза");
    }

    [ContextMenu("1 Pick Up")]
    private void PickUp()
    {
        if (!AtStage(0)) return;
        Vector3 before = _cargo.position;
        Quaternion beforeRotation = _cargo.rotation;
        _cargo.SetParent(_socket, true);
        _stage = 1;
        Check(_cargo.parent == _socket, "Груз принадлежит Socket");
        CheckPosition(_cargo, before, "Подбор без скачка");
        CheckRotation(_cargo, beforeRotation, "Ориентация при подборе");
        Check(_cargo.localPosition.sqrMagnitude < PositionTolerance * PositionTolerance,
            "Груз совпадает с Socket локально");
    }

    [ContextMenu("2 Move North")]
    private void MoveNorth()
    {
        if (!AtStage(1)) return;
        _robot.rotation = Quaternion.identity;
        _robot.position = new Vector3(2f, 0f, 6f);
        _stage = 2;
        CheckPosition(_cargo, new Vector3(2f, 1f, 8f), "Груз после первого участка");
        CheckRotation(_cargo, Quaternion.identity, "Груз развернулся вместе с роботом");
        CheckCamera();
    }

    [ContextMenu("3 Arrive")]
    private void Arrive()
    {
        if (!AtStage(2)) return;
        _robot.rotation = Quaternion.Euler(0f, 90f, 0f);
        _robot.position = new Vector3(6f, 0f, 6f);
        _stage = 3;
        CheckPosition(_socket, new Vector3(8f, 1f, 6f), "Socket у платформы");
        CheckPosition(_cargo, _dock.position, "Позиции груза и Dock совпадают");
        Check(Mathf.Abs(Quaternion.Angle(_cargo.rotation, _dock.rotation) - 180f) < AngleTolerance,
            "Ориентации груза и Dock различаются на 180°");
    }

    [ContextMenu("4 Deliver")]
    private void Deliver()
    {
        if (!AtStage(3)) return;
        Vector3 before = _cargo.position;
        Quaternion beforeRotation = _cargo.rotation;
        _cargo.SetParent(_dock, true);
        _stage = 4;
        Check(_cargo.parent == _dock, "Груз принадлежит Dock");
        CheckPosition(_cargo, before, "Передача без скачка позиции");
        CheckRotation(_cargo, beforeRotation, "Передача без скачка ориентации");
        Check(_cargo.localPosition.sqrMagnitude < PositionTolerance * PositionTolerance,
            "Начала груза и Dock совпадают");
        Check(Mathf.Abs(Quaternion.Angle(_cargo.localRotation, Quaternion.identity) - 180f) < AngleTolerance,
            "Локальная ориентация относительно Dock отличается на 180°");
    }

    [ContextMenu("5 Back Away")]
    private void BackAway()
    {
        if (!AtStage(4)) return;
        _robot.position = new Vector3(4f, 0f, 6f);
        _stage = 5;
        CheckPosition(_cargo, new Vector3(8f, 1f, 6f), "Груз остался у платформы");
        Check(_cargo.parent == _dock, "Робот больше не является родителем груза");
        CheckCamera();
    }

    [ContextMenu("6 Turn Platform")]
    private void TurnPlatform()
    {
        if (!AtStage(5)) return;
        _platform.rotation = Quaternion.identity;
        _stage = 6;
        CheckPosition(_cargo, new Vector3(10f, 1f, 8f), "Груз повернулся вместе с платформой");
        CheckRotation(_cargo, Quaternion.Euler(0f, 180f, 0f), "Итоговый курс груза");
        CheckCamera();
        Debug.Log("Маршрут завершён. Для нового опыта выберите 0 Reset.", this);
    }
}
```

`Reset` намеренно задаёт все необходимые координаты и связи стенда; не запускайте его на вашей игровой сцене. Допуск позиции 0,001 и угла 0,1° учитывает погрешность вычислений с плавающей точкой. Сравнивать строки Inspector или три угла Эйлера для проверки поворота ненадёжно: разные тройки могут обозначать одну ориентацию. Здесь используется `Quaternion.Angle`.

В коде `Quaternion.Angle` возвращает наименьший угол между ориентациями. На этапе 3 он показывает 180°; на этапе 4 локальное вращение тоже отличается от единичного на 180°. Это не доказывает, что любая произвольная локальная тройка Эйлера обязана быть записана как `(0; 180; 0)`.

## Проверки и диагностика

1. После **0 Reset** прочитайте позиции креплений в Inspector через Debug или Console, а также проверьте расстояние 5. Убедитесь, что `Cargo` отдельный корень.
2. После **1 Pick Up** раскройте `Robot → Socket` в Hierarchy. Если груз не появился внутри, проверьте ссылки. Поверните мысленно систему до запуска следующего шага: локальная нулевая позиция останется на Socket.
3. После **3 Arrive** обе точки в `(8; 1; 6)`, но направление стрелки груза противоположно направлению Dock. Убедитесь по проверке угла, а не только по перекрытию кубов.
4. После **4 Deliver** проверьте нового родителя и что видимая стрелка не прыгнула. Изменение локального поворота — ожидаемое следствие сохранения мировой ориентации.
5. После **5 Back Away** робот не увозит груз. После **6 Turn Platform** груз переходит в `(10; 1; 8)` и смотрит вдоль −Z. Это проверяет связь с платформой, а не только однажды совпавшие координаты.
6. Ориентация независимой камеры сравнивается с запомненной при Reset. Эта проверка не моделирует все возможные настройки камеры: если она изначально имеет крен, она сохраняет именно его. Визуально убедитесь, что выбранный исходный ракурс подходит.

| Симптом | Проверьте |
|---|---|
| Нет пунктов меню | Ошибка компиляции в Console, файл и имя класса, назначен ли компонент Lab |
| `Нужен этап ...` | В Play Mode начните с 0 Reset и выполняйте команды последовательно |
| Исходные координаты неверны | Неправильная ссылка; корни вложены; опоры не являются детьми нужного объекта; другой компонент меняет позу |
| Груз прыгает на передаче | `SetParent(..., true)` ли используется; единичный ли масштаб цепочек; совпали ли точки **до** передачи |
| Груз разворачивается при передаче | Не подменён ли `true` на `false`; не обнуляется ли `localRotation` после передачи |
| Груз уезжает с роботом | Назначен ли новый родитель именно Dock, а не Robot/Socket |
| Камера меняет ориентацию | Проверьте родителей и компоненты, записывающие rotation; отсоединение само по себе не запрещает другому скрипту вращать камеру |
| Мировое значение показано не так, как ожидалось | Обычный Inspector дочернего узла показывает локальную позу; используйте Console или преобразование из теории |

> [!warning] Автопроверка не является физической симуляцией
> Код мгновенно назначает позу на контрольных точках и не проверяет траекторию между ними, столкновения, доступность платформы или работу анимации. `PASS` означает, что выполнен конкретный численный критерий, а не что игра полностью работает.

## Дополнительные опыты

**1. Сравните режимы передачи.** Восстановите стенд. На отдельной копии груза, изначально вложенной с нулевой позой в Socket, попробуйте `SetParent(dock, false)`, когда крепления ещё разнесены. Какими станут мир и направление? Затем повторите с `true`. Не изменяйте проверочный груз во время основного маршрута.

> [!tip]- Ответ
> `false` сохранит локальные нули: груз окажется на Dock `(8; 1; 6)` и будет смотреть вдоль −X. `true` сохранит `(4; 1; 3)` и курс +X, но запишет другие локальные координаты относительно Dock. Передача без прыжка не является автоматическим перемещением к Dock.

**2. Цель датчика.** Поместите отдельный маяк в мировую точку `(7; 4; 7)`, когда Robot находится в исходной позе. Для точки `Socket` вычислите разность, горизонтальную длину, курс и угол подъёма. Почему нельзя использовать разность от начала Robot и ожидать тот же наклон?

> [!tip]- Ответ
> От Socket `(4; 1; 3)` разность `(3; 3; 4)`, горизонталь 5, курс около +36,87°, подъём около 30,96°. От начала Robot высота и горизонтальные компоненты другие. Если шарнир датчика не находится в Socket, вычисляйте направление от **его** начала, а не от крепления груза.

**3. Локальное и мировое смещение камеры.** Для робота, смотрящего вдоль +X, рассчитайте мировые позиции камеры с мировым и курсовым смещениями `(0; 5; −4)` при Robot `(2; 0; 3)`.

> [!tip]- Ответ
> Мировое смещение даёт `(2; 5; −1)`. Смещение позади курса даёт `(-2; 5; 3)`. Во втором варианте поворачивается вектор смещения, но высота остаётся 5. Если применить полный поворот с креном, высота и наклон могут измениться; горизонтальная проекция из примера камеры этого избегает.

**4. Задача без готового листинга.** Добавьте два независимых Dock и выбирайте ближайший по мировому расстоянию. Перед передачей проверяйте максимальный зазор и угловое требование. Решите явно, нужно ли сохранить поворот груза или развернуть его под платформу. Проверьте равные расстояния, отсутствующую ссылку, цель над роботом и повторный подбор после выгрузки.

[[#Практикум по Transform: доставка груза|↑ К началу]] · [[Transform#Как выбрать операцию|Шпаргалка]] · [[Structure|Карта курса]]
