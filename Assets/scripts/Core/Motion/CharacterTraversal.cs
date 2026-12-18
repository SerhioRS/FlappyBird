using System;
using UnityEngine;

namespace Game.Core.Motion
{
    /// <summary>Настройки физики прыжка и лазанья, общие для всех выдач одного префаба.</summary>
    [Serializable]
    public sealed class CharacterTraversalSettings
    {
        [Tooltip("Высота прыжка в единицах мира при стандартной гравитации.")]
        [Min(0.1f)] public float jumpHeight = 1.15f;

        [Tooltip("Скорость подъёма и спуска по лестнице в единицах мира в секунду.")]
        [Min(0.1f)] public float climbSpeed = 2f;

        [Tooltip("Дистанция луча вниз от контрольной точки до поверхности.")]
        [Min(0.05f)] public float groundCheckDistance = 0.12f;

        [Tooltip("Радиус поиска лестницы вокруг персонажа.")]
        [Min(0.1f)] public float ladderSearchRadius = 0.85f;

        [Tooltip("Слои поверхностей, на которых разрешён прыжок. Собственные и другие Rigidbody игнорируются.")]
        public LayerMask groundMask = 1;
    }

    /// <summary>
    /// Физика вертикального перемещения персонажа без Root Motion. Горизонтальное движение остаётся у
    /// PlayerMovement и следования; этот класс добавляет прыжок, проверку земли и кинематическое лазанье.
    /// </summary>
    /// <remarks>
    /// Ввод приходит до <see cref="Tick"/>, поэтому нажатие не зависит от порядка Animator и отрисовки.
    /// Небольшие буфер прыжка и coyote time сглаживают контакт с землёй, но не меняют горизонтальную скорость.
    /// </remarks>
    public sealed class CharacterTraversal
    {
        private const float JumpBufferDuration = 0.12f;
        private const float CoyoteDuration = 0.12f;
        private const float GroundedVerticalTolerance = 0.08f;
        private const float GroundProbeSkin = 0.06f;
        private const float LadderExitTolerance = 0.025f;
        private const int MaxGroundHits = 16;
        private const int MaxLadderHits = 16;

        private readonly Rigidbody _body;
        private readonly Collider _collider;
        private readonly Action<Vector3> _faceTarget;
        private readonly CharacterTraversalSettings _settings;
        private readonly RaycastHit[] _groundHits = new RaycastHit[MaxGroundHits];
        private readonly Collider[] _ladderHits = new Collider[MaxLadderHits];

        private bool _jumpHeld;
        private bool _interactHeld;
        private bool _hasControl;
        private float _climbAxis;
        private float _jumpBuffer;
        private float _coyoteRemaining;
        private bool _grounded;
        private bool _climbing;
        private Ladder _ladder;
        private bool _previousKinematic;
        private bool _previousGravity;

        /// <summary>Событие одного успешного прыжка; представление подписывается на него для Trigger.</summary>
        public event Action Jumped;

        /// <summary>Создаёт обработчик для тела и его основного collider.</summary>
        /// <param name="body">Динамическое тело персонажа.</param>
        /// <param name="collider">Коллайдер, который нужно исключить из проверки земли.</param>
        /// <param name="faceTarget">Ограниченный поворот к лестнице с учётом ориентации модели.</param>
        /// <param name="settings">Настройки из префаба; null заменяется значениями по умолчанию.</param>
        public CharacterTraversal(Rigidbody body, Collider collider, Action<Vector3> faceTarget, CharacterTraversalSettings settings = null)
        {
            _body = body;
            _collider = collider;
            _faceTarget = faceTarget;
            _settings = settings ?? new CharacterTraversalSettings();
        }

        /// <summary>Есть ли под ногами подходящая статическая поверхность.</summary>
        public bool IsGrounded => _grounded;

        /// <summary>Удерживается ли персонаж на лестнице.</summary>
        public bool IsClimbing => _climbing;

        /// <summary>Текущая вертикальная скорость для представления и диагностики.</summary>
        public float VerticalSpeed => _body != null ? _body.linearVelocity.y : 0f;

        /// <summary>Знак и величина команды подъёма; ноль удерживает клип лазанья на текущем кадре.</summary>
        public float ClimbAxis => _climbing ? _climbAxis : 0f;

        /// <summary>
        /// Сохраняет кнопки и обнаруживает их передний фронт. Повторный FixedUpdate с зажатой кнопкой не
        /// создаёт второй прыжок и не переключает лестницу повторно.
        /// </summary>
        public void SetInput(bool jumpHeld, bool interactHeld, float climbAxis)
        {
            bool jumpPressed = jumpHeld && !_jumpHeld;
            bool interactPressed = interactHeld && !_interactHeld;
            _jumpHeld = jumpHeld;
            _interactHeld = interactHeld;
            _climbAxis = Mathf.Clamp(climbAxis, -1f, 1f);
            _hasControl = true;

            if (jumpPressed) _jumpBuffer = JumpBufferDuration;
            if (interactPressed) ToggleLadder();
        }

