using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Units
{
    /// <summary>
    /// Контракт изменения состава отряда. Магазин и эффекты бонусов используют его для проверки мест и выдачи
    /// бойцов, не управляя пулом или реестром самостоятельно.
    /// </summary>
    public interface IUnitService
    {
        /// <summary>Текущий порядок бойцов. При непустом отряде первый элемент — лидер.</summary>
        IReadOnlyList<Unit> Units { get; }

        /// <summary>Первый боец отряда, то есть текущий лидер, либо <c>null</c> для пустого состава.</summary>
        Unit MainUnit { get; }

        /// <summary>Число бойцов в отряде, включая управляемого.</summary>
        int Count { get; }

        /// <summary>Лимит отряда, используемый при найме и подборе положительных бонусов.</summary>
        int Max { get; }

        /// <summary>Можно ли добавить ещё одного бойца, не превысив <see cref="Max"/>.</summary>
        bool HasFreeSlot { get; }

        /// <summary>
        /// Сигнал об изменении состава; реализация <see cref="UnitService"/> вызывает его после успешного
        /// удаления, не при добавлении.
        /// </summary>
        event Action Changed;

        /// <summary>Добавляет бойца. За проверку лимита перед вызовом отвечает инициатор.</summary>
        /// <param name="origin">Мировая точка отсчёта для первого бойца; дальше используется позиция лидера.</param>
        /// <returns>Выданный, настроенный и зарегистрированный боец.</returns>
        Unit Spawn(Vector3 origin);

        /// <summary>Выводит бойца из состава независимо от причины, в том числе без потери HP.</summary>
        /// <param name="unit">
        /// Участник отряда. Повторная попытка удалить уже выбывшего бойца ничего не меняет.
        /// </param>
        void Remove(Unit unit);

        /// <summary>
        /// Последовательно убирает бойцов с конца списка, пока он не опустеет или не выполнен запрос.
        /// </summary>
        /// <param name="count">Максимальное число удалений. Лидер выбывает последним.</param>
        void RemoveRange(int count);
    }
}
