using Game.Core;
using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>Draws the HUD and sends restart intent through the event bus.</summary>
    public sealed class GameHud : MonoBehaviour
    {
        private GameEvents _events;
        private GameSnapshot _snapshot;
        private GUIStyle _labelStyle;
        private GUIStyle _panelStyle;
        private GUIStyle _buttonStyle;
        private bool _initialized;

        public void Initialize(GameEvents events, GameSnapshot snapshot)
        {
            Unsubscribe();
            _events = events;
            _snapshot = snapshot;
            _events.SnapshotChanged += OnSnapshotChanged;
            _initialized = true;
        }

        private void CreateStyles()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            _panelStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 24,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(24, 24, 24, 24)
            };
            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 22,
                fontStyle = FontStyle.Bold
            };

            if (font == null) return;
            _labelStyle.font = font;
            _panelStyle.font = font;
            _buttonStyle.font = font;
            _labelStyle.normal.textColor = Color.white;
            _panelStyle.normal.textColor = Color.white;
        }

        private void OnSnapshotChanged(GameSnapshot snapshot) => _snapshot = snapshot;

        private void OnGUI()
        {
            if (!_initialized) return;
            if (_labelStyle == null) CreateStyles();

            const float margin = 24f;
            GUI.Box(new Rect(margin - 10f, margin - 10f, 610f, 104f), GUIContent.none, _panelStyle);
            GUI.Label(new Rect(margin, margin, 580f, 30f),
                $"Юниты: {_snapshot.Units}    Враги уничтожено: {_snapshot.Kills}", _labelStyle);
            GUI.Label(new Rect(margin, margin + 34f, 580f, 30f),
                $"До победы: {Mathf.CeilToInt(_snapshot.Remaining)} с", _labelStyle);
            GUI.Label(new Rect(margin, margin + 68f, 580f, 24f),
                "A / D или ← / → — движение    R — рестарт", _labelStyle);

            if (_snapshot.State == GameState.Running) return;

            float width = 460f;
            float height = 190f;
            Rect panel = new(
                (Screen.width - width) * 0.5f,
                (Screen.height - height) * 0.5f,
                width,
                height);

            GUI.Box(panel, GetResultText(), _panelStyle);
            Rect button = new(panel.x + 70f, panel.y + 112f, panel.width - 140f, 48f);
            if (GUI.Button(button, "ИГРАТЬ СНОВА", _buttonStyle))
                _events.RequestStart();
        }

        private string GetResultText() => _snapshot.State switch
        {
            GameState.Won => "ПОБЕДА!\nВы продержались до конца раунда",
            GameState.Lost => "ПОРАЖЕНИЕ\nВаша армия уничтожена",
            _ => string.Empty
        };

        private void OnDestroy() => Unsubscribe();

        private void Unsubscribe()
        {
            if (_events == null) return;
            _events.SnapshotChanged -= OnSnapshotChanged;
        }
    }
}