        /// <summary>Отпускает лестницу и очищает буферы при потере управления или возврате в пул.</summary>
        public void ReleaseControl()
        {
            _hasControl = false;
            _jumpHeld = false;
            _interactHeld = false;
            _climbAxis = 0f;
            _jumpBuffer = 0f;
            if (_climbing) Detach(false);
        }

        /// <summary>Полностью сбрасывает временное состояние без публикации игровых событий.</summary>
        public void Reset()
        {
            ReleaseControl();
            _grounded = false;
            _coyoteRemaining = 0f;
        }

        /// <summary>Выполняет один физический шаг вертикального движения.</summary>
        public void Tick(float deltaTime)
        {
            if (_body == null || deltaTime <= 0f) return;

            if (!_hasControl && _climbing)
            {
                Detach(false);
            }

            if (_climbing)
            {
                TickClimbing(deltaTime);
                return;
            }

            _jumpBuffer = Mathf.Max(0f, _jumpBuffer - deltaTime);
            UpdateGrounded(deltaTime);

            if (_jumpBuffer > 0f && (_grounded || _coyoteRemaining > 0f))
            {
                Jump();
            }
        }

        /// <summary>Переключает захват ближайшей лестницы по переднему фронту Interact.</summary>
        private void ToggleLadder()
        {
            if (_climbing)
            {
                Detach(false);
                return;
            }

            if (TryFindLadder(out Ladder ladder)) Attach(ladder);
        }

        /// <summary>Обновляет контакт с землёй и время, в течение которого ещё разрешён прыжок.</summary>
        private void UpdateGrounded(float deltaTime)
        {
            Vector3 velocity = _body.linearVelocity;
            bool touching = velocity.y <= GroundedVerticalTolerance && CheckGround();
            if (touching)
            {
                _grounded = true;
                _coyoteRemaining = CoyoteDuration;
            }
            else
            {
                _grounded = false;
                _coyoteRemaining = Mathf.Max(0f, _coyoteRemaining - deltaTime);
            }
        }

        /// <summary>Ищет статическую поверхность вниз от нижней грани основного collider.</summary>
        private bool CheckGround()
        {
            // У prefab корень находится около стоп, а BoxCollider имеет собственный center. Старый фиксированный
            // origin на +0.12 мог считать землю на расстоянии до 0.32 ещё до касания. Теперь допуск задаётся
            // от фактической нижней грани, а собственный collider и все дочерние colliders исключаются.
            float bottomY = _collider != null ? _collider.bounds.min.y : _body.position.y;
            var origin = new Vector3(_body.position.x, bottomY + GroundProbeSkin, _body.position.z);
            float distance = GroundProbeSkin + Mathf.Max(0.05f, _settings.groundCheckDistance);
            int mask = _settings.groundMask.value != 0
                ? _settings.groundMask.value
                : Physics.DefaultRaycastLayers;
            int count = Physics.RaycastNonAlloc(
                origin,
                Vector3.down,
                _groundHits,
                distance,
                mask,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = _groundHits[i];
                Collider hitCollider = hit.collider;
                if (hitCollider == null || hitCollider == _collider) continue;
                if (hitCollider.transform.IsChildOf(_body.transform)) continue;

                // Союзники и противники не должны превращаться в платформу для прыжка. Статическая геометрия
                // уровня обычно не имеет Rigidbody и проходит эту проверку.
                if (hitCollider.attachedRigidbody != null) continue;
                if (hit.normal.y < 0.45f) continue;
                return true;
            }

            return false;
        }

        /// <summary>Применяет импульс вверх и публикует ровно одно событие для анимации.</summary>
        private void Jump()
        {
            float gravity = Mathf.Abs(Physics.gravity.y);
            if (gravity < 0.01f) gravity = 9.81f;
            float jumpSpeed = Mathf.Sqrt(2f * gravity * Mathf.Max(0.1f, _settings.jumpHeight));

            Vector3 velocity = _body.linearVelocity;
            velocity.y = jumpSpeed;
            _body.linearVelocity = velocity;
            _grounded = false;
            _coyoteRemaining = 0f;
            _jumpBuffer = 0f;
            Jumped?.Invoke();
        }

