using UnityEngine;

namespace Game.Core.Motion
{
    /// <summary>
    /// Область лазанья, которую персонаж находит физическим overlap. Локальная ось Z направлена от плоскости
    /// лестницы к подходящему персонажу; ось X задаёт ширину, а Collider ограничивает нижнюю и верхнюю точки.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class Ladder : MonoBehaviour
    {
        /// <summary>Ширина полезной области в локальных единицах.</summary>
        [SerializeField, Min(0.1f)] private float _width = 0.9f;

        /// <summary>Расстояние от плоскости лестницы до центра персонажа вдоль локальной оси Z.</summary>
        [SerializeField, Min(0f)] private float _climbOffset = 0.42f;

        /// <summary>Collider области; может быть trigger, чтобы не мешать подходу к лестнице.</summary>
        [SerializeField] private Collider _bounds;

        /// <summary>Точка на верхней площадке. Без неё автоматический сход наверх не выполняется.</summary>
        [SerializeField] private Transform _topExit;

        /// <summary>Точка на земле перед нижней ступенью; необязательна для обычной лестницы.</summary>
        [SerializeField] private Transform _bottomExit;

        /// <summary>Направление от лестницы к персонажу в мировых координатах.</summary>
        public Vector3 Outward => transform.forward;

        /// <summary>Нижняя граница области лазанья.</summary>
        public float BottomY => Bounds.min.y;

        /// <summary>Верхняя граница области лазанья.</summary>
        public float TopY => Bounds.max.y;

        /// <summary>Границы области, кэширующие collider только при обращении к компоненту.</summary>
        public Bounds Bounds
        {
            get
            {
                if (_bounds == null) _bounds = GetComponent<Collider>();
                return _bounds != null
                    ? _bounds.bounds
                    : new Bounds(transform.position, new Vector3(_width, 2f, 0.2f));
            }
        }

        /// <summary>Возвращает точку удержания на лестнице с сохранением высоты переданной позиции.</summary>
        public Vector3 GetClimbPosition(Vector3 worldPosition)
        {
            Vector3 local = transform.InverseTransformPoint(worldPosition);
            local.x = Mathf.Clamp(local.x, -_width * 0.5f, _width * 0.5f);
            local.z = _climbOffset;
            return transform.TransformPoint(local);
        }

        /// <summary>Есть ли явно размещённая точка схода на верхнюю площадку.</summary>
        public bool HasTopExit => _topExit != null;

        /// <summary>Возвращает точку верхнего схода, не выдумывая платформу там, где её нет.</summary>
        public bool TryGetTopExit(out Vector3 worldPosition)
        {
            worldPosition = _topExit != null ? _topExit.position : default;
            return _topExit != null;
        }

        /// <summary>Возвращает точку нижнего схода либо безопасную точку перед текущей позицией.</summary>
        public Vector3 GetBottomExitPosition(Vector3 worldPosition)
        {
            if (_bottomExit != null) return _bottomExit.position;

            Vector3 local = transform.InverseTransformPoint(worldPosition);
            local.x = Mathf.Clamp(local.x, -_width * 0.5f, _width * 0.5f);
            local.z = _climbOffset + 0.2f;
            Vector3 result = transform.TransformPoint(local);
            result.y = BottomY;
            return result;
        }

        /// <summary>Проверяет, находится ли персонаж в вертикальном диапазоне и рядом с полезной областью.</summary>
        public bool IsWithinReach(Vector3 worldPosition, float extraRadius)
        {
            Bounds bounds = Bounds;
            bounds.Expand(new Vector3(extraRadius * 2f, extraRadius * 2f, extraRadius * 2f));
            if (!bounds.Contains(worldPosition)) return false;

            Vector3 target = GetClimbPosition(worldPosition);
            target.y = worldPosition.y;
            Vector3 offset = target - worldPosition;
            offset.y = 0f;
            return offset.sqrMagnitude <= extraRadius * extraRadius;
        }

        /// <summary>Заполняет ссылку на collider при добавлении компонента в Inspector.</summary>
        private void Reset()
        {
            _bounds = GetComponent<Collider>();
        }

        /// <summary>Не даёт отрицательной ширине или расстояния попасть в расчёт через Inspector.</summary>
        private void OnValidate()
        {
            _width = Mathf.Max(0.1f, _width);
            _climbOffset = Mathf.Max(0f, _climbOffset);
            if (_bounds == null) _bounds = GetComponent<Collider>();
        }

        /// <summary>Показывает плоскость хвата и направление выхода из лестницы в Scene View.</summary>
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.9f);
            Gizmos.DrawWireCube(Bounds.center, Bounds.size);
            Gizmos.DrawLine(transform.position, transform.position + Outward * Mathf.Max(0.5f, _climbOffset));
            if (_topExit != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(_topExit.position, 0.18f);
                Gizmos.DrawLine(new Vector3(transform.position.x, TopY, transform.position.z), _topExit.position);
            }
            if (_bottomExit != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(_bottomExit.position, 0.18f);
            }
        }
    }
}
