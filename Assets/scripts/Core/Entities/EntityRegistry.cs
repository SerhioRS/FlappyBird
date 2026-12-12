using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Core.Entities
{
    /// <summary>
    /// Ведёт два представления одной группы компонентов: упорядоченный список для обхода и индекс по объекту
    /// сцены для поиска владельца коллайдера.
    /// </summary>
    /// <remarks>
    /// Реестр не отслеживает активность, здоровье или уничтожение объектов автоматически. Владелец
    /// регистрирует ровно один компонент данного типа на объект и снимает его до возврата в пул.
    /// </remarks>
    /// <typeparam name="T">Компонент, по которому внешний сервис идентифицирует сущность.</typeparam>
    public sealed class EntityRegistry<T> where T : Component
    {
        /// <summary>Компоненты в порядке добавления; удаление сдвигает последующие элементы.</summary>
        private readonly List<T> _items = new();
        /// <summary>Быстрый доступ по объекту, на котором расположен зарегистрированный компонент.</summary>
        private readonly Dictionary<GameObject, T> _byObject = new();

        /// <summary>
        /// Живое представление списка, а не снимок. Изменения состава видны уже при следующем обращении по
        /// индексу.
        /// </summary>
        public IReadOnlyList<T> Items => _items;

        /// <summary>Количество зарегистрированных компонентов без дополнительного отбора по состоянию.</summary>
        public int Count => _items.Count;

        /// <summary>Регистрирует компонент сразу в обоих представлениях.</summary>
        /// <param name="item">Компонент на объекте-владельце, не обязательно на самом коллайдере.</param>
        /// <returns>
        /// <c>true</c>, если добавлена запись; <c>false</c> для пустой ссылки или уже занятого объекта.
        /// </returns>
        public bool Add(T item)
        {
            if (item == null) return false;

            // Уникален GameObject, а не ссылка на компонент. Второй компонент на том же объекте не должен
            // появиться только в списке и нарушить согласованность индексов.
            GameObject key = item.gameObject;
            if (_byObject.ContainsKey(key)) return false;

            _byObject.Add(key, item);
            _items.Add(item);
            return true;
        }

        /// <summary>Удаляет компонент из индекса и списка, но не выключает и не уничтожает объект.</summary>
        /// <param name="item">Тот же экземпляр компонента, который был передан в <see cref="Add"/>.</param>
        /// <returns>
        /// <c>true</c> при успешном удалении ключа объекта из словаря; результат удаления из списка отдельно
        /// не проверяется.
        /// </returns>
        public bool Remove(T item)
        {
            if (item == null) return false;
            // Сначала удаляем ключ. При повторном вызове его уже нет и линейный проход по списку не нужен.
            if (!_byObject.Remove(item.gameObject)) return false;

            _items.Remove(item);
            return true;
        }

        /// <summary>
        /// Забывает все регистрации. Возврат объектов в пул остаётся обязанностью сервиса-владельца.
        /// </summary>
        public void Clear()
        {
            _byObject.Clear();
            _items.Clear();
        }

        /// <summary>Проверяет только ключ самого объекта, не поднимаясь по родителям.</summary>
        /// <param name="item">Компонент, чей <c>GameObject</c> нужно проверить.</param>
        /// <returns><c>true</c>, если объект уже представлен в словаре.</returns>
        public bool Contains(T item) => item != null && _byObject.ContainsKey(item.gameObject);

        /// <summary>Ищет ближайшего зарегистрированного владельца в иерархии, начиная с объекта источника.</summary>
        /// <param name="source">Например, объект дочернего коллайдера, который вернула физика.</param>
        /// <param name="item">При успехе — компонент владельца, при неудаче — <c>null</c>.</param>
        /// <returns><c>true</c>, если зарегистрирован сам источник или один из его предков.</returns>
        public bool TryGetOwner(GameObject source, out T item)
        {
            item = null;
            if (source == null) return false;

            // На каждом уровне проверяем только ключ в словаре. Первый найденный владелец приоритетнее
            // более далёкого родителя; соседние ветви обходить не нужно.
            for (Transform current = source.transform; current != null; current = current.parent)
            {
                if (_byObject.TryGetValue(current.gameObject, out item)) return true;
            }

            return false;
        }

        /// <summary>
        /// За один проход выбирает ближайший компонент в трёхмерном пространстве с учётом необязательного
        /// фильтра.
        /// </summary>
        /// <param name="position">Мировая точка, от которой измеряется расстояние.</param>
        /// <param name="maxRadius">
        /// Включительная граница в единицах мира. Неположительное значение снимает ограничение.
        /// </param>
        /// <param name="predicate">
        /// Дополнительное условие допуска, например проверка живой цели. При <c>null</c> пропускается.
        /// </param>
        /// <returns>
        /// Ближайший кандидат или <c>null</c>; при равенстве расстояний побеждает последний в списке.
        /// </returns>
        public T FindNearest(Vector3 position, float maxRadius, Predicate<T> predicate = null)
        {
            // Храним квадрат лучшего расстояния: сравнение эквивалентно сравнению длин, но не требует
            // извлекать корень для каждого объекта.
            float bestSqr = maxRadius > 0f ? maxRadius * maxRadius : float.MaxValue;
            T nearest = null;

            for (int i = 0; i < _items.Count; i++)
            {
                T item = _items[i];
                if (item == null) continue;
                if (predicate != null && !predicate(item)) continue;

                // Здесь учитывается и высота Y. Границу отсекаем только по строгому превышению, поэтому
                // равный по дальности кандидат заменяет предыдущего.
                float sqr = (item.transform.position - position).sqrMagnitude;
                if (sqr > bestSqr) continue;

                bestSqr = sqr;
                nearest = item;
            }

            return nearest;
        }
    }
}
