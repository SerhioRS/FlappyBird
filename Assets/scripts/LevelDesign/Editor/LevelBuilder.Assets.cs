using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Game.LevelDesign.Editor
{
    /// <summary>
    /// Создаёт и обновляет процедурные материалы арены: плоские цвета плюс несколько сгенерированных
    /// бесшовных текстур (асфальт, бетон, ржавчина) и карты нормалей к ним.
    /// </summary>
    /// <remarks>
    /// Ассеты лежат в <c>Assets/LevelDesign</c>. Повторная сборка переиспользует существующие текстуры и
    /// обновляет параметры материалов, поэтому ручные правки материала в инспекторе перезаписываются.
    /// </remarks>
    public static partial class LevelBuilder
    {
        private const string AssetRoot = "Assets/LevelDesign";
        private const string MaterialsFolder = AssetRoot + "/Materials";
        private const string TexturesFolder = AssetRoot + "/Textures";
        private const string PostFxPath = AssetRoot + "/ArenaPostFX.asset";

        /// <summary>Готовые материалы по короткому имени. Заполняется в <see cref="CreateMaterials"/>.</summary>
        private static readonly Dictionary<string, Material> Materials = new();
        private static Material _fallbackMaterial;

        private static Texture2D _asphaltAlbedo;
        private static Texture2D _asphaltNormal;
        private static Texture2D _concreteAlbedo;
        private static Texture2D _concreteNormal;
        private static Texture2D _rustAlbedo;

        private static Material Mat(string key)
        {
            return Materials.TryGetValue(key, out Material material) && material != null
                ? material
                : _fallbackMaterial;
        }

        /// <summary>Создаёт папки, текстуры и полный набор материалов арены.</summary>
        private static void CreateMaterials()
        {
            Materials.Clear();
            EnsureFolder(MaterialsFolder);
            EnsureFolder(TexturesFolder);

            _asphaltAlbedo = EnsureAsphaltTexture();
            _concreteAlbedo = EnsureConcreteTexture();
            _rustAlbedo = EnsureRustTexture();

            _fallbackMaterial = Shader.Find("Universal Render Pipeline/Lit") != null
                ? new Material(Shader.Find("Universal Render Pipeline/Lit"))
                : new Material(Shader.Find("Standard"));

            // Пол и дороги. Тайлинг задаётся на материал, а не на объект: у разных материалов своя площадь.
            Materials["Asphalt"] = CreateLit("Asphalt", new Color(0.15f, 0.16f, 0.19f), 0.18f, 0f,
                _asphaltAlbedo, _asphaltNormal, new Vector2(26f, 19f));

            Materials["Road"] = CreateLit("Road", new Color(0.10f, 0.11f, 0.13f), 0.24f, 0f,
                _asphaltAlbedo, _asphaltNormal, new Vector2(22f, 2.2f));

            Materials["RoadVertical"] = CreateLit("RoadVertical", new Color(0.10f, 0.11f, 0.13f), 0.24f, 0f,
                _asphaltAlbedo, _asphaltNormal, new Vector2(2.2f, 22f));

            Materials["Sidewalk"] = CreateLit("Sidewalk", new Color(0.40f, 0.41f, 0.44f), 0.28f, 0f,
                _concreteAlbedo, _concreteNormal, new Vector2(7f, 1.4f));

            Materials["SidewalkVertical"] = CreateLit("SidewalkVertical", new Color(0.40f, 0.41f, 0.44f), 0.28f, 0f,
                _concreteAlbedo, _concreteNormal, new Vector2(1.4f, 7f));

            // Здания и стены.
            Materials["Concrete"] = CreateLit("Concrete", new Color(0.47f, 0.48f, 0.51f), 0.20f, 0f,
                _concreteAlbedo, _concreteNormal, new Vector2(2f, 2f));

            Materials["ConcreteB"] = CreateLit("ConcreteB", new Color(0.35f, 0.37f, 0.41f), 0.22f, 0f,
                _concreteAlbedo, _concreteNormal, new Vector2(2f, 2f));

            Materials["ConcreteDark"] = CreateLit("ConcreteDark", new Color(0.20f, 0.22f, 0.25f), 0.16f, 0f,
                _concreteAlbedo, _concreteNormal, new Vector2(2f, 2f));

            Materials["Brick"] = CreateLit("Brick", new Color(0.42f, 0.27f, 0.23f), 0.30f, 0f,
                _concreteAlbedo, _concreteNormal, new Vector2(2.4f, 2.4f));

            Materials["Warehouse"] = CreateLit("Warehouse", new Color(0.33f, 0.36f, 0.34f), 0.24f, 0.1f,
                _concreteAlbedo, _concreteNormal, new Vector2(3f, 2f));

            Materials["MetalRust"] = CreateLit("MetalRust", new Color(0.46f, 0.29f, 0.18f), 0.38f, 0.45f,
                _rustAlbedo, null, new Vector2(2f, 1.4f));

            Materials["Metal"] = CreateLit("Metal", new Color(0.25f, 0.27f, 0.30f), 0.58f, 0.65f);
            Materials["MetalDark"] = CreateLit("MetalDark", new Color(0.11f, 0.12f, 0.14f), 0.45f, 0.55f);
            Materials["Wood"] = CreateLit("Wood", new Color(0.33f, 0.24f, 0.16f), 0.12f, 0f);
            Materials["Sandbag"] = CreateLit("Sandbag", new Color(0.43f, 0.38f, 0.27f), 0.06f, 0f);

            // Светящиеся поверхности. Значения HDR выше единицы, поэтому Bloom подхватывает их.
            Materials["WindowWarm"] = CreateLit("WindowWarm", new Color(0.95f, 0.78f, 0.52f), 0.40f, 0f, null, null,
                Vector2.one, 1f, new Color(1.65f, 0.82f, 0.30f));

            Materials["WindowCyan"] = CreateLit("WindowCyan", new Color(0.45f, 0.85f, 0.95f), 0.40f, 0f, null, null,
                Vector2.one, 1f, new Color(0.25f, 1.25f, 1.65f));

            Materials["WindowDark"] = CreateLit("WindowDark", new Color(0.055f, 0.065f, 0.08f), 0.82f, 0.35f);

            Materials["NeonCyan"] = CreateUnlit("NeonCyan", new Color(0.35f, 1.55f, 1.95f));
            Materials["NeonMagenta"] = CreateUnlit("NeonMagenta", new Color(1.75f, 0.22f, 0.95f));
            Materials["NeonRed"] = CreateUnlit("NeonRed", new Color(1.85f, 0.14f, 0.08f));
            Materials["NeonGreen"] = CreateUnlit("NeonGreen", new Color(0.45f, 1.65f, 0.55f));

            Materials["Glass"] = CreateLit("Glass", new Color(0.065f, 0.10f, 0.13f), 0.92f, 0.40f);
            Materials["Puddle"] = CreateLit("Puddle", new Color(0.045f, 0.065f, 0.09f), 0.96f, 0.20f);
            Materials["Blood"] = CreateLit("Blood", new Color(0.18f, 0.025f, 0.025f), 0.88f, 0.05f);

            Materials["PaintWhite"] = CreateLit("PaintWhite", new Color(0.74f, 0.75f, 0.71f), 0.45f, 0f);
            Materials["PaintYellow"] = CreateLit("PaintYellow", new Color(0.82f, 0.62f, 0.12f), 0.40f, 0f);
            Materials["PaintRed"] = CreateLit("PaintRed", new Color(0.56f, 0.12f, 0.10f), 0.38f, 0f);
            Materials["Tire"] = CreateLit("Tire", new Color(0.055f, 0.055f, 0.065f), 0.22f, 0f);

            Materials["CarRed"] = CreateLit("CarRed", new Color(0.42f, 0.10f, 0.10f), 0.68f, 0.35f);
            Materials["CarBlue"] = CreateLit("CarBlue", new Color(0.12f, 0.21f, 0.34f), 0.68f, 0.35f);
            Materials["CarOlive"] = CreateLit("CarOlive", new Color(0.22f, 0.25f, 0.16f), 0.55f, 0.25f);
            Materials["CarYellow"] = CreateLit("CarYellow", new Color(0.58f, 0.44f, 0.11f), 0.62f, 0.30f);
            Materials["CarRust"] = CreateLit("CarRust", new Color(0.31f, 0.19f, 0.11f), 0.30f, 0.20f,
                _rustAlbedo, null, new Vector2(2f, 2f));

            Materials["Dirt"] = CreateLit("Dirt", new Color(0.21f, 0.18f, 0.13f), 0.05f, 0f);
            Materials["GrassDead"] = CreateLit("GrassDead", new Color(0.17f, 0.19f, 0.11f), 0.02f, 0f);
            Materials["CanvasGreen"] = CreateLit("CanvasGreen", new Color(0.20f, 0.27f, 0.18f), 0.05f, 0f);
            Materials["CanvasBrown"] = CreateLit("CanvasBrown", new Color(0.27f, 0.24f, 0.17f), 0.05f, 0f);

            AssetDatabase.SaveAssets();
        }

        /// <summary>Создаёт или обновляет <c>.mat</c>-ассет с параметрами URP Lit.</summary>
        private static Material CreateLit(
            string name,
            Color color,
            float smoothness,
            float metallic,
            Texture2D albedo = null,
            Texture2D normal = null,
            Vector2 tiling = default,
            float bumpScale = 1f,
            Color? emission = null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            string path = MaterialsFolder + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = shader;
            }

            if (tiling == default) tiling = Vector2.one;

            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);

            if (albedo != null)
            {
                material.SetTexture("_BaseMap", albedo);
                material.SetTextureScale("_BaseMap", tiling);
            }

            if (normal != null)
            {
                material.EnableKeyword("_NORMALMAP");
                material.SetTexture("_BumpMap", normal);
                material.SetTextureScale("_BumpMap", tiling);
                material.SetFloat("_BumpScale", bumpScale);
            }
            else
            {
                material.DisableKeyword("_NORMALMAP");
            }

            if (emission.HasValue)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission.Value);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else
            {
                material.DisableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", Color.black);
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Создаёт материал URP Unlit для неоновых вывесок и маркеров.</summary>
        private static Material CreateUnlit(string name, Color hdrColor)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Color");

            string path = MaterialsFolder + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = shader;
            }

            material.SetColor("_BaseColor", hdrColor);
            material.SetColor("_Color", hdrColor);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Создаёт вложенные папки проекта, если их ещё нет.</summary>
        private static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string current = parts[0];

            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        #region Процедурные текстуры

        private static string TexturePath(string fileName) => TexturesFolder + "/" + fileName + ".png";

        /// <summary>Сохраняет сгенерированную текстуру в PNG и настраивает импортёр.</summary>
        private static void SaveTexture(string fileName, Texture2D texture, bool normalMap)
        {
            if (texture == null) return;

            string path = TexturePath(fileName);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;

            importer.textureType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !normalMap;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = 512;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
        }

        private static Texture2D EnsureAsphaltTexture()
        {
            string albedoPath = TexturePath("Asphalt_Albedo");
            string normalPath = TexturePath("Asphalt_Normal");

            if (!File.Exists(albedoPath) || !File.Exists(normalPath))
            {
                Texture2D albedo = GenerateAsphalt(512);
                Texture2D normal = MakeNormal(albedo, 1.15f);
                SaveTexture("Asphalt_Albedo", albedo, false);
                SaveTexture("Asphalt_Normal", normal, true);
            }

            _asphaltNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
        }

        private static Texture2D EnsureConcreteTexture()
        {
            string albedoPath = TexturePath("Concrete_Albedo");
            string normalPath = TexturePath("Concrete_Normal");

            if (!File.Exists(albedoPath) || !File.Exists(normalPath))
            {
                Texture2D albedo = GenerateConcrete(512);
                Texture2D normal = MakeNormal(albedo, 0.65f);
                SaveTexture("Concrete_Albedo", albedo, false);
                SaveTexture("Concrete_Normal", normal, true);
            }

            _concreteNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
        }

        private static Texture2D EnsureRustTexture()
        {
            string path = TexturePath("Rust_Albedo");
            if (!File.Exists(path)) SaveTexture("Rust_Albedo", GenerateRust(256), false);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Тёмный асфальт с зерном, светлыми камешками и сетью трещин.</summary>
        private static Texture2D GenerateAsphalt(int size)
        {
            var random = new System.Random(4111);
            var pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float grain = Mathf.PerlinNoise(x * 0.14f + 13.7f, y * 0.14f + 4.3f);
                    float large = Mathf.PerlinNoise(x * 0.018f + 2.1f, y * 0.018f + 9.6f);
                    float value = 0.115f + grain * 0.055f + (large - 0.5f) * 0.035f;

                    if (random.NextDouble() < 0.020) value += (float)random.NextDouble() * 0.10f;

                    pixels[y * size + x] = new Color(value * 0.90f, value * 0.94f, value * 1.08f, 1f);
                }
            }

            // Трещины рисуются короткими ломаными линиями, чтобы плитка не выглядела однородной.
            for (int crack = 0; crack < 6; crack++)
            {
                float px = random.Next(size);
                float py = random.Next(size);
                float angle = (float)random.NextDouble() * Mathf.PI * 2f;

                for (int segment = 0; segment < 18; segment++)
                {
                    angle += ((float)random.NextDouble() - 0.5f) * 1.4f;
                    int steps = random.Next(8, 22);

                    for (int step = 0; step < steps; step++)
                    {
                        px += Mathf.Cos(angle);
                        py += Mathf.Sin(angle);

                        int ix = ((int)px % size + size) % size;
                        int iy = ((int)py % size + size) % size;
                        float crackValue = 0.055f + (float)random.NextDouble() * 0.02f;
                        pixels[iy * size + ix] = new Color(crackValue, crackValue, crackValue * 1.05f, 1f);

                        if (random.NextDouble() < 0.30)
                        {
                            int nx = ((ix + 1) % size);
                            pixels[iy * size + nx] = new Color(crackValue, crackValue, crackValue, 1f);
                        }
                    }
                }
            }

            return BuildTexture(size, pixels);
        }

        /// <summary>Серый бетон с пятнами, подтёками и мелкими сколами.</summary>
        private static Texture2D GenerateConcrete(int size)
        {
            var random = new System.Random(7331);
            var pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float fine = Mathf.PerlinNoise(x * 0.08f + 21.3f, y * 0.08f + 6.4f);
                    float blotch = Mathf.PerlinNoise(x * 0.015f + 5.7f, y * 0.015f + 31.9f);
                    float streak = Mathf.PerlinNoise(x * 0.55f, y * 0.006f + 2.2f);

                    float value = 0.39f + fine * 0.09f + (blotch - 0.5f) * 0.16f;
                    value -= Mathf.Max(0f, streak - 0.58f) * 0.36f;

                    if (random.NextDouble() < 0.012) value -= 0.08f;

                    pixels[y * size + x] = new Color(value, value * 0.99f, value * 0.98f, 1f);
                }
            }

            return BuildTexture(size, pixels);
        }

        /// <summary>Ржавый металл: оранжевые и бурые пятна поверх тёмной основы.</summary>
        private static Texture2D GenerateRust(int size)
        {
            var random = new System.Random(9091);
            var pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n1 = Mathf.PerlinNoise(x * 0.09f + 3.3f, y * 0.09f + 17.7f);
                    float n2 = Mathf.PerlinNoise(x * 0.03f + 8.8f, y * 0.03f + 1.9f);

                    float rust = Mathf.Clamp01(n1 * 0.6f + n2 * 0.5f);

                    Color dark = new Color(0.16f, 0.14f, 0.12f);
                    Color rustColor = new Color(0.50f, 0.28f, 0.14f);
                    Color color = Color.Lerp(dark, rustColor, rust);

                    if (random.NextDouble() < 0.05)
                        color *= 0.75f;

                    pixels[y * size + x] = color;
                }
            }

            return BuildTexture(size, pixels);
        }

        private static Texture2D BuildTexture(int size, Color[] pixels)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        /// <summary>Строит тангенциальную карту нормалей по яркости исходной текстуры.</summary>
        private static Texture2D MakeNormal(Texture2D source, float strength)
        {
            if (source == null) return null;

            int width = source.width;
            int height = source.height;
            Color[] sourcePixels = source.GetPixels();
            var result = new Color[width * height];

            float Lum(int x, int y)
            {
                int wrappedX = (x + width) % width;
                int wrappedY = (y + height) % height;
                Color c = sourcePixels[wrappedY * width + wrappedX];
                return c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;
            }

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float left = Lum(x - 1, y);
                    float right = Lum(x + 1, y);
                    float bottom = Lum(x, y - 1);
                    float top = Lum(x, y + 1);

                    Vector3 normal = new Vector3(-(right - left) * strength, -(top - bottom) * strength, 1f)
                        .normalized;

                    result[y * width + x] = new Color(
                        normal.x * 0.5f + 0.5f,
                        normal.y * 0.5f + 0.5f,
                        normal.z * 0.5f + 0.5f,
                        1f);
                }
            }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true);
            texture.SetPixels(result);
            texture.Apply();
            return texture;
        }

        #endregion
    }
}
