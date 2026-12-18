using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.LevelDesign.Editor
{
    /// <summary>
    /// Окно настройки арены: стиль, зерно, свет, камера и кнопки сборки. Дублирует пункты меню
    /// <c>Tools/Level Design</c> и показывает состав уже собранной сцены.
    /// </summary>
    public sealed class LevelDesignerWindow : EditorWindow
    {
        [SerializeField] private LevelBuildSettings _settings = new();
        [SerializeField] private bool _showHelp = true;

        private Vector2 _scroll;
        private string _lastResult = "Арена ещё не собиралась в этой сессии.";
        private int _lastObjectCount;

        /// <summary>Открывает окно дизайнера.</summary>
        [MenuItem("Tools/Level Design/Designer", false, 0)]
        public static void Open()
        {
            var window = GetWindow<LevelDesignerWindow>(false, "Level Design", true);
            window.minSize = new Vector2(360f, 420f);
            window.Show();
        }

        private void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            EditorGUILayout.LabelField("Дизайн арены", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Генератор заменяет серую заготовку сцены цельным ночным кварталом: дороги, дома, парк, " +
                "блокпост и зону появления у западных ворот. Повторная сборка безопасна — удаляется только объект Arena.",
                MessageType.Info);

            EditorGUILayout.Space(6f);

            _settings.Style = (ArenaStyle)EditorGUILayout.EnumPopup("Стиль", _settings.Style);
            _settings.Seed = EditorGUILayout.IntField(
                new GUIContent("Зерно", "Одинаковое зерно даёт одинаковую расстановку мелкого декора."),
                _settings.Seed);

            EditorGUILayout.Space(4f);
            _settings.BuildSpawnZones = EditorGUILayout.Toggle(
                new GUIContent("Зона появления", "Переносит спавнер врагов к западным воротам и задаёт темп появления."),
                _settings.BuildSpawnZones);
            _settings.TuneLighting = EditorGUILayout.Toggle(
                new GUIContent("Свет и атмосфера", "Туман, луна, профиль постобработки и общий Volume."),
                _settings.TuneLighting);
            _settings.TuneCamera = EditorGUILayout.Toggle(
                new GUIContent("Ракурс камеры", "Поднимает камеру и ставит её так, чтобы читались улицы и фасады."),
                _settings.TuneCamera);

            EditorGUILayout.Space(10f);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Построить арену", GUILayout.Height(32f)))
                {
                    Build();
                }

                if (GUILayout.Button("Удалить Arena", GUILayout.Height(32f), GUILayout.Width(130f)))
                {
                    Remove();
                }
            }

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("Состояние", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Сцена", EditorSceneManager.GetActiveScene().name);
            EditorGUILayout.LabelField("Объектов в Arena", _lastObjectCount.ToString());
            EditorGUILayout.HelpBox(_lastResult, MessageType.None);

            _showHelp = EditorGUILayout.Foldout(_showHelp, "Как играть и что смотреть", true);
            if (_showHelp)
            {
                EditorGUILayout.HelpBox(
                    "W/S двигают отряд вдоль проспекта (мировая ось X), A/D — поперёк (ось Z).\n\n" +
                    "Арена: старт на восточном блокпосту, на запад идут проспект и две поперечные улицы. " +
                    "Враги появляются из западных ворот; на восточных перекрёстках остались баррикады " +
                    "и аварийный свет. Парк и дворы — тихие карманы, машины и мешки с песком — укрытия.\n\n" +
                    "Сборка сохраняет сцену и создаёт ассеты в Assets/LevelDesign.",
                    MessageType.None);
            }

            EditorGUILayout.EndScrollView();
        }

        private void Build()
        {
            bool built = LevelBuilder.BuildInteractive(_settings);

            if (built)
            {
                _lastObjectCount = CountArenaObjects();
                _lastResult = $"Готово. Seed {_settings.Seed}, объектов в Arena: {_lastObjectCount}.";
            }
            else
            {
                _lastResult = "Сборка отменена или завершилась ошибкой. Подробности в консоли.";
            }

            Repaint();
        }

        private void Remove()
        {
            if (!EditorUtility.DisplayDialog(
                    "Level Design",
                    "Удалить объект Arena? Материалы, текстуры и профиль постобработки останутся в проекте.",
                    "Удалить",
                    "Отмена"))
            {
                return;
            }

            LevelBuilder.RemoveGeneratedArena();
            _lastObjectCount = 0;
            _lastResult = "Объект Arena удалён. Старую серую геометрию можно вернуть только из истории сцены.";
        }

        private static int CountArenaObjects()
        {
            GameObject root = GameObject.Find(LevelBuilder.RootName);
            return root == null ? 0 : root.GetComponentsInChildren<Transform>(true).Length - 1;
        }
    }
}
