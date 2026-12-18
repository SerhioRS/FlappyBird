using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Game.Core.Presentation.Editor
{
    /// <summary>
    /// Единый импорт FBX персонажей. Новые клипы используют общий Humanoid Avatar, а root transform запекается
    /// в позу: мировое перемещение по-прежнему принадлежит Rigidbody, а не AnimationClip.
    /// </summary>
    public sealed class CharacterAnimationImport : AssetPostprocessor
    {
        /// <summary>Источник HumanDescription и muscle mapping для всех новых клипов.</summary>
        public const string SourceAvatarPath = "Assets/prefabs/UnitV1/Strafe.fbx";

        /// <summary>Имена методов, которые Unity вызывает из импортированных клипов атак.</summary>
        public const string UnitMeleeImpactFunction = "OnMeleeImpact";
        public const string EnemyBiteImpactFunction = "OnBiteImpact";

        // Начальные authoring-маркеры в normalized time. Setup квантует их по фактической длительности клипа
        // и frameRate. После просмотра удара в Clip Editor позицию можно изменить вручную: rebuild её сохранит.
        private const float UnitMeleeImpactNormalizedTime = 0.35f;
        private const float EnemyBiteImpactNormalizedTime = 0.45f;

        /// <summary>Управляемые FBX и признак циклического воспроизведения.</summary>
        private static readonly Dictionary<string, bool> LoopByPath = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Assets/prefabs/Animations/Climbing Ladder.fbx"] = true,
            ["Assets/prefabs/Animations/Jump.fbx"] = false,
            ["Assets/prefabs/Animations/Jumping.fbx"] = true,
            ["Assets/prefabs/Animations/Standing Melee Attack Downward.fbx"] = false,
            ["Assets/prefabs/Animations/Start Walking.fbx"] = true,
            ["Assets/prefabs/Animations/Zombie Biting.fbx"] = false,
        };

        /// <summary>Повторный импорт, запущенный из postprocess, не должен рекурсивно создавать сами себя.</summary>
        private static readonly HashSet<string> PendingReimport = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>Проверяет, относится ли путь к новым анимациям персонажей.</summary>
        public static bool IsManagedPath(string path) =>
            !string.IsNullOrEmpty(path) && LoopByPath.ContainsKey(path);

        /// <summary>Возвращает настраиваемый путь для меню и диагностики.</summary>
        public static IEnumerable<string> ManagedPaths => LoopByPath.Keys;

        /// <summary>Возвращает требуемый режим петли для пути.</summary>
        public static bool TryGetLoop(string path, out bool loop) => LoopByPath.TryGetValue(path, out loop);

        /// <summary>Назначает общий Avatar до создания Humanoid-клипа.</summary>
        private void OnPreprocessModel()
        {
            var importer = assetImporter as ModelImporter;
            if (importer == null || !IsManagedPath(importer.assetPath)) return;
            ConfigureAvatar(importer);
        }

        /// <summary>Применяет петлю и root settings до создания AnimationClip.</summary>
        private void OnPreprocessAnimation()
        {
            var importer = assetImporter as ModelImporter;
            if (importer == null || !IsManagedPath(importer.assetPath)) return;
            if (!LoopByPath.TryGetValue(importer.assetPath, out bool loop)) return;

            ModelImporterClipAnimation[] clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0) clips = importer.defaultClipAnimations;
            if (clips == null || clips.Length == 0) return;

            ApplyClipSettings(clips, loop);
            importer.clipAnimations = clips;
        }

        /// <summary>
        /// Если Unity ещё не создала defaultClipAnimations, один раз создаёт явные клипы из importedTakeInfos.
        /// Границы берутся из самого FBX, а не из имени файла или предполагаемой частоты кадров.
        /// </summary>
        private void OnPostprocessModel(GameObject root)
        {
            var importer = assetImporter as ModelImporter;
            if (importer == null || !IsManagedPath(importer.assetPath)) return;
            if (importer.clipAnimations != null && importer.clipAnimations.Length > 0)
            {
                PendingReimport.Remove(importer.assetPath);
                return;
            }

            TakeInfo[] takes = importer.importedTakeInfos;
            if (takes == null || takes.Length == 0 || !PendingReimport.Add(importer.assetPath)) return;
            if (!LoopByPath.TryGetValue(importer.assetPath, out bool loop)) return;

            var clips = new ModelImporterClipAnimation[takes.Length];
            for (int i = 0; i < takes.Length; i++)
            {
                TakeInfo take = takes[i];
                float sampleRate = take.sampleRate > 0f ? take.sampleRate : 30f;
                float start = take.bakeStartTime != 0f ? take.bakeStartTime : take.startTime;
                float stop = take.bakeStopTime != 0f ? take.bakeStopTime : take.stopTime;
                clips[i] = new ModelImporterClipAnimation
                {
                    name = takes.Length == 1
                        ? Path.GetFileNameWithoutExtension(importer.assetPath)
                        : take.defaultClipName,
                    takeName = string.IsNullOrEmpty(take.name) ? take.defaultClipName : take.name,
                    firstFrame = Mathf.RoundToInt(start * sampleRate),
                    lastFrame = Mathf.RoundToInt(stop * sampleRate),
                };
            }

            ApplyClipSettings(clips, loop);
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        /// <summary>
        /// После импорта любого необходимого FBX откладывает сборку до завершения AssetDatabase. В списке есть
        /// и старые клипы, и source Avatar: Unity не гарантирует порядок их импорта при первом открытии проекта.
        /// </summary>
        private static void OnPostprocessAllAssets(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            for (int i = 0; i < importedAssets.Length; i++)
            {
                if (!CharacterAnimationSetup.IsControllerInputPath(importedAssets[i])) continue;
                CharacterAnimationSetup.QueueRebuild();
                return;
            }
        }

        /// <summary>Применяет настройки к уже импортированному ассету из меню.</summary>
        public static void ConfigureImporter(ModelImporter importer)
        {
            if (importer == null || !IsManagedPath(importer.assetPath)) return;
            ConfigureAvatar(importer);
            if (!LoopByPath.TryGetValue(importer.assetPath, out bool loop)) return;

            ModelImporterClipAnimation[] clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0) clips = importer.defaultClipAnimations;
            if (clips == null || clips.Length == 0) return;
            ApplyClipSettings(clips, loop);
            importer.clipAnimations = clips;
            EditorUtility.SetDirty(importer);
        }

        /// <summary>Назначает Copy From Other и копирует HumanDescription из общего source Avatar.</summary>
        private static void ConfigureAvatar(ModelImporter importer)
        {
            Avatar source = FindAvatar(SourceAvatarPath);
            if (source == null)
            {
                Debug.LogError(
                    "[CharacterAnimation] Не найден source Avatar: " + SourceAvatarPath +
                    ". Выполните git lfs pull и дождитесь импорта FBX.",
                    importer);
                return;
            }

            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            importer.sourceAvatar = source;
        }

        /// <summary>Возвращает общий Avatar для автоматической проверки настроек перед сборкой контроллеров.</summary>
        public static Avatar FindSourceAvatar() => FindAvatar(SourceAvatarPath);

        /// <summary>Ищет Avatar среди subassets, поскольку главный объект FBX обычно GameObject.</summary>
        private static Avatar FindAvatar(string path)
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            for (int i = 0; i < assets.Length; i++)
                if (assets[i] is Avatar avatar) return avatar;
            return null;
        }

        /// <summary>
        /// Добавляет недостающие impact events по уже импортированному клипу. Возвращает true, если нужен
        /// повторный import; существующие события не перезаписываются, чтобы авторская правка не терялась.
        /// </summary>
        public static bool EnsureImpactEvents(AnimationClip unitAttack, AnimationClip enemyAttack)
        {
            bool changed = EnsureImpactEvent(
                "Assets/prefabs/Animations/Standing Melee Attack Downward.fbx",
                unitAttack,
                UnitMeleeImpactFunction,
                UnitMeleeImpactNormalizedTime);
            changed |= EnsureImpactEvent(
                "Assets/prefabs/Animations/Zombie Biting.fbx",
                enemyAttack,
                EnemyBiteImpactFunction,
                EnemyBiteImpactNormalizedTime);
            return changed;
        }

        private static bool EnsureImpactEvent(
            string path,
            AnimationClip clip,
            string functionName,
            float normalizedTime)
        {
            if (clip == null) return false;
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) return false;

            ModelImporterClipAnimation[] clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0) clips = importer.defaultClipAnimations;
            if (clips == null || clips.Length == 0) return false;

            int index = -1;
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i].name == clip.name || clips[i].takeName == clip.name)
                {
                    index = i;
                    break;
                }
            }
            if (index < 0)
            {
                Debug.LogWarning("[CharacterAnimation] Не найден take для event " + functionName + " в " + path);
                return false;
            }

            AnimationEvent[] events = clips[index].events ?? new AnimationEvent[0];
            for (int i = 0; i < events.Length; i++)
                if (events[i] != null && events[i].functionName == functionName) return false;

            float frameRate = clip.frameRate > 0f ? clip.frameRate : 30f;
            float normalized = Mathf.Clamp01(normalizedTime);
            // В Model Importer event.time нормирован на 0…1 (в 6000.4.10f1 Clip Editor пишет normalizedTime
            // и Clamp01), хотя у runtime AnimationClip.event.time единица измерения — секунды. Квантование
            // делаем по фактической длительности и frameRate, затем сохраняем именно normalized value.
            float frame = Mathf.Round(normalized * clip.length * frameRate);
            float frameCount = Mathf.Max(1f, clip.length * frameRate);
            normalized = Mathf.Clamp01(frame / frameCount);
            float seconds = normalized * clip.length;

            var updated = new AnimationEvent[events.Length + 1];
            if (events.Length > 0) Array.Copy(events, updated, events.Length);
            updated[updated.Length - 1] = new AnimationEvent
            {
                functionName = functionName,
                time = normalized,
            };
            clips[index].events = updated;
            importer.clipAnimations = clips;
            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();
            Debug.Log("[CharacterAnimation] Добавлен " + functionName + " в " + path +
                      ": normalized " + normalized.ToString("0.###") + ", примерно " +
                      seconds.ToString("0.###") + " s / " + clip.length.ToString("0.###") + " s.");
            return true;
        }

        /// <summary>Задаёт одинаковые настройки всем take, сохраняя их исходные имена и границы.</summary>
        private static void ApplyClipSettings(ModelImporterClipAnimation[] clips, bool loop)
        {
            for (int i = 0; i < clips.Length; i++)
            {
                ModelImporterClipAnimation clip = clips[i];
                // loop управляет повторением klipa, loopTime — временным сглаживанием границ. Нельзя
                // подменять одно другим: Jump и атаки должны проигрываться один раз.
                clip.loop = loop;
                clip.loopTime = loop;
                // Loop Pose перераспределяет root-разницу между первым и последним кадром. Не включаем его
                // вслепую: без просмотра конкретного FBX это может исказить исходную позу персонажа.
                clip.loopPose = false;

                // Bake Into Pose + Based Upon Original для rotation, Y и XZ. Apply Root Motion выключен
                // на префабах, поэтому клип не должен переносить игровой Rigidbody.
                clip.lockRootRotation = true;
                clip.lockRootHeightY = true;
                clip.lockRootPositionXZ = true;
                clip.keepOriginalOrientation = true;
                clip.keepOriginalPositionY = true;
                clip.keepOriginalPositionXZ = true;
            }
        }
    }
}
