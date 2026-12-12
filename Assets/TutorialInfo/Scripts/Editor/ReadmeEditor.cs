using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using System.Reflection;

/// <summary>
/// Редактор приветственного ассета <see cref="Readme"/> из шаблона Unity. Управляет его выбором при открытии
/// проекта и оформлением Inspector; в игровую сборку из папки <c>Editor</c> не включается.
/// </summary>
[CustomEditor(typeof(Readme))]
[InitializeOnLoad]
public class ReadmeEditor : Editor
{
    /// <summary>
    /// Ключ <c>SessionState</c>, предотвращающий повторный автоматический показ в одной сессии редактора.
    /// </summary>
    static string s_ShowedReadmeSessionStateName = "ReadmeEditor.showedReadme";
    
    /// <summary>Путь к материалам шаблона относительно корня проекта, не к корневому <c>README.md</c>.</summary>
    static string s_ReadmeSourceDirectory = "Assets/TutorialInfo";

    /// <summary>Отступ между блоками содержимого в единицах интерфейса редактора.</summary>
    const float k_Space = 16f;

    /// <summary>
    /// Планирует автоматический выбор приветственного ассета на отложенном вызове редактора после загрузки
    /// класса.
    /// </summary>
    static ReadmeEditor()
    {
        EditorApplication.delayCall += SelectReadmeAutomatically;
    }

    /// <summary>
    /// После подтверждения пользователя удаляет материалы шаблона, найденный приветственный ассет и их
    /// метафайлы, затем обновляет базу ресурсов Unity.
    /// </summary>
    static void RemoveTutorial()
    {
        // Диалог отделяет простое нажатие кнопки от удаления файлов. При отмене содержимое проекта не
        // меняется.
        if (EditorUtility.DisplayDialog("Remove Readme Assets",
            
            $"All contents under {s_ReadmeSourceDirectory} will be removed, are you sure you want to proceed?",
            "Proceed",
            "Cancel"))
        {
            if (Directory.Exists(s_ReadmeSourceDirectory))
            {
                FileUtil.DeleteFileOrDirectory(s_ReadmeSourceDirectory);
                FileUtil.DeleteFileOrDirectory(s_ReadmeSourceDirectory + ".meta");
            }
            else
            {
                Debug.Log($"Could not find the Readme folder at {s_ReadmeSourceDirectory}");
            }

            // Сам ассет Readme может лежать вне папки TutorialInfo. Поэтому его путь определяется отдельно
            // через базу ресурсов, а не конструируется из имени папки.
            var readmeAsset = SelectReadme();
            if (readmeAsset != null)
            {
                var path = AssetDatabase.GetAssetPath(readmeAsset);
                FileUtil.DeleteFileOrDirectory(path + ".meta");
                FileUtil.DeleteFileOrDirectory(path);
            }

            AssetDatabase.Refresh();
        }
    }

    /// <summary>
    /// При первом отложенном вызове в сессии выбирает ассет и при необходимости загружает поставляемую вместе
    /// с ним раскладку окон.
    /// </summary>
    static void SelectReadmeAutomatically()
    {
        if (!SessionState.GetBool(s_ShowedReadmeSessionStateName, false))
        {
            // Попытка выбора помечается в SessionState даже при отсутствии единственного подходящего
            // ассета. Повторная загрузка скриптов в этой сессии не повторяет её.
            var readme = SelectReadme();
            SessionState.SetBool(s_ShowedReadmeSessionStateName, true);

            // Флаг экземпляра отличается от флага сессии: он относится именно к загрузке раскладки, а не к
            // выбору ассета в Inspector.
            if (readme && !readme.loadedLayout)
            {
                LoadLayout();
                readme.loadedLayout = true;
            }
        }
    }

