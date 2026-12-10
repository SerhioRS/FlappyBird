using Game.Core.Pooling;
using UnityEngine;

namespace Game.Blood
{
    public sealed class BloodDecal : MonoBehaviour
    {
        private PrefabPool <BloodDecal> _pool;
        private float _dieAt;

        public void Init(PrefabPool<BloodDecal> pool, float lifetime)
        {
            _pool = pool;
            _dieAt = Time.time + lifetime;
        }

        private void Update ()
        {
            if (_pool == null) return;
            if (Time.time < _dieAt) return;

            Release();
        }

        private void OnDisable()
        {
            _pool = null;
        }

        private void Release()
        {
            PrefabPool<BloodDecal> pool = _pool;
            _pool = null;
            pool.Release(this);
        }
    }
}