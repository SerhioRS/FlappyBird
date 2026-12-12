---
aliases:
  - UI Toolkit — привязка и списки
tags:
  - unity/ui-toolkit
  - unity/practice
---

# Практикум UI Toolkit: данные, список и миникарта

[[UI Toolkit|← Теория UI Toolkit]] · [[Structure|Оглавление]]

Эти опыты независимы от HUD в основном конспекте. Сначала создайте в отдельной сцене объект с `UIDocument`, назначьте `PanelSettings`. Для программного примера Source Asset может быть пустым: компонент добавляет элементы в `rootVisualElement`. Если дерево уже содержит другие элементы, они не удаляются. Назначьте ссылку на документ в Inspector, войдите в Play Mode и откройте окно Game.

## 1. Настоящая runtime-привязка Unity 6

Сохраните `BindingLab.cs` в отдельный файл и назначьте рядом с документом. Не добавляйте одновременно другие компоненты, которые управляют созданными им элементами. Здесь нет конвертации типов: Slider и модель используют `float`, TextField и модель — `string`.

```csharp
using Unity.Properties;
using UnityEngine;
using UnityEngine.UIElements;

public sealed class BindingLab : MonoBehaviour
{
    [SerializeField] private UIDocument _document;
    private readonly BindingLabData _data = new BindingLabData();
    private VisualElement _container;
    private Slider _slider;
    private TextField _nameField;
    private Label _energyLabel;
    private Label _nameLabel;
    private Button _charge;
    private int _writes;

    private void OnEnable()
    {
        if (_document == null) { Debug.LogError("Назначьте UIDocument", this); return; }
        _container = new VisualElement { dataSource = _data };
        _slider = new Slider("Энергия", 0f, 100f);
        _nameField = new TextField("Имя робота");
        _energyLabel = new Label();
        _nameLabel = new Label();
        _charge = new Button(Charge) { text = "+10 энергии в модели" };
        _container.Add(_slider);
        _container.Add(_nameField);
        _container.Add(_energyLabel);
        _container.Add(_nameLabel);
        _container.Add(_charge);
        _document.rootVisualElement.Add(_container);

        _slider.SetBinding("value", new DataBinding {
            dataSourcePath = new PropertyPath(nameof(BindingLabData.Energy)),
            bindingMode = BindingMode.TwoWay
        });
        _nameField.SetBinding("value", new DataBinding {
            dataSourcePath = new PropertyPath(nameof(BindingLabData.RobotName)),
            bindingMode = BindingMode.TwoWay
        });
        _nameLabel.SetBinding("text", new DataBinding {
            dataSourcePath = new PropertyPath(nameof(BindingLabData.RobotName)),
            bindingMode = BindingMode.ToTarget
        });
    }

    private void Charge()
    {
        _data.Energy = Mathf.Min(100f, _data.Energy + 10f);
        _writes++;
    }

    private void Update()
    {
        // Эта строка — ручное представление, независимое от двусторонней привязки.
        if (_energyLabel != null)
            _energyLabel.text = $"Модель: {_data.Energy:F1}; команд кнопки: {_writes}";
    }

    private void OnDisable()
    {
        if (_slider != null) _slider.ClearBinding("value");
        if (_nameField != null) _nameField.ClearBinding("value");
        if (_nameLabel != null) _nameLabel.ClearBinding("text");
        if (_charge != null) _charge.clicked -= Charge;
        _container?.RemoveFromHierarchy();
        _container = null;
        _slider = null; _nameField = null; _energyLabel = null; _nameLabel = null; _charge = null;
    }
}

public sealed class BindingLabData
{
    private float _energy = 20f;
    private string _robotName = "Курьер";
    [CreateProperty] public float Energy { get => _energy; set => _energy = Mathf.Clamp(value, 0f, 100f); }
    [CreateProperty] public string RobotName { get => _robotName; set => _robotName = value ?? ""; }
}
```

Дерево наследует `dataSource` от контейнера; каждый `DataBinding` задаёт собственный путь. `TwoWay` позволяет менять свойство источника из UI и отображать изменение источника в UI. `ToTarget` только показывает имя в Label. `PropertyPath(nameof(...))` обращается к **имени C#-свойства**, а `"value"`/`"text"` — к свойствам визуального элемента. `CreateProperty` делает пользовательские свойства доступными системе Unity Properties. `_energyLabel` обновляется вручную для сравнения; это не binding.

**Проверка:** сначала Slider показывает 20, имя — «Курьер». Переместите Slider на 40: строка модели показывает около 40. Нажмите кнопку: модель и Slider переходят примерно к 50. Измените имя и подтвердите ввод; Label повторяет его. Выключите и включите компонент десять раз: одна кнопка увеличивает значение на 10, а не на 100. Обновления binding происходят в цикле панели, поэтому не требуйте одинакового значения внутри той же синхронной строки кода, в которой изменили модель.

