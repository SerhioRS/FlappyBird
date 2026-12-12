using Game.Core.Pooling;
using UnityEngine;

namespace Game.Blood
{
    /// <summary>
    /// Одна временная отметка на поверхности. Объект переиспользуется: при размещении спавнер передаёт ему
    /// пул и новое время жизни, после чего он сам определяет момент возврата.
    /// </summary>
    public sealed class BloodDecal : MonoBehaviour
    {
        /// <summary>Пул текущей выдачи. Пустая ссылка означает, что автоматический возврат не запланирован.</summary>
        private PrefabPool <BloodDecal> _pool;
        /// <summary>
        /// Абсолютное значение <c>Time.time</c> в секундах, начиная с которого отметка подлежит возврату.
        /// </summary>
        private float _dieAt;

        /// <summary>
        /// Назначает владельца и срок завершения текущей выдачи, не меняя положение и масштаб декали.
        /// </summary>
        /// <param name="pool">Пул, из которого спавнер получил этот компонент.</param>
        /// <param name="lifetime">Срок показа в игровых секундах, отсчитываемый с момента инициализации.</param>
        public void Init(PrefabPool<BloodDecal> pool, float lifetime)
        {
            _pool = pool;
            // Храним не остаток времени, а момент окончания в шкале Time.time. Он заново рассчитывается
            // после каждой выдачи и зависит от игрового масштаба времени.
            _dieAt = Time.time + lifetime;
        }

        /// <summary>Возвращает отметку в первый кадр, когда срок истёк и пул ещё назначен.</summary>
        private void Update ()
        {
            if (_pool == null) return;
            if (Time.time < _dieAt) return;

            Release();
        }

        /// <summary>Забывает владельца при выключении. Само выключение повторно не вызывает возврат в пул.</summary>
        private void OnDisable()
        {
            _pool = null;
        }

        /// <summary>
        /// Возвращает компонент в исходный пул и снимает возможность повторного возврата до следующего
        /// <see cref="Init"/>.
        /// </summary>
        private void Release()
        {
            // Сохраняем адресата в локальной переменной и сначала сбрасываем поле. Release выключит объект
            // и тем самым синхронно вызовет OnDisable.
            PrefabPool<BloodDecal> pool = _pool;
            _pool = null;
            pool.Release(this);
        }
    }
}