using UnityEngine;

namespace Game.Units
{
    /// <summary>
    /// Накладывает процедурную походку на скелет бойца поверх позы <see cref="Animator"/>. Позволяет
    /// показывать шаг вперёд и назад без отдельных клипов: Animator продолжает проигрывать покой или стрейф,
    /// а ноги, бёдра и корпус получают дополнительное движение.
    /// </summary>
    /// <remarks>
    /// Кости и направление взгляда модели читаются один раз при создании по позе префаба, поэтому поправка
    /// <c>_modelYawOffset</c> не влияет на расчёт. Запись выполняется в <c>LateUpdate</c> владельца — уже
    /// после вычисления анимации, поэтому не конфликтует с клипами и не накапливается между кадрами.
    /// </remarks>
    public sealed class UnitLocomotion
    {
        /// <summary>Время плавного включения и выключения походки в секундах.</summary>
        private const float WeightBlendTime = 0.16f;

        /// <summary>
        /// Доля продольной скорости, ниже которой походка не включается: при чистом стрейфе ноги двигает
        /// клип Animator.
        /// </summary>
        private const float MinForwardShare = 0.5f;
        /// <summary>Доля продольной скорости, при которой походка работает в полную силу.</summary>
        private const float MaxForwardShare = 0.8f;

        /// <summary>Амплитуда вертикального покачивания бёдер в единицах мира.</summary>
        private const float HipsBob = 0.028f;
        /// <summary>Амплитуда поперечного смещения бёдер в единицах мира.</summary>
        private const float HipsSway = 0.018f;
        /// <summary>Максимальный доворот грудной клетки вокруг вертикали в градусах.</summary>
        private const float ChestTwist = 3f;
        /// <summary>Максимальный наклон корпуса в градусах.</summary>
        private const float Lean = 5f;
        /// <summary>Доля компенсации поворота стопы, удерживающая подошву ближе к земле.</summary>
        private const float FootCompensation = 0.8f;
        /// <summary>Минимальная частота полного цикла шагов в секунду.</summary>
        private const float MinCadence = 1.2f;
        /// <summary>Максимальная частота полного цикла шагов в секунду.</summary>
        private const float MaxCadence = 2.2f;
        /// <summary>Порог продольной скорости, ниже которого направление шага не меняется.</summary>
        private const float DirectionThreshold = 0.08f;

        /// <summary>Корень модели: его поворот задаёт текущую ориентацию в мире.</summary>
        private readonly Transform _root;
        /// <summary>Бёдра: получают покачивание и поперечное смещение поверх клипа.</summary>
        private readonly Transform _hips;
        /// <summary>Позвоночник: получает наклон в сторону движения.</summary>
        private readonly Transform _spine;
        /// <summary>Грудная клетка: получает небольшой доворот в такт шагам.</summary>
        private readonly Transform _chest;
        /// <summary>Бедро и колено левой ноги.</summary>
        private readonly Transform _leftUpperLeg;
        private readonly Transform _leftLowerLeg;
        /// <summary>Бедро и колено правой ноги.</summary>
        private readonly Transform _rightUpperLeg;
        private readonly Transform _rightLowerLeg;
        /// <summary>Стопы для компенсации наклона голени.</summary>
        private readonly Transform _leftFoot;
        private readonly Transform _rightFoot;

        /// <summary>Направление взгляда модели в локальных осях корня, снятое с позы префаба.</summary>
        private Vector3 _forwardLocal;
        /// <summary>Направление вправо в локальных осях корня, снятое с позы префаба.</summary>
        private Vector3 _rightLocal;

        /// <summary>Размах бедра в градусах при полном весе походки.</summary>
        private readonly float _legSwing;
        /// <summary>Максимальный сгиб колена в градусах.</summary>
        private readonly float _kneeBend;

        /// <summary>Фаза цикла шагов в радианах.</summary>
        private float _phase;
        /// <summary>Текущий вес походки от 0 до 1.</summary>
        private float _weight;
        /// <summary>Направление шага: 1 — вперёд, −1 — назад.</summary>
        private float _direction = 1f;

        /// <summary>Истина, если скелет Humanoid найден и походку можно накладывать.</summary>
        public bool Ready { get; private set; }

        /// <summary>
        /// Сбрасывает фазу и вес перед новой выдачей из пула, чтобы боец не начинал движение с середины
        /// шага прошлой жизни.
        /// </summary>
        public void Reset()
        {
            _weight = 0f;
            _phase = 0f;
            _direction = 1f;
        }

        /// <summary>
        /// Направление взгляда модели в мировых осях без высоты. Используется владельцем, чтобы отделить
        /// движение вперёд и назад от бокового.
        /// </summary>
        public Vector3 Forward
        {
            get
            {
                if (_root == null) return Vector3.forward;
                if (!Ready) return _root.forward;

                Vector3 forward = _root.TransformDirection(_forwardLocal);
                forward.y = 0f;
                return forward.sqrMagnitude > 0.0001f ? forward.normalized : _root.forward;
            }
        }

        /// <summary>
        /// Находит кости и запоминает ориентацию модели. При отсутствии Humanoid-скелета объект остаётся
        /// неготовым и не влияет на анимацию.
        /// </summary>
        /// <param name="animator">Аниматор модели, чьи кости получают процедурное движение.</param>
        /// <param name="legSwingDegrees">Размах бедра в градусах.</param>
        /// <param name="kneeBendDegrees">Максимальный сгиб колена в градусах.</param>
        public UnitLocomotion(Animator animator, float legSwingDegrees, float kneeBendDegrees)
        {
            _legSwing = Mathf.Max(0f, legSwingDegrees);
            _kneeBend = Mathf.Max(0f, kneeBendDegrees);

            if (animator == null) return;

            _root = animator.transform;
            _hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            _spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            _chest = animator.GetBoneTransform(HumanBodyBones.Chest);

            _leftUpperLeg = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            _leftLowerLeg = animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            _leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            _rightUpperLeg = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            _rightLowerLeg = animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            _rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);

