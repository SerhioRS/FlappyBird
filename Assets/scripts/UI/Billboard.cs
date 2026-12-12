using Game.Core.Entities;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Выравнивает направление мирового объекта по направлению камеры. Не выполняет проекцию UI Toolkit:
    /// положение элемента в сцене остаётся прежним.
    /// </summary>
    public sealed class Billboard : MonoBehaviour
    {
        /// <summary>Источник ориентации камеры, переданный владельцем представления.</summary>
        private ICameraProvider _cameraProvider;

        /// <summary>Подключает провайдер камеры без собственного поиска по сцене.</summary>
        /// <param name="cameraProvider">Провайдер активной камеры. Без него поворот не обновляется.</param>
        public void Compose(ICameraProvider cameraProvider) => _cameraProvider = cameraProvider;

        /// <summary>
        /// После обычных обновлений выравнивает ось вперёд с направлением взгляда доступной камеры.
        /// </summary>
        private void LateUpdate()
        {
            Transform cameraTransform = _cameraProvider?.Transform;
            if (cameraTransform == null) return;

            // Копируется направление, а не позиция камеры: даже сбоку от центра экрана плоскость остаётся
            // параллельной плоскости изображения.
            transform.forward = cameraTransform.forward;
        }
    }
}
