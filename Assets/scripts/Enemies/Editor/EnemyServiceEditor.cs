using Game.Enemies;
using UnityEditor;
using UnityEngine;

namespace Game.Enemies.Editor
{
    /// <summary>
    /// Инспектор спавнера: поясняет многозонную схему, показывает расчётные значения и позволяет вручную
    /// выдать одного врага в режиме Play.
    /// </summary>
    [CustomEditor(typeof(EnemyService))]
    public sealed class EnemyServiceEditor : UnityEditor.Editor
    {
        /// <summary>Ссылка на префаб, чтобы предупредить о пустом поле до запуска сцены.</summary>
        private SerializedProperty _prefabProperty;

        /// <summary>Кэширует сериализованное поле префаба при выборе объекта.</summary>
        private void OnEnable()
        {
            _prefabProperty = serializedObject.FindProperty("_enemyPrefab");
        }

        /// <summary>Рисует подсказки, стандартные поля и блок диагностики.</summary>
        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox(
                "Каждый EnemyService — независимый спавнер. Добавляйте несколько таких компонентов на разные " +
                "объекты сцены: у каждого свои префаб, интервал, точка появления, уровень и пул. GameBootstrap " +
                "находит все активные спавнеры автоматически, вручную регистрировать их не нужно.",
                MessageType.Info);

            serializedObject.Update();
            if (_prefabProperty != null && _prefabProperty.objectReferenceValue == null)
                EditorGUILayout.HelpBox("Не назначен префаб врага — этот спавнер ничего не создаст.", MessageType.Error);
            serializedObject.ApplyModifiedProperties();

            DrawDefaultInspector();

            var service = (EnemyService)target;

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Расчёт", EditorStyles.boldLabel);

            float perSecond = service.SpawnInterval > 0f ? 1f / service.SpawnInterval : 0f;

            // Расчётные поля только для чтения: они не сериализуются и обновляются из текущих настроек.
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.FloatField(
                    new GUIContent(
                        "Врагов в секунду",
                        "Обратная величина интервала. Учитывает только темп этого спавнера, без лимита живых врагов."),
                    perSecond);

                if (Application.isPlaying)
                {
                    EditorGUILayout.IntField(
                        new GUIContent("Живых врагов", "Сколько врагов этого спавнера сейчас находится в мире."),
                        service.AliveCount);

                    EditorGUILayout.IntField(
                        new GUIContent("Текущий уровень", "Уровень, с которым появятся следующие враги этого спавнера."),
                        service.CurrentEnemyLevel);

                    EditorGUILayout.Toggle(
                        new GUIContent("Появление включено", "Накапливается ли сейчас таймер появления."),
                        service.IsSpawning);
                }
            }

            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Кнопка ручного появления доступна в режиме Play.", MessageType.None);
                return;
            }

            if (GUILayout.Button("Появить одного врага сейчас"))
                service.SpawnNow();
        }
    }
}
