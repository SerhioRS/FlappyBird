using System.Collections.Generic;
using UnityEngine;

namespace Game.Core.Presentation
{
    /// <summary>
    /// Общий контракт анимации персонажей. Игровая логика передаёт нормированное движение, вертикальное
    /// состояние и команды атаки, а соответствие параметров состояниям задаётся в Animator Controller.
    /// </summary>
    /// <remarks>
    /// Класс не двигает кости и не управляет физикой. Root Motion отключён в префабах: перемещение остаётся
    /// у Rigidbody, а Animator только выбирает и смешивает клипы. Один адаптер используется Unit и Enemy.
    /// Отсутствующие параметры старого контроллера игнорируются, поэтому смена ассетов не приводит к спаму
    /// ошибок до первого импорта новых клипов.
    /// </remarks>
    public sealed class CharacterAnimation
    {
        private static readonly int MoveXHash = Animator.StringToHash("moveX");
        private static readonly int MoveZHash = Animator.StringToHash("moveZ");
        private static readonly int LocomotionSpeedHash = Animator.StringToHash("locomotionSpeed");
        private static readonly int AttackHash = Animator.StringToHash("attack");
        private static readonly int MeleeAttackHash = Animator.StringToHash("meleeAttack");
        private static readonly int JumpHash = Animator.StringToHash("jump");
        private static readonly int GroundedHash = Animator.StringToHash("grounded");
        private static readonly int ClimbingHash = Animator.StringToHash("climbing");
        private static readonly int ClimbSpeedHash = Animator.StringToHash("climbSpeed");
        private static readonly int VerticalSpeedHash = Animator.StringToHash("verticalSpeed");
        private static readonly int AttackStateHash = Animator.StringToHash("Attack");
        private static readonly int MeleeAttackStateHash = Animator.StringToHash("MeleeAttack");

        private readonly Animator _animator;
        private readonly HashSet<int> _parameters = new();
        private RuntimeAnimatorController _cachedController;
        private bool _parametersInitialized;

        /// <summary>Связывает адаптер с Animator конкретного префаба.</summary>
        public CharacterAnimation(Animator animator)
        {
            _animator = animator;
        }

        /// <summary>Истина, когда Animator назначен и может принимать команды.</summary>
        private bool IsActive => _animator != null && _animator.enabled;

        /// <summary>
        /// Передаёт движение в локальных осях модели. Вектор ограничивается по длине, а не по каждой оси,
        /// поэтому диагональ не получает больший вес, чем движение прямо вперёд.
        /// </summary>
        /// <param name="move">X — вправо, Y — вперёд; ожидаемый диапазон длины 0…1.</param>
        /// <param name="playbackSpeed">Темп локомоции; ноль останавливает клип в состоянии ожидания.</param>
        public void SetLocomotion(Vector2 move, float playbackSpeed = 1f)
        {
            if (!IsActive) return;

            Vector2 clampedMove = Vector2.ClampMagnitude(move, 1f);
            SetFloat(MoveXHash, clampedMove.x);
            SetFloat(MoveZHash, clampedMove.y);
            SetFloat(LocomotionSpeedHash, Mathf.Clamp(playbackSpeed, 0f, 3f));
        }

        /// <summary>Передаёт состояние земли, лестницы и вертикальную скорость из физики.</summary>
        public void SetTraversal(bool grounded, bool climbing, float climbAxis, float verticalSpeed)
        {
            if (!IsActive) return;
            SetBool(GroundedHash, grounded);
            SetBool(ClimbingHash, climbing);
            SetFloat(ClimbSpeedHash, climbing ? Mathf.Clamp(climbAxis, -1f, 1f) : 1f);
            SetFloat(VerticalSpeedHash, climbing ? 0f : verticalSpeed);

            // Standing melee не должен остаться отложенным Trigger и выстрелить после прыжка или захвата
            // лестницы. UnitMeleeAttack применяет те же условия перед началом удара и нанесением урона.
            if (!grounded || climbing) ResetTrigger(MeleeAttackHash);
        }

