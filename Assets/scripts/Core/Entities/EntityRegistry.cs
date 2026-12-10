using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Core.Entities
{
    /// <summary>
    /// Реестр живых сущностей одного типа.
    /// Заменяет рантайм-поиск компонентов: у каждой системы есть готовый список,
    /// а «кто это» определяется по GameObject и его родителям.
    /// </summary>
    public sealed class EntityRegistry<T> where T : Component
    {
        private readonly List<T> _items = new();
        private readonly Dictionary<GameObject, T> _byObject = new();

        public IReadOnlyList<T> Items => _items;
        public int Count => _items.Count;

        public bool Add(T item)
        {
            if (item == null) return false;

            GameObject key = item.gameObject;
            if (_byObject.ContainsKey(key)) return false;

            _byObject.Add(key, item);
            _items.Add(item);
            return true;
        }

        public bool Remove(T item)
        {
            if (item == null) return false;
            if (!_byObject.Remove(item.gameObject)) return false;

            _items.Remove(item);
            return true;
        }

        public void Clear()
        {
            _byObject.Clear();
            _items.Clear();
        }

        public bool Contains(T item) => item != null && _byObject.ContainsKey(item.gameObject);

        /// <summary>
        /// Ищет владельца по объекту или любому его родителю.
        /// Нужно, когда событие приходит из дочернего коллайдера.
        /// </summary>
        public bool TryGetOwner(GameObject source, out T item)
        {
            item = null;
            if (source == null) return false;

            for (Transform current = source.transform; current != null; current = current.parent)
            {
                if (_byObject.TryGetValue(current.gameObject, out item)) return true;
            }

            return false;
        }

        public T FindNearest(Vector3 position, float maxRadius, Predicate<T> predicate = null)
        {
            float bestSqr = maxRadius > 0f ? maxRadius * maxRadius : float.MaxValue;
            T nearest = null;

            for (int i = 0; i < _items.Count; i++)
            {
                T item = _items[i];
                if (item == null) continue;
                if (predicate != null && !predicate(item)) continue;

                float sqr = (item.transform.position - position).sqrMagnitude;
                if (sqr > bestSqr) continue;

                bestSqr = sqr;
                nearest = item;
            }

            return nearest;
        }
    }
}
