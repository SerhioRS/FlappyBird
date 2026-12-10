using UnityEngine;
using UnityEngine.Pool;

namespace Game.Core.Pooling
{
    /// <summary>
    /// Пул префабов. Единственная ответственность — выдавать и принимать объекты;
    /// вся дополнительная логика передаётся колбэками снаружи.
    /// </summary>
    public sealed class PrefabPool<T> where T : Component
    {
        private readonly ObjectPool<T> _pool;

        public PrefabPool(
            T prefab,
            Transform parent = null,
            int capacity = 16,
            int maxSize = 256,
            System.Action<T> onGet = null,
            System.Action<T> onRelease = null)
        {
            _pool = new ObjectPool<T>(
                createFunc: () => Object.Instantiate(prefab, parent),
                actionOnGet: item =>
                {
                    item.gameObject.SetActive(true);
                    onGet?.Invoke(item);
                },
                actionOnRelease: item =>
                {
                    onRelease?.Invoke(item);
                    item.gameObject.SetActive(false);
                },
                actionOnDestroy: item => Object.Destroy(item.gameObject),
                collectionCheck: false,
                defaultCapacity: Mathf.Max(capacity, 1),
                maxSize: Mathf.Max(maxSize, capacity)
            );
        }

        public T Get() => _pool.Get();

        public void Release(T item)
        {
            if (item == null) return;
            _pool.Release(item);
        }
    }
}
