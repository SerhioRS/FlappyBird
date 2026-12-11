using System.Collections.Generic;
using Game.Core.Entities;
using Game.Core.Events;
using Game.Events;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.DamageNumber
{
    /// <summary>
    /// Плавающие числа урона. Каждое число — Label, который летит вверх,
    /// у него уменьшается масштаб и плавно падает прозрачность.
    /// Анимация ручная через Update: UI Toolkit не умеет keyframes.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class DamageNumberUIManager : MonoBehaviour
    {
        private const string BaseClass = "damage-number";
        private const string CriticalClass = "damage-critical";

        [SerializeField, Min(0.1f)] private float _duration = 0.9f;
        [SerializeField, Min(0f)] private float _riseDistance = 90f;
        [SerializeField, Min(0f)] private float _driftRange = 45f;
        [SerializeField, Min(0.1f)] private float _startScale = 1.8f;
        [SerializeField, Min(1)] private int _maxActive = 64;

        private VisualElement _root;
        private Camera _camera;
        private IEventBus _events;

        private readonly List<Active> _active = new();

        private sealed class Active
        {
            public Label Element;
            public Vector2 StartPos;
            public float DriftX;
            public float Elapsed;
            public float StartScale;
        }

        public void Compose(IEventBus events, ICameraProvider cameras)
        {
            _events = events;
            _camera = cameras.Camera;
            _root = GetComponent<UIDocument>().rootVisualElement;

            _events.Subscribe<DamageNumberEvent>(OnDamageNumber);
        }

       private void OnDisable()
        {
            _events?.Unsubscribe<DamageNumberEvent>(OnDamageNumber);

            // Убираем всё, что было на экране, чтобы при повторном включении
            // не висели «мёртвые» числа с прошлой сессии.
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                _active[i].Element?.RemoveFromHierarchy();
            }
            _active.Clear();
        }

        private void OnDamageNumber(DamageNumberEvent e)
        {
            if (_camera == null || _root == null || _root.panel == null) return;
            if (_active.Count >= _maxActive) return;   // Защита от спама (шторма)

            // Проверяем, находится ли точка спавна перед камерой
            Vector3 screen = _camera.WorldToScreenPoint(e.Position);
            if (screen.z <= 0f) return;

            // Переводим мировые координаты в координаты UI-панели
            Vector2 panelPos = RuntimePanelUtils.CameraTransformWorldToPanel(
                _root.panel, e.Position, _camera);

            // ФОРМАТИРОВАНИЕ: Округляем урон до целого числа. 
            // Если крит — добавляем восклицательный знак.
            string amountText = e.IsCritical 
                ? $"{Mathf.RoundToInt(e.Amount)}!" 
                : $"{Mathf.RoundToInt(e.Amount)}";

            var label = new Label(amountText);
            label.AddToClassList(BaseClass);
            
            // Если крит — добавляем USS-класс (в нем должны быть прописаны цвет и жирность)
            if (e.IsCritical) 
            {
                label.AddToClassList(CriticalClass);
            }

            label.style.left = panelPos.x;
            label.style.top = panelPos.y;
            
            // Центрируем pivot в точку попадания
            label.style.translate = new Translate(Length.Percent(-50), Length.Percent(-50));

            _root.Add(label);

            _active.Add(new Active
            {
                Element = label,
                StartPos = panelPos,
                DriftX = Random.Range(-_driftRange, _driftRange),
                Elapsed = 0f,
                // Если крит — визуально делаем цифру больше (на 20%)
                StartScale = _startScale * (e.IsCritical ? 1.2f : 1f)
            });
        }

        

        private void Update()
        {
            if (_active.Count == 0) return;

            float dt = Time.deltaTime;

            for (int i = _active.Count - 1; i >= 0; i--)
            {
                Active n = _active[i];
                n.Elapsed += dt;
                float t = n.Elapsed / _duration;

                if (t >= 1f)
                {
                    n.Element.RemoveFromHierarchy();
                    _active.RemoveAt(i);
                    continue;
                }

                // Ease-out cubic: быстрый старт, плавное торможение
                float eased = 1f - Mathf.Pow(1f - t, 3f);

                // Подъём + горизонтальный дрейф
                float y = n.StartPos.y - eased * _riseDistance;
                float x = n.StartPos.x + n.DriftX * t;

                // Масштаб: большая вспышка → норма
                float scaleT = Mathf.Clamp01(t * 4f);   // быстрый откат к 1f
                float scale = Mathf.Lerp(n.StartScale, 1f, scaleT);

                // Прозрачность: держим до 60%, потом гасим
                float alpha;
                if (t < 0.15f)
                    alpha = t / 0.15f;                  // fade-in 15% времени
                else if (t < 0.6f)
                    alpha = 1f;                          // полная видимость
                else
                    alpha = 1f - (t - 0.6f) / 0.4f;      // fade-out 40%

                n.Element.style.left = x;
                n.Element.style.top = y;
                n.Element.style.scale = new StyleScale(new Scale(new Vector2(scale, scale)));
                n.Element.style.opacity = alpha;
            }
        }
    }
}