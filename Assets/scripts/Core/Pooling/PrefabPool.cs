using UnityEngine;
using UnityEngine.Pool;

namespace Game.Core.Pooling
{
    /// <summary>
    /// Обёртка над <c>ObjectPool&lt;T&gt;</c> для компонентов префаба. Управляет созданием и активностью
    /// объекта; позицию, игровые зависимости, реестр и сброс состояния обслуживает владелец.
    /// </summary>
    /// <remarks>
    /// Повторная выдача не создаёт новый компонент. Состояние полей предыдущей жизни сохраняется, пока его
    /// явно не обновит владелец или обработчик Unity.
    /// </remarks>
    /// <typeparam name="T">Компонент, по которому выдаётся и возвращается экземпляр префаба.</typeparam>
    public sealed class PrefabPool<T> where T : Component
    {
        /// <summary>
        /// Пул Unity, хранящий свободные экземпляры и вызывающий настроенные операции жизненного цикла.
        /// </summary>
        private readonly ObjectPool<T> _pool;

        /// <summary>Настраивает ленивое создание и порядок действий при выдаче, возврате и переполнении.</summary>
        /// <param name="prefab">Исходный компонент на префабе; клонируется вместе с объектом.</param>
        /// <param name="parent">Родитель новых экземпляров, <c>null</c> для корня сцены.</param>
        /// <param name="capacity">Начальная ёмкость хранилища, а не число заранее созданных экземпляров.</param>
        /// <param name="maxSize">
        /// Целевой предел числа свободных экземпляров; поднимается как минимум до
        /// <paramref name="capacity"/>.
        /// </param>
        /// <param name="onGet">Дополнительное действие после включения объекта.</param>
        /// <param name="onRelease">Очистка перед выключением объекта, пока доступны его компоненты.</param>
        public PrefabPool(
            T prefab,
            Transform parent = null,
            int capacity = 16,
            int maxSize = 256,
            System.Action<T> onGet = null,
            System.Action<T> onRelease = null)
        {
            _pool = new ObjectPool<T>(
                // Instantiate нужен только при отсутствии свободного экземпляра. Родитель задаётся при
                // создании, а не при каждом повторном получении.
                createFunc: () => Object.Instantiate(prefab, parent),
                actionOnGet: item =>
                {
                    // При повторной выдаче OnEnable может сработать прямо в SetActive, а у нового активного
                    // префаба — ещё в Instantiate. Внешняя настройка через Compose произойдёт позже.
                    item.gameObject.SetActive(true);
                    onGet?.Invoke(item);
                },
                actionOnRelease: item =>
                {
                    // Например, здесь можно отсоединить полоску HP. После этого деактивация вызовет
                    // OnDisable у активных компонентов.
                    onRelease?.Invoke(item);
                    item.gameObject.SetActive(false);
                },
                // Лимит относится к хранению возвращённых объектов, а не к числу одновременно выданных.
                // Лишний объект уничтожается целиком.
                actionOnDestroy: item => Object.Destroy(item.gameObject),
                // Проверка двойного возврата отключена. Владелец должен исключить повторный Release того же
                // экземпляра.
                collectionCheck: false,
                defaultCapacity: Mathf.Max(capacity, 1),
                maxSize: Mathf.Max(maxSize, capacity)
            );
        }

        /// <summary>Получает свободный экземпляр или клонирует префаб и выставляет <c>activeSelf</c>.</summary>
        /// <returns>
        /// Компонент после вызова обработчика выдачи. При неактивном родителе он ещё не активен в иерархии.
        /// </returns>
        public T Get() => _pool.Get();

        /// <summary>Возвращает выданный компонент, выполняет очистку и выключает соответствующий объект.</summary>
        /// <param name="item">
        /// Экземпляр из этого пула. Пустая ссылка игнорируется, повторный возврат не проверяется.
        /// </param>
        public void Release(T item)
        {
            if (item == null) return;
            _pool.Release(item);
        }
    }
}
