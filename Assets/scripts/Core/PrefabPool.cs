using UnityEngine;
using UnityEngine.Pool;

namespace Game.Core
{
    public sealed class PrefabPool<T> where T : MonoBehaviour
    {
        private readonly ObjectPool<T> _pool;

        public PrefabPool(T prefab, Transform parent, int capacity = 16, int maxSize = 256)
        {
            _pool = new ObjectPool<T>(
                createFunc: () => Object.Instantiate(prefab, parent),
                actionOnGet: item => item.gameObject.SetActive(true),
                actionOnRelease: item => item.gameObject.SetActive(false),
                actionOnDestroy: item => Object.Destroy(item.gameObject),
                collectionCheck: false,
                defaultCapacity: capacity,
                maxSize: maxSize
            );
        }

        public T Get() => _pool.Get();
        public void Release(T item) => _pool.Release(item);
    }
}