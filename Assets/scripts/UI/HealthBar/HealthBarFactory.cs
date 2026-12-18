using Game.Core.Combat;
using Game.Core.Entities;
using UnityEngine;
using Game.Core.Events;

namespace Game.UI.HealthBar
{
    /// <summary>
    /// Создаёт отдельный объект UI для текущей жизни сущности и подключает его к модели здоровья, камере и
    /// шине. Дальнейшим освобождением объекта управляет владелец.
    /// </summary>
    public sealed class HealthBarFactory : IHealthBarFactory
    {
        /// <summary>Общая шина, через которую представление узнаёт о конце игры.</summary>
        private readonly IEventBus _events;

        /// <summary>Сохраняет контекст сессии, общий для создаваемых полосок.</summary>
        /// <param name="events">
        /// Источник события поражения, передаваемый в <see cref="HealthBarView.Attach"/>.
        /// </param>
        public HealthBarFactory(IEventBus events)
        {
            _events = events;
        }

        /// <summary>Клонирует префаб, проверяет компонент на корне и передаёт ему наблюдаемую сущность.</summary>
        /// <param name="prefab">Шаблон UI; при отсутствии экземпляр не создаётся.</param>
        /// <param name="target">Опорная точка в мире, не родитель создаваемого документа.</param>
        /// <param name="health">Наблюдаемое здоровье.</param>
        /// <param name="cameras">Провайдер для дальнейшей проекции в координаты панели.</param>
        /// <returns>
        /// Готовая полоска или <c>null</c>, если нет шаблона, цели, здоровья либо требуемого компонента.
        /// </returns>
        public HealthBarView Create(GameObject prefab, Transform target, Health health, ICameraProvider cameras, int level = 0)
        {
            if (prefab == null || target == null || health == null) return null;

            // Документ создаётся отдельно от модели. Его позицию вычисляет HealthBarView, поэтому он не
            // должен наследовать масштаб или поворот физического объекта.
            GameObject instance = Object.Instantiate(prefab);

            // Поиск выполняется один раз при создании. Если префаб некорректен, удаляем именно клон, чтобы
            // в сцене не остался пустой документ.
            if (!instance.TryGetComponent(out HealthBarView view))
            {
                Object.Destroy(instance);
                return null;
            }

            view.Attach(target, health, cameras, _events, level);
            return view;
        }
    }
}
