using Game.Core.Combat;
using Game.Core.Entities;
using UnityEngine;

namespace Game.UI.HealthBar
{
    /// <summary>
    /// Создаёт экранное представление здоровья для объекта мира. Владелец предоставляет модель и точку
    /// привязки, не разбирая внутреннюю структуру документа UI Toolkit.
    /// </summary>
    public interface IHealthBarFactory
    {
        /// <summary>Создаёт экземпляр полоски и связывает с ним наблюдаемую модель.</summary>
        /// <param name="prefab">Префаб с <see cref="HealthBarView"/> на корневом объекте.</param>
        /// <param name="target">Мировой трансформ, за которым будет следовать полоска.</param>
        /// <param name="health">Модель с текущими и максимальными HP.</param>
        /// <param name="cameras">Провайдер камеры для преобразования координат.</param>
        /// <param name="level">Уровень сущности для подписи над полоской; 0 скрывает подпись.</param>
        /// <returns>Связанное представление либо <c>null</c>, если создание невозможно.</returns>
        HealthBarView Create(GameObject prefab, Transform target, Health health, ICameraProvider cameras, int level = 0);
    }
}
