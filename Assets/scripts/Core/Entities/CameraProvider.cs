using UnityEngine;

namespace Game.Core.Entities
{
    /// <summary>
    /// Предоставляет общую камеру сцены. Кэш заполняется при первом успешном обращении, а не в конструкторе,
    /// поэтому поиск можно повторить, если камеры ещё нет.
    /// </summary>
    public sealed class CameraProvider : ICameraProvider
    {
        /// <summary>
        /// Последняя найденная камера. Уничтоженная ссылка сравнивается с <c>null</c> по правилам Unity.
        /// </summary>
        private Camera _camera;

        /// <summary>
        /// Кэшированная главная камера или результат поиска активной камеры с тегом <c>MainCamera</c>.
        /// </summary>
        public Camera Camera
        {
            get
            {
                // Пока ссылка жива, смена тега у другой камеры сама по себе не переключит потребителей.
                // Если поиск ничего не дал, следующий запрос повторит его.
                if (_camera == null) _camera = Camera.main;
                return _camera;
            }
        }

        /// <summary>
        /// Трансформ той же камеры для сопровождения и ориентации объектов либо <c>null</c>, если камера не
        /// найдена.
        /// </summary>
        public Transform Transform => Camera != null ? Camera.transform : null;
    }
}