            if (_hips == null || _leftUpperLeg == null || _rightUpperLeg == null ||
                _leftLowerLeg == null || _rightLowerLeg == null)
            {
                return;
            }

            // Ориентация берётся из позы префаба, а не из корня: у модели может быть своя поправка
            // направления, задаваемая _modelYawOffset. Ось «вправо» — от левого бедра к правому.
            Vector3 right = _rightUpperLeg.position - _leftUpperLeg.position;
            right.y = 0f;

            if (right.sqrMagnitude < 0.0001f)
                return;

            right.Normalize();

            Vector3 forward = Vector3.Cross(right, Vector3.up);
            forward.y = 0f;

            if (forward.sqrMagnitude < 0.0001f)
                return;

            _forwardLocal = _root.InverseTransformDirection(forward.normalized);
            _rightLocal = _root.InverseTransformDirection(right);
            Ready = true;
        }

        /// <summary>
        /// Обновляет фазу шагов и накладывает движение на кости. Вызывается после Animator, чтобы изменения
        /// попадали в кадр и не переносились на следующую позу.
        /// </summary>
        /// <param name="deltaTime">Прошедшие секунды кадра.</param>
        /// <param name="forwardSpeed">Продольная скорость, нормированная к скорости движения: −1…1.</param>
        /// <param name="sideSpeed">Поперечная скорость, нормированная к скорости движения: −1…1.</param>
        public void Tick(float deltaTime, float forwardSpeed, float sideSpeed)
        {
            if (!Ready || deltaTime <= 0f) return;

            float absForward = Mathf.Abs(forwardSpeed);
            float speed = absForward + Mathf.Abs(sideSpeed);
            float forwardShare = speed > 0.0001f ? absForward / speed : 0f;
            float speedRatio = Mathf.Clamp01(absForward);

            // Походка работает, только когда движение преимущественно продольное. При стрейфе и диагонали
            // ноги оставляем клипу, иначе шаги удваиваются.
            float share = Mathf.InverseLerp(MinForwardShare, MaxForwardShare, forwardShare);
            float targetWeight = Mathf.SmoothStep(0f, 1f, share) * speedRatio;

            _weight = Mathf.MoveTowards(_weight, targetWeight, deltaTime / WeightBlendTime);
            if (_weight <= 0.0001f) return;

            if (absForward > DirectionThreshold)
                _direction = forwardSpeed >= 0f ? 1f : -1f;

            // Походка назад — та же последовательность шагов с обратным ходом фазы.
            float cadence = Mathf.Lerp(MinCadence, MaxCadence, speedRatio);
            _phase += _direction * cadence * Mathf.PI * 2f * deltaTime;
            _phase = Mathf.Repeat(_phase, Mathf.PI * 2f);

            float stride = Mathf.Lerp(0.55f, 1f, speedRatio) * _weight;
            float sin = Mathf.Sin(_phase);
            float cos = Mathf.Cos(_phase);

            // Положительный угол вокруг оси «вправо» отводит ногу назад. Шаг вперёд — отрицательные углы.
            float leftThigh = -_legSwing * stride * sin;
            float rightThigh = -leftThigh;
            // Колено сгибается только в фазе переноса, когда нога идёт над землёй.
            float leftKnee = _kneeBend * stride * Mathf.Clamp01(cos * _direction);
            float rightKnee = _kneeBend * stride * Mathf.Clamp01(-cos * _direction);

            Vector3 rightAxis = _root.TransformDirection(_rightLocal);
            rightAxis.y = 0f;
            if (rightAxis.sqrMagnitude < 0.0001f) return;
            rightAxis.Normalize();

            // Бёдра опускаются, когда ноги расставлены, и поднимаются в момент прохождения опорной ноги.
            float bob = HipsBob * stride * (0.5f - 0.5f * Mathf.Cos(2f * _phase));
            _hips.position += Vector3.down * bob;
            _hips.position += rightAxis * (HipsSway * stride * sin * _direction);

            RotateBone(_spine, rightAxis, -Lean * stride * _direction);
            RotateBone(_chest, Vector3.up, ChestTwist * stride * sin);

            RotateBone(_leftUpperLeg, rightAxis, leftThigh);
            RotateBone(_rightUpperLeg, rightAxis, rightThigh);
            RotateBone(_leftLowerLeg, rightAxis, leftKnee);
            RotateBone(_rightLowerLeg, rightAxis, rightKnee);

            // Стопа возвращается к горизонтали относительно суммарного поворота ноги.
            RotateBone(_leftFoot, rightAxis, -(leftThigh + leftKnee) * FootCompensation);
            RotateBone(_rightFoot, rightAxis, -(rightThigh + rightKnee) * FootCompensation);
        }

        /// <summary>Поворачивает кость вокруг её сустава, не накапливая поворот между кадрами.</summary>
        /// <param name="bone">Кость, которую двигает походка.</param>
        /// <param name="axis">Мировая ось вращения.</param>
        /// <param name="degrees">Угол в градусах относительно текущей позы.</param>
        private static void RotateBone(Transform bone, Vector3 axis, float degrees)
        {
            if (bone == null || Mathf.Approximately(degrees, 0f)) return;

            bone.rotation = Quaternion.AngleAxis(degrees, axis) * bone.rotation;
        }
    }
}