        /// <summary>Запускает атаку один раз. Вызывается только при фактическом выстреле или ударе.</summary>
        public void PlayAttack()
        {
            if (IsActive) SetTrigger(AttackHash);
        }

        /// <summary>Запускает отдельный ближний бой; hitscan-выстрел этот Trigger не вызывает.</summary>
        public void PlayMeleeAttack()
        {
            if (IsActive) SetTrigger(MeleeAttackHash);
        }

        /// <summary>Идёт ли сейчас bite-состояние врага, включая входящий переход в него.</summary>
        public bool IsAttackPlaying => IsStatePlaying(AttackStateHash);

        /// <summary>Идёт ли сейчас отдельное melee-состояние бойца, включая входящий переход в него.</summary>
        public bool IsMeleeAttackPlaying => IsStatePlaying(MeleeAttackStateHash);

        /// <summary>Запускает взлёт после успешного импульса и сразу снимает состояние земли/лестницы.</summary>
        public void PlayJump()
        {
            if (!IsActive) return;
            SetBool(GroundedHash, false);
            SetBool(ClimbingHash, false);
            SetTrigger(JumpHash);
        }

        /// <summary>
        /// Включает или временно останавливает анимацию. При остановке сбрасываются отложенные команды,
        /// чтобы после отбрасывания, смерти или выдачи из пула не проигрался старый Trigger.
        /// </summary>
        public void SetEnabled(bool enabled)
        {
            if (_animator == null) return;

            if (!enabled) Reset();
            _animator.enabled = enabled;
            if (enabled) Reset();
        }

        /// <summary>Возвращает нейтральные параметры и обычный глобальный темп перед новой жизнью объекта.</summary>
        public void Reset()
        {
            if (_animator == null) return;

            ResetTrigger(AttackHash);
            ResetTrigger(MeleeAttackHash);
            ResetTrigger(JumpHash);
            SetFloat(MoveXHash, 0f);
            SetFloat(MoveZHash, 0f);
            SetFloat(LocomotionSpeedHash, 1f);
            SetBool(GroundedHash, true);
            SetBool(ClimbingHash, false);
            SetFloat(ClimbSpeedHash, 1f);
            SetFloat(VerticalSpeedHash, 0f);
            _animator.speed = 1f;
        }

        /// <summary>Проверяет current/next state без чтения клипов или записи в скелет.</summary>
        private bool IsStatePlaying(int stateHash)
        {
            if (!IsActive) return false;
            AnimatorStateInfo current = _animator.GetCurrentAnimatorStateInfo(0);
            if (current.shortNameHash == stateHash) return true;
            AnimatorStateInfo next = _animator.GetNextAnimatorStateInfo(0);
            return next.shortNameHash == stateHash;
        }

        /// <summary>Обновляет кэш имён при смене контроллера и не обращается к несуществующим параметрам.</summary>
        private bool HasParameter(int hash)
        {
            if (_animator == null) return false;
            if (!_parametersInitialized || !ReferenceEquals(_cachedController, _animator.runtimeAnimatorController))
            {
                _parameters.Clear();
                _cachedController = _animator.runtimeAnimatorController;
                AnimatorControllerParameter[] parameters = _animator.parameters;
                for (int i = 0; i < parameters.Length; i++)
                    _parameters.Add(Animator.StringToHash(parameters[i].name));
                _parametersInitialized = true;
            }

            return _parameters.Contains(hash);
        }

        private void SetFloat(int hash, float value)
        {
            if (HasParameter(hash)) _animator.SetFloat(hash, value);
        }

        private void SetBool(int hash, bool value)
        {
            if (HasParameter(hash)) _animator.SetBool(hash, value);
        }

        private void SetTrigger(int hash)
        {
            if (HasParameter(hash)) _animator.SetTrigger(hash);
        }

        private void ResetTrigger(int hash)
        {
            if (HasParameter(hash)) _animator.ResetTrigger(hash);
        }
    }
}