    /// <summary>
    /// Находит метод <c>UnityEditor.WindowLayout.LoadWindowLayout</c> через отражение и передаёт ему путь к
    /// раскладке из <c>TutorialInfo</c>.
    /// </summary>
    static void LoadLayout()
    {
        // Тип берётся из сборки редактора. Путь строится от Application.dataPath, то есть от каталога
        // Assets открытого проекта.
        var assembly = typeof(EditorApplication).Assembly;
        var windowLayoutType = assembly.GetType("UnityEditor.WindowLayout", true);
        var method = windowLayoutType.GetMethod("LoadWindowLayout", BindingFlags.Public | BindingFlags.Static);
        method.Invoke(null, new object[] { Path.Combine(Application.dataPath, "TutorialInfo/Layout.wlt"), false });
    }

    /// <summary>
    /// Находит приветственный ассет по имени и типу и делает его выбранным объектом редактора только при
    /// однозначном результате.
    /// </summary>
    /// <returns>
    /// Единственный найденный <c>Readme</c> либо <c>null</c>, если совпадений нет или их несколько.
    /// </returns>
    static Readme SelectReadme()
    {
        var ids = AssetDatabase.FindAssets("Readme t:Readme");
        if (ids.Length == 1)
        {
            // FindAssets возвращает GUID, а не готовый объект. Для изменения Selection сначала нужен путь и
            // загруженный по нему основной ассет.
            var readmeObject = AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(ids[0]));

            Selection.objects = new UnityEngine.Object[] { readmeObject };

            return (Readme)readmeObject;
        }
        else
        {
            Debug.Log("Couldn't find a readme");
            return null;
        }
    }

    /// <summary>
    /// Рисует заголовок Inspector с необязательной квадратной иконкой и заголовком выбранного ассета.
    /// </summary>
    protected override void OnHeaderGUI()
    {
        var readme = (Readme)target;
        Init();

        // Ограничиваем размер изображения шириной Inspector и верхним пределом, чтобы в строке оставалось
        // место под текст.
        var iconWidth = Mathf.Min(EditorGUIUtility.currentViewWidth / 3f - 20f, 128f);

        GUILayout.BeginHorizontal("In BigTitle");
        {
            if (readme.icon != null)
            {
                GUILayout.Space(k_Space);
                GUILayout.Label(readme.icon, GUILayout.Width(iconWidth), GUILayout.Height(iconWidth));
            }
            GUILayout.Space(k_Space);
            GUILayout.BeginVertical();
            {

                GUILayout.FlexibleSpace();
                GUILayout.Label(readme.title, TitleStyle);
                GUILayout.FlexibleSpace();
            }
            GUILayout.EndVertical();
            GUILayout.FlexibleSpace();
        }
        GUILayout.EndHorizontal();
    }

    /// <summary>
    /// Выводит непустые части разделов, открывает адрес только по нажатию ссылки и предлагает отдельное
    /// действие удаления материалов шаблона.
    /// </summary>
    public override void OnInspectorGUI()
    {
        var readme = (Readme)target;
        Init();

        // Поля одного раздела независимы: например, раздел без заголовка всё равно может содержать абзац и
        // ссылку.
        foreach (var section in readme.sections)
        {
            if (!string.IsNullOrEmpty(section.heading))
            {
                GUILayout.Label(section.heading, HeadingStyle);
            }

            if (!string.IsNullOrEmpty(section.text))
            {
                GUILayout.Label(section.text, BodyStyle);
            }

            // Подпись и адрес хранятся отдельно. Сам проход отрисовки не открывает URL: это происходит
            // только при срабатывании кнопки-ссылки.
            if (!string.IsNullOrEmpty(section.linkText))
            {
                if (LinkLabel(new GUIContent(section.linkText)))
                {
                    Application.OpenURL(section.url);
                }
            }

            GUILayout.Space(k_Space);
        }

        if (GUILayout.Button("Remove Readme Assets", ButtonStyle))
        {
            RemoveTutorial();
        }
    }

    /// <summary>Показывает, что для текущего экземпляра Inspector уже созданы собственные стили.</summary>
    bool m_Initialized;

    /// <summary>Стиль текста, с которым измеряется, подчёркивается и рисуется интерактивная ссылка.</summary>
    GUIStyle LinkStyle
    {
        get { return m_LinkStyle; }
    }

    /// <summary>Стиль ссылки без переноса и растягивания на доступную ширину.</summary>
    [SerializeField]
    GUIStyle m_LinkStyle;

    /// <summary>Стиль главного заголовка рядом с иконкой.</summary>
    GUIStyle TitleStyle
    {
        get { return m_TitleStyle; }
    }

    /// <summary>Увеличенный вариант стиля основного текста для шапки.</summary>
    [SerializeField]
    GUIStyle m_TitleStyle;

    /// <summary>Стиль названий отдельных разделов.</summary>
    GUIStyle HeadingStyle
    {
        get { return m_HeadingStyle; }
    }

    /// <summary>Полужирный вариант основного стиля для заголовка раздела.</summary>
    [SerializeField]
    GUIStyle m_HeadingStyle;

    /// <summary>Стиль обычного текста разделов с поддержкой переноса и разметки.</summary>
    GUIStyle BodyStyle
    {
        get { return m_BodyStyle; }
    }

    /// <summary>Общая основа стилей, скопированная из стандартной метки Unity.</summary>
    [SerializeField]
    GUIStyle m_BodyStyle;

    /// <summary>Стиль отдельной кнопки удаления материалов приветствия.</summary>
    GUIStyle ButtonStyle
    {
        get { return m_ButtonStyle; }
    }

    /// <summary>Полужирная копия стиля небольшой кнопки редактора.</summary>
    [SerializeField]
    GUIStyle m_ButtonStyle;

    /// <summary>
    /// Создаёт и кэширует стили один раз, независимо от того, какой из двух методов отрисовки Inspector был
    /// вызван первым.
    /// </summary>
    void Init()
    {
        if (m_Initialized)
            return;
        // Копируем встроенный стиль, не меняя глобальный EditorStyles.label. Производные стили наследуют
        // параметры этой локальной копии.
        m_BodyStyle = new GUIStyle(EditorStyles.label);
        m_BodyStyle.wordWrap = true;
        m_BodyStyle.fontSize = 14;
        m_BodyStyle.richText = true;

        m_TitleStyle = new GUIStyle(m_BodyStyle);
        m_TitleStyle.fontSize = 26;

        m_HeadingStyle = new GUIStyle(m_BodyStyle);
        m_HeadingStyle.fontStyle = FontStyle.Bold;
        m_HeadingStyle.fontSize = 18;

        m_LinkStyle = new GUIStyle(m_BodyStyle);
        m_LinkStyle.wordWrap = false;

        // Цвет ссылки выбран для контраста на обеих темах редактора. Отказ от растяжения ограничивает
        // кликабельную область шириной надписи.
        m_LinkStyle.normal.textColor = new Color(0x00 / 255f, 0x78 / 255f, 0xDA / 255f, 1f);
        m_LinkStyle.stretchWidth = false;

        m_ButtonStyle = new GUIStyle(EditorStyles.miniButton);
        m_ButtonStyle.fontStyle = FontStyle.Bold;

        m_Initialized = true;
    }

    /// <summary>Выделяет место под текст, рисует подчёркивание и обрабатывает нажатие в тех же границах.</summary>
    /// <param name="label">Содержимое интерактивной надписи.</param>
    /// <param name="options">Дополнительные ограничения автоматической раскладки.</param>
    /// <returns><c>true</c> при нажатии; адрес выбирает и открывает вызывающий метод.</returns>
    bool LinkLabel(GUIContent label, params GUILayoutOption[] options)
    {
        // Одно измерение используется для линии, курсора и кнопки. Благодаря этому область нажатия
        // совпадает с видимой ссылкой.
        var position = GUILayoutUtility.GetRect(label, LinkStyle, options);

        Handles.BeginGUI();
        Handles.color = LinkStyle.normal.textColor;
        Handles.DrawLine(new Vector3(position.xMin, position.yMax), new Vector3(position.xMax, position.yMax));
        Handles.color = Color.white;
        Handles.EndGUI();

        EditorGUIUtility.AddCursorRect(position, MouseCursor.Link);

        return GUI.Button(position, label, LinkStyle);
    }
}
