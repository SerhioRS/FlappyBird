using System;
using System.Collections.Generic;
using System.Linq;
using Game.Bootstrap;
using Game.Enemies;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Game.LevelDesign.Editor
{
    /// <summary>Стиль оформления арены. Пока реализован один цельный сеттинг, но поле оставлено для развития.</summary>
    public enum ArenaStyle
    {
        /// <summary>Ночной разрушенный город: асфальт, бетон, ржавчина, тёплые фонари.</summary>
        RuinedCity
    }

    /// <summary>Параметры одной генерации арены.</summary>
    [Serializable]
    public sealed class LevelBuildSettings
    {
        /// <summary>Художественный стиль площадки.</summary>
        public ArenaStyle Style = ArenaStyle.RuinedCity;

        /// <summary>Зерно генератора. Одинаковый seed даёт одинаковую расстановку мелочи.</summary>
        public int Seed = 20260415;

        /// <summary>Настраивать ли существующий спавнер врагов: позицию у западных ворот и темп появления.</summary>
        public bool BuildSpawnZones = true;

        /// <summary>Настраивать ли туман, луну и постобработку.</summary>
        public bool TuneLighting = true;

        /// <summary>Переставлять ли камеру в более выгодный для арены ракурс.</summary>
        public bool TuneCamera = true;
    }

    /// <summary>
    /// Строит в открытой сцене цельную арену для отряда: покрытие, дороги, кварталы, укрытия, свет и
    /// атмосферу. Генератор работает в редакторе, результат сохраняется обычными объектами сцены и
    /// дальше правится вручную как обычный level design.
    /// </summary>
    /// <remarks>
    /// Повторный запуск удаляет предыдущий корень <c>Arena</c> и старую серую заготовку сцены
    /// (<c>Cube</c>, <c>road</c>, <c>default</c>), но не трогает сервисы, игрока и UI. Материалы и
    /// постобработка переиспользуются из <c>Assets/LevelDesign</c>.
    /// </remarks>
    public static partial class LevelBuilder
    {
        /// <summary>Сцена, с которой работает инструмент.</summary>
        public const string ScenePath = "Assets/Scenes/SampleScene.unity";

        /// <summary>Имя корневого объекта, который полностью принадлежит генератору.</summary>
        public const string RootName = "Arena";

        /// <summary>Отдельный корень для проходимой лестницы; удаляется и создаётся вместе с ареной.</summary>
        public const string LadderRootName = "Ladder - Training Platform";

        // Границы игровой площадки. Стены стоят сразу за ними.
        private const float MinX = -80f;
        private const float MaxX = 77f;
        private const float MinZ = -46f;
        private const float MaxZ = 65f;

        private static readonly Vector3 PlayerSpawn = new Vector3(54f, 1.2f, 2f);
        private static readonly Vector3 LadderPosition = new Vector3(20f, 0f, -20f);

        private static readonly Vector3[] SpawnZonePositions =
        {
            new Vector3(-73f, 0.3f, 2f),
            new Vector3(34f, 0.3f, 58f),
            new Vector3(34f, 0.3f, -41f)
        };

        private static readonly string[] SpawnZoneNames =
        {
            "ArenaSpawn_West",
            "ArenaSpawn_North",
            "ArenaSpawn_South"
        };

        private static Transform _root;
        private static Transform _groundGroup;
        private static Transform _buildingGroup;
        private static Transform _propsGroup;
        private static Transform _perimeterGroup;
        private static Transform _lightGroup;

        private static System.Random _rng;
        private static readonly List<Vector3> Reserved = new();
        private static int _objectCount;

        /// <summary>Пункт меню: перестроить арену в текущей или в <c>SampleScene</c>.</summary>
        [MenuItem("Tools/Level Design/Build Arena %#l", false, 10)]
        public static void BuildFromMenu()
        {
            BuildInteractive(new LevelBuildSettings());
        }

        /// <summary>Сборка из окна дизайнера: открывает нужную сцену и сохраняет результат.</summary>
        public static bool BuildInteractive(LevelBuildSettings settings)
        {
            if (!EnsureSceneForAuthoring()) return false;
            return Build(settings, true);
        }

        /// <summary>Пункт меню: удалить только сгенерированную часть уровня.</summary>
        [MenuItem("Tools/Level Design/Remove Generated Arena", false, 30)]
        public static void RemoveFromMenu()
        {
            if (!EditorUtility.DisplayDialog(
                    "Level Design",
                    "Удалить объект Arena и вернуть серую заготовку? Материалы и текстуры останутся в проекте.",
                    "Удалить",
                    "Отмена"))
            {
                return;
            }

            RemoveGeneratedArena();
        }

        /// <summary>Удаляет только корень <c>Arena</c>, не трогая сервисы, игрока и интерфейс.</summary>
        public static void RemoveGeneratedArena()
        {
            RemoveGeneratedRoot();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        /// <summary>Точка входа для запуска из командной строки: Unity -batchmode -executeMethod.</summary>
        public static void BatchBuild()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Build(new LevelBuildSettings(), true);
        }

        /// <summary>Полная перестройка арены. Возвращает <c>false</c>, если сцена не была сохранена.</summary>
        public static bool Build(LevelBuildSettings settings, bool saveScene)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));

            _rng = new System.Random(settings.Seed);
            Reserved.Clear();
            _objectCount = 0;

            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid())
            {
                Debug.LogError("[LevelDesign] Нет открытой сцены для построения арены.");
                return false;
            }

            try
            {
                RemoveGeneratedRoot();
                RemoveLegacyLevelGeometry();

                CreateMaterials();

                _root = new GameObject(RootName).transform;
                _groundGroup = CreateGroup("Ground", _root);
                _perimeterGroup = CreateGroup("Perimeter", _root);
                _buildingGroup = CreateGroup("Buildings", _root);
                _propsGroup = CreateGroup("Props", _root);
                _lightGroup = CreateGroup("Lights", _root);

                if (settings.TuneLighting) SetupAtmosphere();
                if (settings.TuneCamera) SetupCamera();
                PrepareGameplayObjects(settings.BuildSpawnZones);

                BuildGround();
                BuildRoadNetwork();
                BuildPlaza();
                BuildPark();
                BuildBuildings();
                BuildPerimeter();
                BuildTraversalCourse();
                BuildProps();
                BuildSpawnZoneDressing(settings.BuildSpawnZones);

                EditorSceneManager.MarkSceneDirty(scene);
                if (saveScene) EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets();

                Debug.Log($"[LevelDesign] Арена построена: {_objectCount} объектов, seed {settings.Seed}.");
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return false;
            }
        }

        /// <summary>Удаляет корень арены и отдельную сгенерированную лестницу, если они уже есть в сцене.</summary>
        private static void RemoveGeneratedRoot()
        {
            GameObject root = GameObject.Find(RootName);
            if (root != null && root.transform.parent == null) Object.DestroyImmediate(root);

            GameObject ladder = GameObject.Find(LadderRootName);
            if (ladder != null && ladder.transform.parent == null) Object.DestroyImmediate(ladder);
        }

        /// <summary>Удаляет старую серую заготовку уровня: стены, кубы и дорогу-заглушку.</summary>
        private static void RemoveLegacyLevelGeometry()
        {
            foreach (GameObject go in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (go.name == "road" || go.name == "default (1)" || IsLegacyCube(go.name))
                {
                    Object.DestroyImmediate(go);
                }
            }
        }

        private static bool IsLegacyCube(string name)
        {
            if (name == "Cube") return true;
            if (!name.StartsWith("Cube (", StringComparison.Ordinal) || !name.EndsWith(")", StringComparison.Ordinal))
            {
                return false;
            }

            return int.TryParse(name.Substring(6, name.Length - 7), out _);
        }

        /// <summary>Открывает нужную сцену и предупреждает о перезаписи старой заготовки.</summary>
        private static bool EnsureSceneForAuthoring()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path == ScenePath)
            {
                return EditorUtility.DisplayDialog(
                    "Level Design",
                    "Серая заготовка (Cube*, road, default) будет удалена, а новая арена создана и сохранена в сцене. Продолжить?",
                    "Построить",
                    "Отмена");
            }

            if (!EditorUtility.DisplayDialog(
                    "Level Design",
                    "Для настройки арены нужно открыть SampleScene. Открыть её и построить уровень?",
                    "Открыть и построить",
                    "Отмена"))
            {
                return false;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            return true;
        }

        private static Transform CreateGroup(string name, Transform parent)
        {
            var group = new GameObject(name);
            group.transform.SetParent(parent, false);
            return group.transform;
        }

        /// <summary>Запоминает круг, в котором нельзя ставить мелкие декорации.</summary>
        private static void Reserve(Vector3 position, float radius) => Reserved.Add(position + Vector3.up * radius);

        /// <summary>Проверяет, что точка не попала в защищённую зону и не выходит за пределы арены.</summary>
        private static bool IsFree(Vector3 position, float radius)
        {
            if (position.x < MinX + 2f || position.x > MaxX - 2f || position.z < MinZ + 2f || position.z > MaxZ - 2f)
            {
                return false;
            }

            for (int i = 0; i < Reserved.Count; i++)
            {
                Vector3 other = Reserved[i];
                float dx = position.x - other.x;
                float dz = position.z - other.z;
                float minDistance = radius + other.y;
                if (dx * dx + dz * dz < minDistance * minDistance) return false;
            }

            return true;
        }

        #region Подготовка сцены

        /// <summary>Переносит игрока и точки появления в новую планировку, не меняя ссылки в инспекторе.</summary>
        private static void PrepareGameplayObjects(bool buildSpawnZones)
        {
            GameObject player = GameObject.Find("player");
            if (player != null)
            {
                player.transform.SetPositionAndRotation(PlayerSpawn, Quaternion.identity);
            }
            else
            {
                Debug.LogWarning("[LevelDesign] Объект player не найден: первый боец появится в старой точке.");
            }

            Reserve(PlayerSpawn, 9f);
            Reserve(new Vector3(-8f, 0f, -22f), 5f); // лагерь в южной площади
            Reserve(new Vector3(0f, 0f, -28f), 5f);

            if (!buildSpawnZones) return;

            ConfigureSpawnZones();
        }

        /// <summary>Переносит единственный спавнер сцены к западным воротам, сохраняя ссылку в GameBootstrap.</summary>
        private static void ConfigureSpawnZones()
        {
            EnemyService[] existing = Object.FindObjectsByType<EnemyService>(FindObjectsSortMode.None);

            EnemyService service = existing.FirstOrDefault(s => s.name == SpawnZoneNames[0])
                                   ?? existing.FirstOrDefault(s => s.name == "enemySpawner")
                                   ?? existing.FirstOrDefault();

            if (service == null)
            {
                Debug.LogWarning("[LevelDesign] На сцене нет EnemyService: зона появления не настроена.");
                return;
            }

            service.name = SpawnZoneNames[0];
            service.transform.SetPositionAndRotation(SpawnZonePositions[0], Quaternion.identity);

            var serialized = new SerializedObject(service);

            // Поле высоты в текущей версии спавнера называется _randomOffsetY; в более новой — _spawnHeight.
            SetFloat(serialized, 1.2f, "_spawnHeight", "_randomOffsetY");
            SetFloat(serialized, 0.8f, "_interval");
            SetObject(serialized, null, "_spawnOrigin", "locationTransform");
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Reserve(SpawnZonePositions[0], 8f);
        }

        private static void SetFloat(SerializedObject target, float value, params string[] names)
        {
            SerializedProperty property = FindProperty(target, names);
            if (property != null) property.floatValue = value;
        }

        private static void SetObject(SerializedObject target, Object value, params string[] names)
        {
            SerializedProperty property = FindProperty(target, names);
            if (property != null) property.objectReferenceValue = value;
        }

        private static SerializedProperty FindProperty(SerializedObject target, params string[] names)
        {
            for (int i = 0; i < names.Length; i++)
            {
                SerializedProperty property = target.FindProperty(names[i]);
                if (property != null) return property;
            }

            return null;
        }

        /// <summary>Ставит почти вертикальную камеру в ракурс, в котором читаются улицы и фасады.</summary>
        private static void SetupCamera()
        {
            Camera camera = Camera.main;
            if (camera != null)
            {
                camera.transform.rotation = Quaternion.Euler(58f, -90f, 0f);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.035f, 0.048f, 0.070f, 1f);
                camera.nearClipPlane = 0.3f;
                camera.farClipPlane = 400f;

                UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
                if (data == null) data = camera.gameObject.AddComponent<UniversalAdditionalCameraData>();

                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                data.antialiasingQuality = AntialiasingQuality.High;
            }

            GameBootstrap bootstrap = Object.FindFirstObjectByType<GameBootstrap>();
            if (bootstrap == null) return;

            var serialized = new SerializedObject(bootstrap);
            SerializedProperty offset = serialized.FindProperty("_cameraOffset");
            if (offset != null) offset.vector3Value = new Vector3(9f, 14f, 0f);

            SerializedProperty smooth = serialized.FindProperty("_cameraSmoothTime");
            if (smooth != null) smooth.floatValue = 0.2f;

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Настраивает туман, направленный свет, окружение и общий профиль постобработки.</summary>
        private static void SetupAtmosphere()
        {
            Light directional = Object.FindObjectsByType<Light>(FindObjectsSortMode.None)
                .FirstOrDefault(l => l.type == LightType.Directional);

            if (directional != null)
            {
                directional.transform.rotation = Quaternion.Euler(46f, 34f, 0f);
                directional.color = new Color(0.60f, 0.70f, 1f);
                directional.intensity = 0.95f;
                directional.shadows = LightShadows.Soft;
                directional.shadowStrength = 0.82f;
                directional.shadowBias = 0.04f;
                directional.shadowNormalBias = 0.3f;
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0095f;
            RenderSettings.fogColor = new Color(0.055f, 0.075f, 0.11f, 1f);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.20f, 0.26f, 0.36f);
            RenderSettings.ambientEquatorColor = new Color(0.11f, 0.14f, 0.19f);
            RenderSettings.ambientGroundColor = new Color(0.035f, 0.04f, 0.05f);
            RenderSettings.ambientIntensity = 0.75f;
            RenderSettings.reflectionIntensity = 0.35f;

            VolumeProfile profile = EnsurePostProfile();
            if (profile == null) return;

            Volume volume = Object.FindObjectsByType<Volume>(FindObjectsSortMode.None)
                .FirstOrDefault(v => v.isGlobal);

            if (volume == null)
            {
                var volumeObject = new GameObject("Global Volume");
                volume = volumeObject.AddComponent<Volume>();
            }

            volume.isGlobal = true;
            volume.priority = 0f;
            volume.sharedProfile = profile;
            EditorUtility.SetDirty(volume);
        }

        private static VolumeProfile EnsurePostProfile()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostFxPath);
            if (profile == null) profile = VolumeProfileFactory.CreateVolumeProfileAtPath(PostFxPath);

            Bloom bloom = GetOrAdd<Bloom>(profile);
            bloom.threshold.Override(0.85f);
            bloom.intensity.Override(0.55f);
            bloom.scatter.Override(0.62f);
            bloom.highQualityFiltering.Override(true);

            Vignette vignette = GetOrAdd<Vignette>(profile);
            vignette.color.Override(new Color(0f, 0f, 0f));
            vignette.intensity.Override(0.34f);
            vignette.smoothness.Override(0.55f);

            ColorAdjustments color = GetOrAdd<ColorAdjustments>(profile);
            color.postExposure.Override(0.18f);
            color.contrast.Override(9f);
            color.saturation.Override(6f);
            color.colorFilter.Override(new Color(1.02f, 0.99f, 0.95f));

            FilmGrain grain = GetOrAdd<FilmGrain>(profile);
            grain.type.Override(FilmGrainLookup.Thin2);
            grain.intensity.Override(0.22f);
            grain.response.Override(0.85f);

            Tonemapping tonemapping = GetOrAdd<Tonemapping>(profile);
            tonemapping.mode.Override(TonemappingMode.ACES);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static T GetOrAdd<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet(out T component)) return component;

            component = VolumeProfileFactory.CreateVolumeComponent<T>(profile, true, false);
            EditorUtility.SetDirty(profile);
            return component;
        }

        #endregion

        #region Земля, дороги и разметка

        /// <summary>Создаёт базовое покрытие и бордюры.</summary>
        private static void BuildGround()
        {
            float width = MaxX - MinX + 12f;
            float depth = MaxZ - MinZ + 12f;

            Box("Asphalt", new Vector3((MinX + MaxX) * 0.5f, -0.25f, (MinZ + MaxZ) * 0.5f),
                new Vector3(width, 0.5f, depth), Mat("Asphalt"), _groundGroup);

            // Бетонные бордюры вдоль краёв площадки: они визуально отделяют арену от стены.
            Box("Curb_West", new Vector3(MinX + 0.2f, 0.10f, (MinZ + MaxZ) * 0.5f), new Vector3(0.4f, 0.2f, depth - 6f),
                Mat("ConcreteDark"), _groundGroup, null, false);
            Box("Curb_East", new Vector3(MaxX - 0.2f, 0.10f, (MinZ + MaxZ) * 0.5f), new Vector3(0.4f, 0.2f, depth - 6f),
                Mat("ConcreteDark"), _groundGroup, null, false);
            Box("Curb_South", new Vector3((MinX + MaxX) * 0.5f, 0.10f, MinZ + 0.2f), new Vector3(width - 6f, 0.2f, 0.4f),
                Mat("ConcreteDark"), _groundGroup, null, false);
            Box("Curb_North", new Vector3((MinX + MaxX) * 0.5f, 0.10f, MaxZ - 0.2f), new Vector3(width - 6f, 0.2f, 0.4f),
                Mat("ConcreteDark"), _groundGroup, null, false);
        }

        /// <summary>Главный проспект, две поперечные улицы, тротуары, разметка и переходы.</summary>
        private static void BuildRoadNetwork()
        {
            const float avenueZ = 2f;
            const float avenueHalfWidth = 8f;
            const float crossHalfWidth = 6f;

            float crossA = -30f;
            float crossB = 34f;

            Box("Avenue", new Vector3((MinX + MaxX) * 0.5f, 0.012f, avenueZ),
                new Vector3(MaxX - MinX + 4f, 0.024f, avenueHalfWidth * 2f), Mat("Road"), _groundGroup, null, false);

            Box("StreetWest", new Vector3(crossA, 0.012f, (MinZ + MaxZ) * 0.5f),
                new Vector3(crossHalfWidth * 2f, 0.024f, MaxZ - MinZ + 4f), Mat("RoadVertical"), _groundGroup, null, false);

            Box("StreetEast", new Vector3(crossB, 0.012f, (MinZ + MaxZ) * 0.5f),
                new Vector3(crossHalfWidth * 2f, 0.024f, MaxZ - MinZ + 4f), Mat("RoadVertical"), _groundGroup, null, false);

            BuildAvenueSidewalks(avenueZ, avenueHalfWidth, crossA, crossB);
            BuildStreetSidewalks(crossA, crossB, crossHalfWidth, avenueZ, avenueHalfWidth, true);
            BuildStreetSidewalks(crossA, crossB, crossHalfWidth, avenueZ, avenueHalfWidth, false);

            BuildAvenueMarkings(avenueZ, crossA, crossB);
            BuildStreetMarkings(crossA, crossHalfWidth);
            BuildStreetMarkings(crossB, crossHalfWidth);

            // Пешеходные переходы на восточном перекрёстке: самый заметный от старта.
            CrosswalkAcrossAvenue(crossB - crossHalfWidth - 2.4f, avenueZ, avenueHalfWidth);
            CrosswalkAcrossStreet(crossB, avenueZ - avenueHalfWidth - 2.4f, crossHalfWidth);

            AddManhole(new Vector3(18f, 0f, avenueZ + 2.4f));
            AddManhole(new Vector3(-8f, 0f, avenueZ - 3.2f));
            AddManhole(new Vector3(46f, 0f, avenueZ - 4.4f));
            AddPaintedArrow(new Vector3(46f, 0f, avenueZ - 1.2f));
        }

        private static void BuildAvenueSidewalks(float avenueZ, float halfWidth, float crossA, float crossB)
        {
            float edge = avenueZ + halfWidth;
            float width = 4f;

            // Северный и южный тротуар разбиваются поперечными улицами на три участка.
            var segments = new (float from, float to)[]
            {
                (MinX, crossA - 6f),
                (crossA + 6f, crossB - 6f),
                (crossB + 6f, MaxX)
            };

            foreach ((float from, float to) in segments)
            {
                float centerX = (from + to) * 0.5f;
                float length = to - from;
                if (length <= 0.5f) continue;

                Box("SidewalkNorth", new Vector3(centerX, 0.06f, edge + width * 0.5f),
                    new Vector3(length, 0.12f, width), Mat("Sidewalk"), _groundGroup, null, false);

                Box("SidewalkSouth", new Vector3(centerX, 0.06f, avenueZ - halfWidth - width * 0.5f),
                    new Vector3(length, 0.12f, width), Mat("Sidewalk"), _groundGroup, null, false);

                Box("CurbNorth", new Vector3(centerX, 0.10f, edge + 0.12f),
                    new Vector3(length, 0.18f, 0.24f), Mat("ConcreteDark"), _groundGroup, null, false);

                Box("CurbSouth", new Vector3(centerX, 0.10f, avenueZ - halfWidth - 0.12f),
                    new Vector3(length, 0.18f, 0.24f), Mat("ConcreteDark"), _groundGroup, null, false);
            }
        }

        private static void BuildStreetSidewalks(
            float crossA,
            float crossB,
            float crossHalfWidth,
            float avenueZ,
            float avenueHalfWidth,
            bool westStreet)
        {
            float streetX = westStreet ? crossA : crossB;
            float fromZ = avenueZ + avenueHalfWidth + 4f;
            float toZ = MaxZ;
            float width = 4f;

            // Тротуары вдоль поперечной улицы, начиная сразу за тротуаром проспекта.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = streetX + side * (crossHalfWidth + width * 0.5f);

                Box("SidewalkStreet", new Vector3(x, 0.06f, (fromZ + toZ) * 0.5f),
                    new Vector3(width, 0.12f, toZ - fromZ), Mat("SidewalkVertical"), _groundGroup, null, false);

                Box("CurbStreet", new Vector3(streetX + side * (crossHalfWidth + 0.12f), 0.10f,
                        (fromZ + toZ) * 0.5f), new Vector3(0.24f, 0.18f, toZ - fromZ), Mat("ConcreteDark"),
                    _groundGroup, null, false);

                Box("SidewalkStreetSouth", new Vector3(x, 0.06f, (MinZ + avenueZ - avenueHalfWidth - 4f) * 0.5f),
                    new Vector3(width, 0.12f, avenueZ - avenueHalfWidth - 4f - MinZ), Mat("SidewalkVertical"),
                    _groundGroup, null, false);

                Box("CurbStreetSouth", new Vector3(streetX + side * (crossHalfWidth + 0.12f), 0.10f,
                        (MinZ + avenueZ - avenueHalfWidth - 4f) * 0.5f),
                    new Vector3(0.24f, 0.18f, avenueZ - avenueHalfWidth - 4f - MinZ), Mat("ConcreteDark"),
                    _groundGroup, null, false);
            }
        }

        private static void BuildAvenueMarkings(float avenueZ, float crossA, float crossB)
        {
            // Прерывистая осевая линия, разрывается на перекрёстках.
            for (float x = MinX + 3f; x < MaxX - 3f; x += 6f)
            {
                if (Mathf.Abs(x - crossA) < 8f || Mathf.Abs(x - crossB) < 8f) continue;

                Box("LaneMark", new Vector3(x, 0.05f, avenueZ), new Vector3(3.4f, 0.012f, 0.30f),
                    Mat("PaintYellow"), _groundGroup, null, false);
            }

            // Сплошные краевые линии.
            for (int side = -1; side <= 1; side += 2)
            {
                Box("EdgeLine", new Vector3((MinX + MaxX) * 0.5f, 0.05f, avenueZ + side * 7.35f),
                    new Vector3(MaxX - MinX - 4f, 0.012f, 0.18f), Mat("PaintWhite"), _groundGroup, null, false);
            }

            // Разметка парковочной зоны возле западного перекрёстка.
            for (int i = 0; i < 3; i++)
            {
                Box("ParkingLine", new Vector3(-52f + i * 3.6f, 0.05f, avenueZ + 6.3f),
                    new Vector3(0.16f, 0.012f, 3.0f), Mat("PaintWhite"), _groundGroup, null, false);
            }
        }

        private static void BuildStreetMarkings(float streetX, float halfWidth)
        {
            for (float z = MinZ + 4f; z < MaxZ - 4f; z += 6f)
            {
                if (z > -6f && z < 14f) continue;

                Box("LaneMarkCross", new Vector3(streetX, 0.05f, z), new Vector3(0.30f, 0.012f, 3.4f),
                    Mat("PaintYellow"), _groundGroup, null, false);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                Box("EdgeLineCross", new Vector3(streetX + side * (halfWidth - 0.65f), 0.05f,
                        (MinZ + MaxZ) * 0.5f), new Vector3(0.18f, 0.012f, MaxZ - MinZ - 4f), Mat("PaintWhite"),
                    _groundGroup, null, false);
            }
        }

        private static void CrosswalkAcrossAvenue(float centerX, float avenueZ, float halfWidth)
        {
            for (int i = 0; i < 5; i++)
            {
                Box("Crosswalk", new Vector3(centerX, 0.052f, avenueZ - halfWidth + 1.2f + i * 2.2f),
                    new Vector3(3.2f, 0.012f, 0.72f), Mat("PaintWhite"), _groundGroup, null, false);
            }
        }

        private static void CrosswalkAcrossStreet(float streetX, float centerZ, float halfWidth)
        {
            for (int i = 0; i < 5; i++)
            {
                Box("Crosswalk", new Vector3(streetX - halfWidth + 1.2f + i * 2.2f, 0.052f, centerZ),
                    new Vector3(0.72f, 0.012f, 3.2f), Mat("PaintWhite"), _groundGroup, null, false);
            }
        }

        private static void AddManhole(Vector3 position)
        {
            Cyl("Manhole", new Vector3(position.x, 0.036f, position.z), 0.72f, 0.02f, Mat("MetalDark"),
                _groundGroup, false);
            Cyl("ManholeRim", new Vector3(position.x, 0.038f, position.z), 0.80f, 0.012f, Mat("MetalRust"),
                _groundGroup, false);
        }

        private static void AddPaintedArrow(Vector3 position)
        {
            Box("ArrowShaft", new Vector3(position.x + 1.4f, 0.05f, position.z),
                new Vector3(4.2f, 0.012f, 0.5f), Mat("PaintWhite"), _groundGroup, null, false);

            Box("ArrowHeadLeft", new Vector3(position.x - 0.75f, 0.05f, position.z + 0.62f),
                new Vector3(1.8f, 0.012f, 0.5f), Mat("PaintWhite"), _groundGroup,
                Quaternion.Euler(0f, 32f, 0f), false);

            Box("ArrowHeadRight", new Vector3(position.x - 0.75f, 0.05f, position.z - 0.62f),
                new Vector3(1.8f, 0.012f, 0.5f), Mat("PaintWhite"), _groundGroup,
                Quaternion.Euler(0f, -32f, 0f), false);
        }

        #endregion

        #region Примитивы

        /// <summary>Создаёт куб с материалом и, при необходимости, коллайдером.</summary>
        private static GameObject Box(
            string name,
            Vector3 position,
            Vector3 size,
            Material material,
            Transform parent,
            Quaternion? rotation = null,
            bool collider = true)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation ?? Quaternion.identity;
            go.transform.localScale = size;

            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.sharedMaterial = material;

            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());

            go.isStatic = true;
            _objectCount++;
            return go;
        }

        /// <summary>Создаёт цилиндр; высота задаётся в мировых единицах.</summary>
        private static GameObject Cyl(
            string name,
            Vector3 position,
            float radius,
            float height,
            Material material,
            Transform parent,
            bool collider = true,
            Quaternion? rotation = null)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation ?? Quaternion.identity;
            go.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);

            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.sharedMaterial = material;

            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());

            go.isStatic = true;
            _objectCount++;
            return go;
        }

        /// <summary>Создаёт капсулу: удобна для мешков, пальцев и округлых деталей.</summary>
        private static GameObject Capsule(
            string name,
            Vector3 position,
            float radius,
            float height,
            Material material,
            Transform parent,
            bool collider = false,
            Quaternion? rotation = null)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation ?? Quaternion.identity;
            go.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);

            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.sharedMaterial = material;

            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());

            go.isStatic = true;
            _objectCount++;
            return go;
        }

        /// <summary>Добавляет один общий коллайдер-коробку к контейнеру декораций.</summary>
        private static void AddBoxCollider(GameObject target, Vector3 center, Vector3 size)
        {
            var collider = target.AddComponent<BoxCollider>();
            collider.center = center;
            collider.size = size;
        }

        private static Light AddPointLight(
            string name,
            Vector3 position,
            Color color,
            float intensity,
            float range,
            bool shadows = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_lightGroup, false);
            go.transform.localPosition = position;

            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            light.renderMode = LightRenderMode.Auto;

            return light;
        }

        private static float R(float min, float max) => min + (float)_rng.NextDouble() * (max - min);
        private static int RI(int min, int max) => _rng.Next(min, max);
        private static bool Chance(float probability) => _rng.NextDouble() < probability;

        #endregion
    }
}
