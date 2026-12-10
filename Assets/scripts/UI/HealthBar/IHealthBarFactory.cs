using Game.Core.Combat;
using Game.Core.Entities;
using UnityEngine;

namespace Game.UI.HealthBar
{
    /// <summary>
    /// Фабрика полосок здоровья: единственное место, где создаётся UI-представление.
    /// Сущность просит полоску, но не знает, как она устроена.
    /// </summary>
    public interface IHealthBarFactory
    {
        HealthBarView Create(GameObject prefab, Transform target, Health health, ICameraProvider cameras);
    }
}
