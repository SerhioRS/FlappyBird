using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Рисует центральное перекрестие в режиме прицеливания. Не зависит от UI Toolkit и остаётся видимым поверх
    /// сцены, пока правая кнопка мыши удерживается.
    /// </summary>
    public sealed class AimReticle : MonoBehaviour
    {
        /// <summary>Показывать ли перекрестие в текущем кадре.</summary>
        private bool _visible;

        /// <summary>Включает или скрывает перекрестие без уничтожения объекта.</summary>
        public void SetVisible(bool visible) => _visible = visible;

        /// <summary>Рисует четыре луча и центральную точку с тёмной обводкой для читаемости на любом фоне.</summary>
        private void OnGUI()
        {
            if (!_visible || Event.current.type != EventType.Repaint) return;

            float scale = Mathf.Max(1f, Screen.height / 1080f);
            float centerX = Screen.width * 0.5f;
            float centerY = Screen.height * 0.5f;
            float gap = 7f * scale;
            float length = 12f * scale;
            float thickness = 2f * scale;

            Color previous = GUI.color;
            DrawCross(centerX + scale, centerY + scale, gap, length, thickness,
                new Color(0f, 0f, 0f, 0.7f));
            DrawCross(centerX, centerY, gap, length, thickness, Color.white);
            GUI.color = previous;
        }

        /// <summary>Рисует один крест заданного размера и цвета.</summary>
        private static void DrawCross(float centerX, float centerY, float gap, float length, float thickness,
            Color color)
        {
            GUI.color = color;
            float half = thickness * 0.5f;

            GUI.DrawTexture(new Rect(centerX - half, centerY - gap - length, thickness, length),
                Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(centerX - half, centerY + gap, thickness, length),
                Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(centerX - gap - length, centerY - half, length, thickness),
                Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(centerX + gap, centerY - half, length, thickness),
                Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(centerX - half, centerY - half, thickness, thickness),
                Texture2D.whiteTexture);
        }
    }
}
