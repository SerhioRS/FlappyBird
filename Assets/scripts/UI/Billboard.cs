using Game.Core.Entities;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Разворачивает объект к камере. Камера берётся из провайдера, а не через Camera.main.
    /// </summary>
    public sealed class Billboard : MonoBehaviour
    {
        private ICameraProvider _cameraProvider;

        public void Compose(ICameraProvider cameraProvider) => _cameraProvider = cameraProvider;

        private void LateUpdate()
        {
            Transform cameraTransform = _cameraProvider?.Transform;
            if (cameraTransform == null) return;

            transform.forward = cameraTransform.forward;
        }
    }
}