У этого простого источника нет уведомлений о версии и изменениях; он не демонстрирует оптимизацию обновления. Для большого набора данных изучите `INotifyBindablePropertyChanged` и `IDataSourceViewHashProvider` и сравните на Profiler. В ручном примере из [[UI Toolkit#5.8. Связь данных вручную|раздела 5.8]] начальная отрисовка и событие явно принадлежат коду; здесь синхронизацию свойства выполняет система binding. Инструмент UI Toolkit Debugger показывает источник, путь и ошибки разрешения. Если версия редактора отличается, сверяйте API с документацией установленного редактора; пример статически проверен, но не запущен в Unity.

### Привязка в UI Builder

Создайте в Builder `Slider`, сохраните UXML и выберите его `value` → Binding → Data Binding. Укажите путь `Energy`, направление Two Way и тип источника `BindingLabData`, если Builder предлагает указать его для подсказок. Это **описание привязки**, а не создание runtime-экземпляра модели: во время работы код должен назначить реальный источник в `dataSource` элемента или родителя. При назначении source asset заново проверьте, что не осталось второй программной привязки того же свойства. Имена полей интерфейса Builder могут различаться в версиях.

## 2. Виртуализированный журнал

Следующий компонент создаёт 100 записей, но `ListView` создаёт и переиспользует только необходимое число визуальных строк. Назначьте другой объект с UIDocument или используйте этот опыт отдельно от предыдущего.

```csharp
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public sealed class JournalLab : MonoBehaviour
{
    [SerializeField] private UIDocument _document;
    private readonly List<string> _records = new List<string>();
    private ListView _list;

    private void OnEnable()
    {
        if (_document == null) { Debug.LogError("Назначьте UIDocument", this); return; }
        if (_records.Count == 0)
            for (int i = 1; i <= 100; i++) _records.Add($"Доставка {i}");
        _list = new ListView
        {
            itemsSource = _records,
            fixedItemHeight = 30f,
            virtualizationMethod = CollectionVirtualizationMethod.FixedHeight,
            selectionType = SelectionType.Single,
            makeItem = () => new Label(),
            bindItem = (element, index) => ((Label)element).text = _records[index],
            unbindItem = (element, index) => ((Label)element).text = string.Empty
        };
        _list.style.height = 180f;
        _document.rootVisualElement.Add(_list);
    }

    private void OnDisable()
    {
        _list?.RemoveFromHierarchy();
        _list = null;
    }
}
```

Прокрутите до конца и обратно: номера должны соответствовать строкам без дубликатов. При изменении данных вызовите `RefreshItems`, при изменении способа создания строк — `Rebuild`. Для кнопки в строке не захватывайте индекс из `makeItem`: сохраните актуальную запись в элементе во время `bindItem` и снимите подписку/ссылку в `unbindItem`. Здесь кнопок и подписок нет, поэтому этот риск отсутствует, а не решён универсально.

## 3. Миникарта и проверка качества

Используйте расчёт из [[Практикум по математике#Координаты миникарты|математического практикума]]: центр мира отображается в центр карты, поворот камеры учитывается до переворота оси панели. Не подменяйте эти координаты Screen-пикселями. Для меток поверх сцены используйте отдельный путь [[Transform#От пикселя к панели UI Toolkit|мир → панель]].

**Проверки:** меняйте размер окна и длину имени, проверяйте видимость элементов, фокус и нажатия; откройте и закройте интерфейс десять раз. В Debugger найдите `display: none`, перебитый `style` и элемент, перекрывающий указатель. Профилируйте ручную запись текста и binding в одинаковых условиях; код выше не является измерением и не доказывает превосходства любого подхода.

## 4. Свой VisualElement с Painter2D

Создайте `CourierMiniMapElement.cs` в runtime-сборке. Это минимальная схема с одним маркером, а не полнофункциональная карта: объекту передают **уже вычисленные локальные координаты панели**. Она показывает, где находится ответственность отрисовки относительно математики из модуля 1.

```csharp
using UnityEngine;
using UnityEngine.UIElements;

[UxmlElement]
public partial class CourierMiniMapElement : VisualElement
{
    private Vector2 _marker = new Vector2(50f, 50f);

    [UxmlAttribute]
    public string Caption { get; set; } = "Карта";

    public CourierMiniMapElement()
    {
        style.width = 100f;
        style.height = 100f;
        generateVisualContent += Paint;
    }

    public void SetMarker(Vector2 localPoint)
    {
        if (_marker == localPoint) return;
        _marker = localPoint;
        MarkDirtyRepaint();
    }

    private void Paint(MeshGenerationContext context)
    {
        Painter2D painter = context.painter2D;
        painter.strokeColor = Color.white;
        painter.lineWidth = 2f;
        Rect bounds = contentRect;
        painter.BeginPath();
        painter.MoveTo(new Vector2(bounds.xMin, bounds.yMin));
        painter.LineTo(new Vector2(bounds.xMax, bounds.yMin));
        painter.LineTo(new Vector2(bounds.xMax, bounds.yMax));
        painter.LineTo(new Vector2(bounds.xMin, bounds.yMax));
        painter.ClosePath();
        painter.Stroke();
        painter.strokeColor = Color.cyan;
        painter.BeginPath();
        painter.MoveTo(_marker + Vector2.left * 4f);
        painter.LineTo(_marker + Vector2.right * 4f);
        painter.MoveTo(_marker + Vector2.up * 4f);
        painter.LineTo(_marker + Vector2.down * 4f);
        painter.Stroke();
    }
}
```

`Caption` демонстрирует UXML-атрибут и пока не рисуется; для надписи добавьте отдельный Label. Чтобы создать элемент без Builder, добавьте в метод включения компонента с UIDocument:

```csharp
// В методе, где root — rootVisualElement назначенного UIDocument.
var map = new CourierMiniMapElement();
root.Add(map);
map.SetMarker(new Vector2(70f, 30f));
```

В Builder выберите пользовательский элемент из проекта и добавьте его в дерево; Unity генерирует поддержку UXML для `partial` класса с атрибутом `[UxmlElement]`. Если элемент не появился, дождитесь компиляции и проверьте Console и доступность runtime-сборки. При размере 100×100 маркер `(70; 30)` расположен правее и выше центра `(50; 50)`; положительная Y панели направлена вниз. Изменение размера автоматически перерисовывает геометрию рамки, но маркер остаётся в прежних локальных координатах — для адаптивной карты пересчитайте его при `GeometryChangedEvent`. Не вызывайте `MarkDirtyRepaint` бесконечно из `Paint`.
