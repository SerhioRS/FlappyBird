using System;
using UnityEngine;

/// <summary>
/// Данные стандартной приветственной страницы шаблона Unity. <c>ReadmeEditor</c> использует этот ассет для
/// отрисовки Inspector; к документации <c>README.md</c> в корне и к игровому циклу он не относится.
/// </summary>
public class Readme : ScriptableObject
{
    /// <summary>Необязательное изображение рядом с заголовком в Inspector.</summary>
    public Texture2D icon;
    /// <summary>Заголовок приветственной страницы, отображаемый крупным шрифтом.</summary>
    public string title;

    /// <summary>Разделы в порядке вывода. Для каждого показываются только заполненные части.</summary>
    public Section[] sections;
    /// <summary>Признак уже загруженной раскладки редактора. Не является сохранением прогресса игрока.</summary>
    public bool loadedLayout;

    /// <summary>
    /// Сериализуемое содержимое одного раздела приветственного ассета.
    /// </summary>
    [Serializable]
    public class Section
    {
        /// <summary>
        /// Заголовок (<c>heading</c>), описание (<c>text</c>), подпись ссылки (<c>linkText</c>) и открываемый
        /// при нажатии адрес (<c>url</c>).
        /// </summary>
        public string heading, text, linkText, url;
    }
}
