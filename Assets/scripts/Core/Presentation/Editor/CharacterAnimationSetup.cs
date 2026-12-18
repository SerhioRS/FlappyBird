using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Core.Presentation.Editor
{
    /// <summary>
    /// Собирает Animator Controller из фактически импортированных AnimationClip. Благодаря этому в Git не
    /// нужно угадывать fileID subassets FBX: Unity сам сериализует ссылки после загрузки LFS-файлов.
    /// </summary>
    [InitializeOnLoad]
    public static class CharacterAnimationSetup
    {
        private const string UnitControllerPath = "Assets/prefabs/UnitV1/StrafeAnim.controller";
        private const string EnemyControllerPath = "Assets/prefabs/enemy/EnemyAnimate.controller";
        private const string IdlePath = "Assets/prefabs/UnitV1/Idle (1).fbx";
        private const string StrafePath = "Assets/prefabs/UnitV1/normStrafe.fbx";
        private const string EnemyWalkPath = "Assets/prefabs/enemy/Zombie Walk (2).fbx";
        private const string WalkPath = "Assets/prefabs/Animations/Start Walking.fbx";
        private const string JumpPath = "Assets/prefabs/Animations/Jump.fbx";
        private const string AirbornePath = "Assets/prefabs/Animations/Jumping.fbx";
        private const string ClimbPath = "Assets/prefabs/Animations/Climbing Ladder.fbx";
        private const string UnitAttackPath = "Assets/prefabs/Animations/Standing Melee Attack Downward.fbx";
        private const string EnemyAttackPath = "Assets/prefabs/Animations/Zombie Biting.fbx";

        private static readonly HashSet<string> ControllerInputPaths = new(StringComparer.OrdinalIgnoreCase)
        {
            UnitControllerPath,
            EnemyControllerPath,
            IdlePath,
            StrafePath,
            EnemyWalkPath,
            WalkPath,
            JumpPath,
            AirbornePath,
            ClimbPath,
            UnitAttackPath,
            EnemyAttackPath,
            CharacterAnimationImport.SourceAvatarPath,
        };

        private static bool _rebuildQueued;

        /// <summary>После загрузки Unity пробует собрать контроллеры, если все LFS-ассеты уже доступны.</summary>
        static CharacterAnimationSetup()
        {
            QueueRebuild();
        }

        /// <summary>Возвращает признак ассета, после импорта которого нужно повторить проверку контроллеров.</summary>
        public static bool IsControllerInputPath(string path) =>
            !string.IsNullOrEmpty(path) && ControllerInputPaths.Contains(path);

        /// <summary>Объединяет несколько уведомлений импорта в один отложенный запуск.</summary>
        public static void QueueRebuild()
        {
            if (_rebuildQueued || EditorApplication.isPlayingOrWillChangePlaymode) return;
            _rebuildQueued = true;
            EditorApplication.delayCall += () =>
            {
                _rebuildQueued = false;
                RebuildControllers(false);
            };
        }

        /// <summary>
        /// Ручной повторный импорт и сборка. Полезен после git lfs pull или изменения границ take в Inspector.
        /// </summary>
        [MenuItem("Tools/Game/Animations/Rebuild Character Controllers")]
        public static void RebuildControllersFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            foreach (string path in CharacterAnimationImport.ManagedPaths)
            {
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null || IsLfsPointer(path)) continue;
                CharacterAnimationImport.ConfigureImporter(importer);
                importer.SaveAndReimport();
            }

            EditorApplication.delayCall += () => RebuildControllers(true);
        }

        /// <summary>Собирает только те контроллеры, для которых загружены все необходимые клипы.</summary>
        private static void RebuildControllers(bool logMissing)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            // Порядок импорта FBX не гарантирован. Если source Avatar появился позже анимаций, сначала
            // переимпортируем управляемые модели, а контроллеры соберём следующим отложенным вызовом.
            if (ReimportManagedModelsIfNeeded())
            {
                QueueRebuild();
                return;
            }

            if (!TryLoadClip(IdlePath, out AnimationClip idle, logMissing) ||
                !TryLoadClip(StrafePath, out AnimationClip strafe, logMissing) ||
                !TryLoadClip(WalkPath, out AnimationClip walk, logMissing) ||
                !TryLoadClip(JumpPath, out AnimationClip jump, logMissing) ||
                !TryLoadClip(AirbornePath, out AnimationClip airborne, logMissing) ||
                !TryLoadClip(ClimbPath, out AnimationClip climb, logMissing) ||
                !TryLoadClip(UnitAttackPath, out AnimationClip unitAttack, logMissing) ||
                !TryLoadClip(EnemyWalkPath, out AnimationClip enemyWalk, logMissing) ||
                !TryLoadClip(EnemyAttackPath, out AnimationClip enemyAttack, logMissing))
            {
                if (logMissing)
                    Debug.LogWarning("[CharacterAnimation] Сначала выполните git lfs pull и дождитесь импорта всех FBX. Контроллеры не изменены.");
                return;
            }

            // Сначала закрепляем impact events в imported clips. SaveAndReimport меняет subassets, поэтому
            // контроллеры собираются только на следующем отложенном проходе со свежими ссылками.
            if (CharacterAnimationImport.EnsureImpactEvents(unitAttack, enemyAttack))
            {
                QueueRebuild();
                return;
            }

            AnimatorController unitController = AssetDatabase.LoadAssetAtPath<AnimatorController>(UnitControllerPath);
            AnimatorController enemyController = AssetDatabase.LoadAssetAtPath<AnimatorController>(EnemyControllerPath);
            if (unitController == null || enemyController == null)
            {
                Debug.LogError("[CharacterAnimation] Не найдены существующие Animator Controller юнитов и врагов.");
                return;
            }

            bool changed = false;
            if (!UnitControllerIsCurrent(unitController, idle, strafe, walk, jump, airborne, climb, unitAttack))
            {
                RebuildUnitController(unitController, idle, strafe, walk, jump, airborne, climb, unitAttack);
                changed = true;
            }

            if (!EnemyControllerIsCurrent(enemyController, idle, enemyWalk, enemyAttack))
            {
                RebuildEnemyController(enemyController, idle, enemyWalk, enemyAttack);
                changed = true;
            }

            if (!changed) return;
            AssetDatabase.SaveAssets();
            if (logMissing) Debug.Log("[CharacterAnimation] Animator Controller собраны из импортированных клипов.");
        }

        /// <summary>Исправляет Avatar до сборки контроллеров, если source FBX импортировался не первым.</summary>
        private static bool ReimportManagedModelsIfNeeded()
        {
            Avatar source = CharacterAnimationImport.FindSourceAvatar();
            if (source == null) return false;

            bool changed = false;
            foreach (string path in CharacterAnimationImport.ManagedPaths)
            {
                if (IsLfsPointer(path)) continue;
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null ||
                    (importer.animationType == ModelImporterAnimationType.Human &&
                     importer.avatarSetup == ModelImporterAvatarSetup.CopyFromOther &&
                     importer.sourceAvatar == source))
                {
                    continue;
                }

                CharacterAnimationImport.ConfigureImporter(importer);
                importer.SaveAndReimport();
                changed = true;
            }
            return changed;
        }

        /// <summary>Загружает ровно один осмысленный клип из FBX и не выбирает take вслепую.</summary>
        private static bool TryLoadClip(string path, out AnimationClip clip, bool logMissing)
        {
            clip = null;
            if (IsLfsPointer(path))
            {
                if (logMissing) Debug.LogWarning("[CharacterAnimation] LFS-pointer вместо FBX: " + path);
                return false;
            }

            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            var clips = new List<AnimationClip>();
            for (int i = 0; i < assets.Length; i++)
                if (assets[i] is AnimationClip candidate) clips.Add(candidate);

            if (clips.Count == 1)
            {
                clip = clips[0];
                return true;
            }

            string expectedName = Path.GetFileNameWithoutExtension(path);
            for (int i = 0; i < clips.Count; i++)
            {
                if (clips[i].name != expectedName) continue;
                clip = clips[i];
                return true;
            }

            if (logMissing)
                Debug.LogWarning("[CharacterAnimation] Нужен один именованный AnimationClip в " + path +
                                 "; найдено: " + clips.Count + ". Настройте Clips в Model Importer.");
            return false;
        }

        /// <summary>Распознаёт текстовый LFS-pointer до обращения к импортёру.</summary>
        private static bool IsLfsPointer(string path)
        {
            string projectRoot = Directory.GetParent(Application.dataPath)?.FullName;
            string fullPath = string.IsNullOrEmpty(projectRoot) ? path : Path.Combine(projectRoot, path);
            if (!File.Exists(fullPath)) return false;

            byte[] buffer = new byte[96];
            int read;
            using (FileStream stream = File.OpenRead(fullPath))
                read = stream.Read(buffer, 0, buffer.Length);
            string header = Encoding.ASCII.GetString(buffer, 0, read);
            return header.StartsWith("version https://git-lfs.github.com/", StringComparison.Ordinal);
        }

        /// <summary>Проверяет основные ссылки, чтобы повторный delayCall не пересоздавал subassets.</summary>
        private static bool UnitControllerIsCurrent(
            AnimatorController controller,
            AnimationClip idle,
            AnimationClip strafe,
            AnimationClip walk,
            AnimationClip jump,
            AnimationClip airborne,
            AnimationClip climb,
            AnimationClip attack)
        {
            AnimatorState locomotion = FindState(controller, "Locomotion");
            AnimatorState jumpState = FindState(controller, "Jump");
            AnimatorState airborneState = FindState(controller, "Airborne");
            AnimatorState climbState = FindState(controller, "Climb");
            AnimatorState attackState = FindState(controller, "MeleeAttack");
            if (locomotion == null || jumpState == null || airborneState == null || climbState == null || attackState == null)
                return false;
            if (jumpState.motion != jump || airborneState.motion != airborne ||
                climbState.motion != climb || attackState.motion != attack)
                return false;
            if (!HasParameter(controller, "moveX") || !HasParameter(controller, "moveZ") ||
                !HasParameter(controller, "locomotionSpeed") || !HasParameter(controller, "meleeAttack") ||
                !HasParameter(controller, "jump") || !HasParameter(controller, "grounded") ||
                !HasParameter(controller, "climbing") || !HasParameter(controller, "climbSpeed") ||
                !HasParameter(controller, "verticalSpeed"))
                return false;
            if (!locomotion.speedParameterActive || locomotion.speedParameter != "locomotionSpeed" ||
                !climbState.speedParameterActive || climbState.speedParameter != "climbSpeed")
                return false;

            if (!(locomotion.motion is BlendTree tree) || tree.children.Length != 9) return false;
            Motion[] expected =
            {
                idle, walk, walk, walk, walk, strafe, strafe, strafe, strafe,
            };
            float[] expectedSpeeds = { 1f, 1f, 1f, -1f, -1f, 1f, 1f, 1f, 1f };
            bool[] expectedMirror = { false, false, false, false, false, false, false, true, true };
            for (int i = 0; i < expected.Length; i++)
            {
                ChildMotion child = tree.children[i];
                if (child.motion != expected[i] ||
                    !Mathf.Approximately(child.timeScale, expectedSpeeds[i]) ||
                    child.mirror != expectedMirror[i])
                    return false;
            }
            return true;
        }

        /// <summary>Проверяет ссылки и параметры контроллера врага с idle/walk blend и отдельным bite.</summary>
        private static bool EnemyControllerIsCurrent(
            AnimatorController controller,
            AnimationClip idle,
            AnimationClip walk,
            AnimationClip attack)
        {
            AnimatorState locomotion = FindState(controller, "Locomotion");
            AnimatorState attackState = FindState(controller, "Attack");
            if (locomotion == null || attackState == null || attackState.motion != attack ||
                !locomotion.speedParameterActive || locomotion.speedParameter != "locomotionSpeed" ||
                !HasParameter(controller, "moveZ") || !HasParameter(controller, "locomotionSpeed") ||
                !HasParameter(controller, "attack") || !(locomotion.motion is BlendTree tree) ||
                tree.children.Length != 3)
                return false;

            return tree.children[0].motion == walk && Mathf.Approximately(tree.children[0].threshold, -1f) &&
                   tree.children[1].motion == idle && Mathf.Approximately(tree.children[1].threshold, 0f) &&
                   tree.children[2].motion == walk && Mathf.Approximately(tree.children[2].threshold, 1f);
        }

        /// <summary>Находит состояние в корневом Base Layer.</summary>
        private static AnimatorState FindState(AnimatorController controller, string stateName)
        {
            AnimatorControllerLayer[] layers = controller.layers;
            for (int i = 0; i < layers.Length; i++)
            {
                ChildAnimatorState[] states = layers[i].stateMachine.states;
                for (int j = 0; j < states.Length; j++)
                    if (states[j].state.name == stateName) return states[j].state;
            }
            return null;
        }

        private static bool HasParameter(AnimatorController controller, string parameterName)
        {
            AnimatorControllerParameter[] parameters = controller.parameters;
            for (int i = 0; i < parameters.Length; i++)
                if (parameters[i].name == parameterName) return true;
            return false;
        }

        /// <summary>
        /// Directional blend tree для юнитов. Положение задаёт направление и долю скорости до базовой;
        /// ускорение выше базовой скорости делает только speedParameter, без двойного timeScale в детях.
        /// </summary>
        private static BlendTree CreateLocomotionTree(
            AnimatorController controller,
            AnimationClip idle,
            AnimationClip strafe,
            AnimationClip walk)
        {
            var tree = new BlendTree
            {
                name = "Locomotion Blend",
                blendType = BlendTreeType.FreeformDirectional2D,
                blendParameter = "moveX",
                blendParameterY = "moveZ",
                useAutomaticThresholds = false,
                minThreshold = -1f,
                maxThreshold = 1f,
            };
            AssetDatabase.AddObjectToAsset(tree, controller);

            tree.children = new[]
            {
                Child(idle, new Vector2(0f, 0f), 1f, false),
                Child(walk, new Vector2(0f, 0.5f), 1f, false),
                Child(walk, new Vector2(0f, 1f), 1f, false),
                Child(walk, new Vector2(0f, -0.5f), -1f, false),
                Child(walk, new Vector2(0f, -1f), -1f, false),
                Child(strafe, new Vector2(0.5f, 0f), 1f, false),
                Child(strafe, new Vector2(1f, 0f), 1f, false),
                Child(strafe, new Vector2(-0.5f, 0f), 1f, true),
                Child(strafe, new Vector2(-1f, 0f), 1f, true),
            };
            return tree;
        }

        /// <summary>Простой idle/walk/reverse-walk blend для врага; атака остаётся отдельным состоянием.</summary>
        private static BlendTree CreateEnemyLocomotionTree(
            AnimatorController controller,
            AnimationClip idle,
            AnimationClip walk)
        {
            var tree = new BlendTree
            {
                name = "Enemy Locomotion Blend",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "moveZ",
                useAutomaticThresholds = false,
                minThreshold = -1f,
                maxThreshold = 1f,
            };
            AssetDatabase.AddObjectToAsset(tree, controller);
            tree.children = new[]
            {
                Child(walk, new Vector2(-1f, 0f), -1f, false, -1f),
                Child(idle, Vector2.zero, 1f, false, 0f),
                Child(walk, new Vector2(1f, 0f), 1f, false, 1f),
            };
            return tree;
        }

        private static ChildMotion Child(
            Motion motion,
            Vector2 position,
            float timeScale,
            bool mirror,
            float threshold = 0f)
        {
            return new ChildMotion
            {
                motion = motion,
                position = position,
                threshold = threshold,
                timeScale = timeScale,
                cycleOffset = 0f,
                mirror = mirror,
            };
        }

        /// <summary>Перестраивает юнитовый контроллер, сохраняя GUID ассета и ссылки префаба.</summary>
        private static void RebuildUnitController(
            AnimatorController controller,
            AnimationClip idle,
            AnimationClip strafe,
            AnimationClip walk,
            AnimationClip jump,
            AnimationClip airborne,
            AnimationClip climb,
            AnimationClip attack)
        {
            AnimatorStateMachine machine = ResetController(controller);
            controller.parameters = new[]
            {
                Parameter("moveX", AnimatorControllerParameterType.Float),
                Parameter("moveZ", AnimatorControllerParameterType.Float),
                Parameter("locomotionSpeed", AnimatorControllerParameterType.Float, 1f),
                Parameter("meleeAttack", AnimatorControllerParameterType.Trigger),
                Parameter("jump", AnimatorControllerParameterType.Trigger),
                Parameter("grounded", AnimatorControllerParameterType.Bool, defaultBool: true),
                Parameter("climbing", AnimatorControllerParameterType.Bool),
                Parameter("climbSpeed", AnimatorControllerParameterType.Float, 1f),
                Parameter("verticalSpeed", AnimatorControllerParameterType.Float),
            };

            AnimatorState locomotion = State(
                machine, "Locomotion", CreateLocomotionTree(controller, idle, strafe, walk), new Vector2(300f, 0f));
            locomotion.speedParameterActive = true;
            locomotion.speedParameter = "locomotionSpeed";
            AnimatorState jumpState = State(machine, "Jump", jump, new Vector2(300f, 140f));
            AnimatorState airborneState = State(machine, "Airborne", airborne, new Vector2(300f, 280f));
            AnimatorState climbState = State(machine, "Climb", climb, new Vector2(300f, 420f));
            climbState.speedParameterActive = true;
            climbState.speedParameter = "climbSpeed";
            AnimatorState attackState = State(machine, "MeleeAttack", attack, new Vector2(300f, 560f));
            machine.defaultState = locomotion;

            AnimatorStateTransition anyJump = Transition(machine, null, jumpState, 0.08f);
            Condition(anyJump, AnimatorConditionMode.If, "jump");
            AnimatorStateTransition anyAttack = Transition(machine, null, attackState, 0.08f);
            Condition(anyAttack, AnimatorConditionMode.If, "meleeAttack");
            Condition(anyAttack, AnimatorConditionMode.If, "grounded");
            Condition(anyAttack, AnimatorConditionMode.IfNot, "climbing");

            // Обычный переход в воздух ждёт падения либо схода с уступа. Положительная verticalSpeed после
            // импульса оставляет управление состоянию Jump, поэтому взлёт не пропускается в пользу loop-клипа.
            AnimatorStateTransition toAir = Transition(machine, locomotion, airborneState, 0.12f);
            Condition(toAir, AnimatorConditionMode.IfNot, "grounded");
            Condition(toAir, AnimatorConditionMode.IfNot, "climbing");
            Condition(toAir, AnimatorConditionMode.Less, "verticalSpeed", 0.1f);
            AnimatorStateTransition toClimb = Transition(machine, locomotion, climbState, 0.12f);
            Condition(toClimb, AnimatorConditionMode.If, "climbing");

            // Jump — takeoff. Jumping — airborne loop; переключение происходит по физике в апогее,
            // а не по заранее угаданной длительности FBX.
            AnimatorStateTransition jumpToAir = Transition(machine, jumpState, airborneState, 0.12f);
            Condition(jumpToAir, AnimatorConditionMode.IfNot, "grounded");
            Condition(jumpToAir, AnimatorConditionMode.IfNot, "climbing");
            Condition(jumpToAir, AnimatorConditionMode.Less, "verticalSpeed", 0.1f);
            AnimatorStateTransition jumpToGround = Transition(machine, jumpState, locomotion, 0.12f);
            Condition(jumpToGround, AnimatorConditionMode.If, "grounded");
            Condition(jumpToGround, AnimatorConditionMode.IfNot, "climbing");
            AnimatorStateTransition jumpToClimb = Transition(machine, jumpState, climbState, 0.12f);
            Condition(jumpToClimb, AnimatorConditionMode.If, "climbing");

            AnimatorStateTransition airToGround = Transition(machine, airborneState, locomotion, 0.15f);
            Condition(airToGround, AnimatorConditionMode.If, "grounded");
            Condition(airToGround, AnimatorConditionMode.IfNot, "climbing");
            AnimatorStateTransition airToClimb = Transition(machine, airborneState, climbState, 0.12f);
            Condition(airToClimb, AnimatorConditionMode.If, "climbing");

            AnimatorStateTransition climbToGround = Transition(machine, climbState, locomotion, 0.15f);
            Condition(climbToGround, AnimatorConditionMode.IfNot, "climbing");
            Condition(climbToGround, AnimatorConditionMode.If, "grounded");
            AnimatorStateTransition climbToAir = Transition(machine, climbState, airborneState, 0.12f);
            Condition(climbToAir, AnimatorConditionMode.IfNot, "climbing");
            Condition(climbToAir, AnimatorConditionMode.IfNot, "grounded");

            AnimatorStateTransition attackToGround = Transition(machine, attackState, locomotion, 0.12f, true);
            Condition(attackToGround, AnimatorConditionMode.If, "grounded");
            Condition(attackToGround, AnimatorConditionMode.IfNot, "climbing");
            AnimatorStateTransition attackToAir = Transition(machine, attackState, airborneState, 0.12f, true);
            Condition(attackToAir, AnimatorConditionMode.IfNot, "grounded");
            Condition(attackToAir, AnimatorConditionMode.IfNot, "climbing");
            AnimatorStateTransition attackToClimb = Transition(machine, attackState, climbState, 0.12f, true);
            Condition(attackToClimb, AnimatorConditionMode.If, "climbing");

            EditorUtility.SetDirty(controller);
        }

        /// <summary>Добавляет врагу idle/walk blend и отдельный bite, не меняя интервал его атаки.</summary>
        private static void RebuildEnemyController(
            AnimatorController controller,
            AnimationClip idle,
            AnimationClip walk,
            AnimationClip attack)
        {
            AnimatorStateMachine machine = ResetController(controller);
            controller.parameters = new[]
            {
                Parameter("moveZ", AnimatorControllerParameterType.Float),
                Parameter("locomotionSpeed", AnimatorControllerParameterType.Float, 1f),
                Parameter("attack", AnimatorControllerParameterType.Trigger),
            };
            AnimatorState locomotion = State(
                machine, "Locomotion", CreateEnemyLocomotionTree(controller, idle, walk), new Vector2(300f, 0f));
            locomotion.speedParameterActive = true;
            locomotion.speedParameter = "locomotionSpeed";
            AnimatorState attackState = State(machine, "Attack", attack, new Vector2(300f, 180f));
            machine.defaultState = locomotion;

            AnimatorStateTransition anyAttack = Transition(machine, null, attackState, 0.08f);
            Condition(anyAttack, AnimatorConditionMode.If, "attack");
            Transition(machine, attackState, locomotion, 0.12f, true);
            EditorUtility.SetDirty(controller);
        }

        private static AnimatorControllerParameter Parameter(
            string name,
            AnimatorControllerParameterType type,
            float defaultFloat = 0f,
            bool defaultBool = false)
        {
            return new AnimatorControllerParameter
            {
                name = name,
                type = type,
                defaultFloat = defaultFloat,
                defaultBool = defaultBool,
            };
        }

        private static AnimatorState State(
            AnimatorStateMachine machine,
            string name,
            Motion motion,
            Vector2 position)
        {
            AnimatorState state = machine.AddState(name, position);
            state.motion = motion;
            state.speed = 1f;
            return state;
        }

        private static AnimatorStateTransition Transition(
            AnimatorStateMachine machine,
            AnimatorState source,
            AnimatorState destination,
            float duration,
            bool hasExitTime = false,
            float exitTime = 1f)
        {
            AnimatorStateTransition transition = source != null
                ? source.AddTransition(destination)
                : machine.AddAnyStateTransition(destination);
            transition.hasExitTime = hasExitTime;
            transition.exitTime = exitTime;
            transition.hasFixedDuration = true;
            transition.duration = duration;
            transition.offset = 0f;
            transition.canTransitionToSelf = false;
            return transition;
        }

        private static void Condition(
            AnimatorStateTransition transition,
            AnimatorConditionMode mode,
            string parameter,
            float threshold = 0f)
        {
            transition.AddCondition(mode, threshold, parameter);
        }

        /// <summary>
        /// Заменяет state machine внутри того же controller asset. Старые subassets удаляются после отвязки,
        /// поэтому повторный импорт не оставляет растущую кучу неиспользуемых состояний и BlendTree.
        /// </summary>
        private static AnimatorStateMachine ResetController(AnimatorController controller)
        {
            string path = AssetDatabase.GetAssetPath(controller);
            Object[] oldAssets = AssetDatabase.LoadAllAssetsAtPath(path);
            AnimatorControllerLayer layer = controller.layers.Length > 0
                ? controller.layers[0]
                : new AnimatorControllerLayer();

            var machine = new AnimatorStateMachine
            {
                name = "Base Layer",
                hideFlags = HideFlags.HideInHierarchy,
            };
            AssetDatabase.AddObjectToAsset(machine, controller);
            layer.name = "Base Layer";
            layer.stateMachine = machine;
            layer.defaultWeight = 1f;
            controller.layers = new[] { layer };
            controller.parameters = new AnimatorControllerParameter[0];

            for (int i = 0; i < oldAssets.Length; i++)
            {
                Object old = oldAssets[i];
                if (old == null || old == controller || old == machine) continue;
                if (old is AnimatorStateMachine || old is AnimatorState || old is AnimatorStateTransition ||
                    old is AnimatorTransition || old is BlendTree)
                    Object.DestroyImmediate(old, true);
            }

            return machine;
        }
    }
}
