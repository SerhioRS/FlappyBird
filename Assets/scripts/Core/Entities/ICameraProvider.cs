using UnityEngine;

namespace Game.Core.Entities
{
    /// <summary>
    /// Доступ к камере без повторных обращений к Camera.main.
    /// </summary>
    public interface ICameraProvider
    {
        Camera Camera { get; }
        Transform Transform { get; }
    }
}
