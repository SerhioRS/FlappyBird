using UnityEngine;

namespace Game.Core.Entities
{
    /// <summary>
    /// Провайдер камеры: ищет её один раз и переиспользует ссылку.
    /// </summary>
    public sealed class CameraProvider : ICameraProvider
    {
        private Camera _camera;

        public Camera Camera
        {
            get
            {
                if (_camera == null) _camera = Camera.main;
                return _camera;
            }
        }

        public Transform Transform => Camera != null ? Camera.transform : null;
    }
}
