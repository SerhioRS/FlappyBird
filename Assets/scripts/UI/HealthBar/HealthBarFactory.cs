using Game.Core.Combat;
using Game.Core.Entities;
using UnityEngine;

namespace Game.UI.HealthBar
{
    /// <summary>
    /// Реализация <see cref="IHealthBarFactory"/>: создаёт префаб полоски,
    /// достаёт из него представление через <see cref="HealthBarView"/> в префабе
    /// и связывает его со здоровьем.
    /// </summary>
    public sealed class HealthBarFactory : IHealthBarFactory
    {
        public HealthBarView Create(GameObject prefab, Transform target, Health health, ICameraProvider cameras)
        {
            if (prefab == null || target == null || health == null) return null;

            GameObject instance = Object.Instantiate(prefab);

            if (!instance.TryGetComponent(out HealthBarView view))
            {
                Object.Destroy(instance);
                return null;
            }

            view.Attach(target, health, cameras);
            return view;
        }
    }
}
