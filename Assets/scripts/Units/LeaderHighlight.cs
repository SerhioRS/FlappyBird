using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Units
{
    /// <summary>
    /// Процедурная подсветка управляемого бойца: пульсирующее кольцо у ног и вращающийся ромб над головой.
    /// Объекты создаются в рантайме, поэтому не требуют изменений префаба или сцены.
    /// </summary>
    public sealed class LeaderHighlight : IDisposable
    {
        /// <summary>Число сегментов кольца выбора.</summary>
        private const int RingSegments = 48;

        private readonly GameObject _root;
        private readonly LineRenderer _ring;
        private readonly Transform _marker;
        private readonly Material _material;

        private Transform _target;
        private float _time;

        /// <summary>Создаёт скрытые объекты подсветки и материалы, общие для кольца и маркера.</summary>
        public LeaderHighlight()
        {
            _root = new GameObject("LeaderHighlight");
            _root.SetActive(false);

            _material = CreateUnlitMaterial(new Color(1f, 0.82f, 0.18f, 1f));

            _ring = CreateRing();
            _marker = CreateMarker();
        }

        /// <summary>Назначает трансформ текущего лидера; <c>null</c> скрывает подсветку.</summary>
        public void SetTarget(Transform target)
        {
            _target = target;
            bool active = _target != null && _target.gameObject.activeInHierarchy;
            if (_root.activeSelf != active) _root.SetActive(active);
        }

        /// <summary>Переносит подсветку за целью, пульсирует кольцо и вращает маркер над головой.</summary>
        public void Tick(float deltaTime, Transform target)
        {
            if (!ReferenceEquals(_target, target)) SetTarget(target);
            if (_target == null || !_root.activeSelf) return;

            _time += deltaTime;
            Vector3 position = _target.position;
            _root.transform.position = position;

            float pulse = 1f + Mathf.Sin(_time * 4f) * 0.06f;
            _ring.transform.localScale = new Vector3(pulse, 1f, pulse);
            _ring.startColor = _ring.endColor = new Color(1f, 0.82f, 0.18f, 0.75f + Mathf.Sin(_time * 4f) * 0.2f);

            float bob = 2.35f + Mathf.Sin(_time * 3f) * 0.08f;
            _marker.localPosition = new Vector3(0f, bob, 0f);
            _marker.Rotate(Vector3.up, 160f * deltaTime, Space.World);
        }

        /// <summary>Уничтожает созданные объекты и материал.</summary>
        public void Dispose()
        {
            if (_root != null) UnityEngine.Object.Destroy(_root);
            if (_material != null) UnityEngine.Object.Destroy(_material);
        }

        /// <summary>Создаёт горизонтальное кольцо линии в плоскости XZ.</summary>
        private LineRenderer CreateRing()
        {
            GameObject ringObject = new GameObject("Ring");
            ringObject.transform.SetParent(_root.transform, false);

            LineRenderer line = ringObject.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = RingSegments;
            line.widthMultiplier = 0.09f;
            line.numCornerVertices = 2;
            line.numCapVertices = 2;
            line.material = _material;
            line.startColor = line.endColor = new Color(1f, 0.82f, 0.18f, 0.9f);
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;

            const float radius = 0.62f;
            for (int i = 0; i < RingSegments; i++)
            {
                float angle = (i / (float)RingSegments) * Mathf.PI * 2f;
                line.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, 0.04f, Mathf.Sin(angle) * radius));
            }

            return line;
        }

        /// <summary>Создаёт небольшой вращающийся ромб над головой бойца.</summary>
        private Transform CreateMarker()
        {
            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name = "Marker";
            marker.transform.SetParent(_root.transform, false);
            marker.transform.localScale = new Vector3(0.16f, 0.16f, 0.16f);
            marker.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);

            Collider collider = marker.GetComponent<Collider>();
            if (collider != null)
            {
                collider.enabled = false;
                UnityEngine.Object.Destroy(collider);
            }

            MeshRenderer renderer = marker.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = _material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            return marker.transform;
        }

        /// <summary>Подбирает доступный unlit-шейдер и возвращает материал с заданным цветом.</summary>
        private static Material CreateUnlitMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Unlit/Color");

            Material material = new Material(shader);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            return material;
        }
    }
}