        /// <summary>Ищет ближайшую доступную лестницу без выделения массива на каждом шаге.</summary>
        private bool TryFindLadder(out Ladder nearest)
        {
            nearest = null;
            float radius = Mathf.Max(0.1f, _settings.ladderSearchRadius);
            Vector3 center = _body.position + Vector3.up * 0.35f;
            int count = Physics.OverlapSphereNonAlloc(
                center, radius, _ladderHits, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            float nearestDistance = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                Collider hit = _ladderHits[i];
                if (hit == null) continue;
                Ladder candidate = hit.GetComponentInParent<Ladder>();
                if (candidate == null || !candidate.IsWithinReach(_body.position, radius)) continue;

                Vector3 target = candidate.GetClimbPosition(_body.position);
                target.y = _body.position.y;
                float distance = (target - _body.position).sqrMagnitude;
                if (distance >= nearestDistance) continue;
                nearestDistance = distance;
                nearest = candidate;
            }

            return nearest != null;
        }

        /// <summary>Переводит тело в кинематический режим и закрепляет его на плоскости лестницы.</summary>
        private void Attach(Ladder ladder)
        {
            if (ladder == null || _climbing) return;

            _ladder = ladder;
            _climbing = true;
            _grounded = false;
            _coyoteRemaining = 0f;
            _jumpBuffer = 0f;
            _previousKinematic = _body.isKinematic;
            _previousGravity = _body.useGravity;
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            _body.isKinematic = true;
            _body.useGravity = false;
            SnapToLadder();
            _faceTarget?.Invoke(ladder.transform.position);
        }

        /// <summary>Перемещает персонажа по локальным осям лестницы и обрабатывает выход или прыжок.</summary>
        private void TickClimbing(float deltaTime)
        {
            if (_ladder == null)
            {
                Detach(false);
                return;
            }

            if (_jumpBuffer > 0f)
            {
                Detach(true);
                return;
            }

            _jumpBuffer = Mathf.Max(0f, _jumpBuffer - deltaTime);
            float bottom = _ladder.BottomY;
            float top = Mathf.Max(bottom, _ladder.TopY);
            float proposedY = _body.position.y +
                              _climbAxis * Mathf.Max(0.1f, _settings.climbSpeed) * deltaTime;

            // Верхний сход возможен только к явно назначенной точке на площадке. Иначе персонаж остаётся на
            // верхней перекладине и может спрыгнуть или нажать Interact, а не телепортируется в пустоту.
            if (_climbAxis > 0f && proposedY >= top - LadderExitTolerance &&
                _ladder.TryGetTopExit(out Vector3 topExit))
            {
                Ladder ladder = _ladder;
                Detach(false, topExit);
                _faceTarget?.Invoke(topExit - ladder.Outward);
                return;
            }

            if (_climbAxis < 0f && proposedY <= bottom + LadderExitTolerance)
            {
                Ladder ladder = _ladder;
                Vector3 bottomExit = ladder.GetBottomExitPosition(_body.position);
                Detach(false, bottomExit);
                _faceTarget?.Invoke(bottomExit + ladder.Outward);
                return;
            }

            float y = Mathf.Clamp(proposedY, bottom, top);
            Vector3 target = _ladder.GetClimbPosition(_body.position);
            target.y = y;
            _body.MovePosition(target);
            _faceTarget?.Invoke(_ladder.transform.position);
        }

        /// <summary>Возвращает телу прежний режим и при прыжке направляет импульс от лестницы.</summary>
        private void Detach(bool jump, Vector3? exitPosition = null)
        {
            Ladder ladder = _ladder;
            _climbing = false;
            _ladder = null;
            _grounded = false;
            _coyoteRemaining = 0f;
            _jumpBuffer = 0f;

            if (_body == null) return;
            _body.isKinematic = _previousKinematic;
            _body.useGravity = _previousGravity;
            if (exitPosition.HasValue) _body.position = exitPosition.Value;

            Vector3 velocity = Vector3.zero;
            if (jump)
            {
                float gravity = Mathf.Abs(Physics.gravity.y);
                if (gravity < 0.01f) gravity = 9.81f;
                velocity.y = Mathf.Sqrt(2f * gravity * Mathf.Max(0.1f, _settings.jumpHeight));
                if (ladder != null)
                {
                    Vector3 outward = ladder.Outward;
                    outward.y = 0f;
                    velocity += outward.normalized * Mathf.Max(0.1f, _settings.climbSpeed);
                }
            }

            _body.linearVelocity = velocity;
            if (jump) Jumped?.Invoke();
        }

        /// <summary>Выравнивает горизонтальную позицию по лестнице без изменения текущей высоты.</summary>
        private void SnapToLadder()
        {
            if (_ladder == null || _body == null) return;
            Vector3 target = _ladder.GetClimbPosition(_body.position);
            target.y = _body.position.y;
            _body.MovePosition(target);
        }
    }
}
