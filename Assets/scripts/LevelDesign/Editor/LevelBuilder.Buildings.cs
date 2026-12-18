using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.LevelDesign.Editor
{
    /// <summary>
    /// Кварталы арены: коробки зданий с окнами, парапетами, крышными деталями, дверями и разрушениями.
    /// </summary>
    /// <remarks>
    /// Все здания строятся одним методом <see cref="CreateBuilding"/>. Силуэт и настроение задаются
    /// параметрами, поэтому набор кварталов легко расширить, не повторяя разметку окон.
    /// </remarks>
    public static partial class LevelBuilder
    {
        private enum DoorSide
        {
            None,
            North,
            South,
            West,
            East
        }

        /// <summary>Расставляет здания по кварталам вокруг проспекта и двух поперечных улиц.</summary>
        private static void BuildBuildings()
        {
            // Северо-запад: жилые коробки и двор с парковкой.
            CreateBuilding("NW_Apartment_A", new Vector2(-58f, 34f), new Vector2(32f, 16f), 18f,
                Mat("Concrete"), DoorSide.South, 0.38f, false, true);

            CreateBuilding("NW_Apartment_B", new Vector2(-62f, 52f), new Vector2(26f, 12f), 24f,
                Mat("Brick"), DoorSide.South, 0.32f, false, false);

            CreateBuilding("NW_Kiosk", new Vector2(-45f, 18f), new Vector2(8f, 6f), 4.6f,
                Mat("ConcreteDark"), DoorSide.South, 0.25f, false, false);

            // Север: длинный жилой дом за парком.
            CreateBuilding("N_Slab", new Vector2(2f, 54f), new Vector2(38f, 14f), 21f,
                Mat("ConcreteB"), DoorSide.South, 0.30f, true, false);

            // Северо-восток: торговая коробка и высотная башня с маяком.
            CreateBuilding("NE_Mall", new Vector2(62f, 18f), new Vector2(24f, 8f), 9f,
                Mat("Warehouse"), DoorSide.South, 0.55f, false, false);

            CreateBuilding("NE_Tower", new Vector2(60f, 34f), new Vector2(20f, 20f), 38f,
                Mat("Concrete"), DoorSide.West, 0.42f, false, false, true, true);

            // Юго-запад: склад с погрузочными воротами и пристройка-контора.
            CreateBuilding("SW_Warehouse", new Vector2(-60f, -28f), new Vector2(34f, 20f), 11f,
                Mat("Warehouse"), DoorSide.North, 0.22f, false, false, false, true);

            CreateBuilding("SW_Office", new Vector2(-50f, -15f), new Vector2(10f, 6f), 14f,
                Mat("ConcreteDark"), DoorSide.North, 0.28f, true, false);

            // Юго-восток: руины и маленький магазин у тротуара.
            CreateBuilding("SE_Ruin", new Vector2(62f, -30f), new Vector2(24f, 18f), 16f,
                Mat("Brick"), DoorSide.North, 0.20f, true, false);

            CreateBuilding("SE_Shop", new Vector2(52f, -15f), new Vector2(12f, 8f), 7f,
                Mat("ConcreteB"), DoorSide.North, 0.48f, false, false);
        }

        /// <summary>Одна коробка здания со всей обвязкой: окна, крыша, вход, разрушения.</summary>
        private static void CreateBuilding(
            string name,
            Vector2 center,
            Vector2 size,
            float height,
            Material wall,
            DoorSide door,
            float litRatio,
            bool ruined,
            bool rooftopTank,
            bool setback = false,
            bool antenna = false)
        {
            Transform building = CreateGroup(name, _buildingGroup);

            Box("Body", new Vector3(center.x, height * 0.5f, center.y),
                new Vector3(size.x, height, size.y), wall, building);

            // Верхняя надстройка у башни: ломает силуэт и добавляет второй уровень деталей.
            float upperHeight = 0f;
            if (setback)
            {
                upperHeight = 7f;
                Box("UpperBody", new Vector3(center.x, height + upperHeight * 0.5f, center.y),
                    new Vector3(size.x - 6f, upperHeight, size.y - 6f), wall, building);

                AddParapet(building, center, size - new Vector2(6f, 6f), height + upperHeight, wall, false);
            }

            AddParapet(building, center, size, height, wall, ruined);
            AddFacadeWindows(building, center, size, height, litRatio, ruined);
            AddFacadeDetails(building, center, size, height, wall, ruined);

            if (door != DoorSide.None) AddEntrance(building, center, size, door, ruined);
            AddRoofDetails(building, center, size, height, wall, ruined, rooftopTank);
            AddRoofRubble(building, center, size, height);

            if (setback)
            {
                AddRoofDetails(building, center, size - new Vector2(6f, 6f), height + upperHeight, wall, false, false);
            }

            if (antenna)
            {
                AddAntenna(building, center, height + upperHeight);
            }

            if (ruined)
            {
                AddRuinedDamage(building, center, size, height, wall);
            }

            Reserve(new Vector3(center.x, 0f, center.y), Mathf.Max(size.x, size.y) * 0.55f + 1f);
        }

        /// <summary>Полоса парапета по краю крыши. У руин одна сторона обрушена.</summary>
        private static void AddParapet(
            Transform parent,
            Vector2 center,
            Vector2 size,
            float height,
            Material wall,
            bool ruined)
        {
            float y = height + 0.28f;
            float thickness = 0.36f;

            var sides = new List<(Vector3 position, Vector3 size, int index)>
            {
                (new Vector3(center.x, y, center.y + size.y * 0.5f - thickness * 0.5f),
                    new Vector3(size.x, 0.56f, thickness), 0),
                (new Vector3(center.x, y, center.y - size.y * 0.5f + thickness * 0.5f),
                    new Vector3(size.x, 0.56f, thickness), 1),
                (new Vector3(center.x + size.x * 0.5f - thickness * 0.5f, y, center.y),
                    new Vector3(thickness, 0.56f, size.y - thickness * 2f), 2),
                (new Vector3(center.x - size.x * 0.5f + thickness * 0.5f, y, center.y),
                    new Vector3(thickness, 0.56f, size.y - thickness * 2f), 3)
            };

            int missingSide = ruined ? RI(0, sides.Count) : -1;

            for (int i = 0; i < sides.Count; i++)
            {
                if (i == missingSide && Chance(0.8f)) continue;
                Box("Parapet", sides[i].position, sides[i].size, wall, parent, null, false);
            }
        }

        /// <summary>Сетка окон на четырёх фасадах. Часть выбита, часть горит тёплым или холодным светом.</summary>
        private static void AddFacadeWindows(
            Transform parent,
            Vector2 center,
            Vector2 size,
            float height,
            float litRatio,
            bool ruined)
        {
            const float firstFloor = 4.5f;
            const float floorStep = 3.3f;
            const float windowWidth = 1.25f;
            const float windowHeight = 1.45f;

            int floors = Mathf.FloorToInt((height - firstFloor - 1f) / floorStep) + 1;
            if (floors <= 0) return;

            AddWindowFace(parent, center, size, height, true, floors, firstFloor, floorStep, windowWidth,
                windowHeight, litRatio, ruined);
            AddWindowFace(parent, center, size, height, false, floors, firstFloor, floorStep, windowWidth,
                windowHeight, litRatio, ruined);
            AddWindowFace(parent, center, size, height, true, floors, firstFloor, floorStep, windowWidth,
                windowHeight, litRatio, ruined, true);
            AddWindowFace(parent, center, size, height, false, floors, firstFloor, floorStep, windowWidth,
                windowHeight, litRatio, ruined, true);
        }

        private static void AddWindowFace(
            Transform parent,
            Vector2 center,
            Vector2 size,
            float height,
            bool alongX,
            int floors,
            float firstFloor,
            float floorStep,
            float windowWidth,
            float windowHeight,
            float litRatio,
            bool ruined,
            bool useNegativeSide = false)
        {
            float span = alongX ? size.x : size.y;
            int columns = Mathf.Max(1, Mathf.FloorToInt((span - 3f) / 2.7f) + 1);
            float spacing = columns > 1 ? (span - 2.4f) / (columns - 1) : 0f;
            float side = useNegativeSide ? -1f : 1f;

            float faceOffset = alongX ? size.y * 0.5f : size.x * 0.5f;
            Vector3 faceNormal = alongX
                ? new Vector3(0f, 0f, faceOffset * side)
                : new Vector3(faceOffset * side, 0f, 0f);

            for (int floor = 0; floor < floors; floor++)
            {
                float y = firstFloor + floor * floorStep;
                if (y > height - 1.4f) break;

                for (int column = 0; column < columns; column++)
                {
                    if (Chance(ruined ? 0.32f : 0.10f)) continue;

                    float offset = -span * 0.5f + 1.2f + spacing * column;
                    Vector3 position = alongX
                        ? new Vector3(center.x + offset, y, center.y + faceNormal.z + 0.035f * side)
                        : new Vector3(center.x + faceNormal.x + 0.035f * side, y, center.y + offset);

                    bool lit = Chance(litRatio);
                    if (!lit && Chance(0.55f)) continue;

                    Material material = lit
                        ? (Chance(0.18f) ? Mat("WindowCyan") : Mat("WindowWarm"))
                        : Mat("WindowDark");

                    Vector3 windowSize = alongX
                        ? new Vector3(windowWidth, windowHeight, 0.05f)
                        : new Vector3(0.05f, windowHeight, windowWidth);

                    Box("Window", position, windowSize, material, parent, null, false);
                }
            }
        }

        /// <summary>Трубы, ржавые подтёки и кондиционеры на фасадах.</summary>
        private static void AddFacadeDetails(
            Transform parent,
            Vector2 center,
            Vector2 size,
            float height,
            Material wall,
            bool ruined)
        {
            // Вертикальная водосточная труба у одного угла.
            float cornerX = center.x + size.x * 0.5f - 0.45f;
            float cornerZ = center.y + size.y * 0.5f - 0.45f;
            Cyl("DrainPipe", new Vector3(cornerX, height * 0.5f, cornerZ), 0.16f, height, Mat("MetalRust"), parent,
                false);

            // Ржавые потёки под окнами — короткие тёмные полосы на фасаде.
            int streaks = ruined ? 7 : 3;
            for (int i = 0; i < streaks; i++)
            {
                bool alongX = Chance(0.5f);
                float span = alongX ? size.x : size.y;
                float offset = R(-span * 0.5f + 1.5f, span * 0.5f - 1.5f);
                float streakHeight = R(1.2f, 3.6f);
                float y = R(3f, Mathf.Max(3.2f, height - 2f));
                float side = Chance(0.5f) ? 1f : -1f;

                Vector3 position = alongX
                    ? new Vector3(center.x + offset, y, center.y + side * (size.y * 0.5f + 0.02f))
                    : new Vector3(center.x + side * (size.x * 0.5f + 0.02f), y, center.y + offset);

                Vector3 streakSize = alongX
                    ? new Vector3(0.28f, streakHeight, 0.04f)
                    : new Vector3(0.04f, streakHeight, 0.28f);

                Box("RustStreak", position, streakSize, Mat("MetalRust"), parent, null, false);
            }

            // Кондиционеры на стене.
            int units = ruined ? 0 : RI(1, 3);
            for (int i = 0; i < units; i++)
            {
                bool alongX = Chance(0.5f);
                float span = alongX ? size.x : size.y;
                float offset = R(-span * 0.5f + 2f, span * 0.5f - 2f);
                float y = R(5f, Mathf.Max(5.5f, height - 3f));
                float side = Chance(0.5f) ? 1f : -1f;

                Vector3 position = alongX
                    ? new Vector3(center.x + offset, y, center.y + side * (size.y * 0.5f + 0.35f))
                    : new Vector3(center.x + side * (size.x * 0.5f + 0.35f), y, center.y + offset);

                Vector3 unitSize = alongX
                    ? new Vector3(1.1f, 0.7f, 0.65f)
                    : new Vector3(0.65f, 0.7f, 1.1f);

                Box("ACUnit", position, unitSize, Mat("Metal"), parent, null, false);
            }

            if (height > 16f && !ruined)
            {
                // Узкая светящаяся полоса на углу — ориентир в тёмном городе.
                Box("FacadeNeon", new Vector3(center.x + size.x * 0.5f + 0.05f, height * 0.55f, center.y),
                    new Vector3(0.08f, 3.4f, 0.5f), Mat(Chance(0.5f) ? "NeonCyan" : "NeonMagenta"), parent, null,
                    false);
            }
        }

        /// <summary>Вход с козырьком, ступенями и вывеской.</summary>
        private static void AddEntrance(Transform parent, Vector2 center, Vector2 size, DoorSide side, bool ruined)
        {
            Vector2 normal = side switch
            {
                DoorSide.North => new Vector2(0f, 1f),
                DoorSide.South => new Vector2(0f, -1f),
                DoorSide.West => new Vector2(-1f, 0f),
                _ => new Vector2(1f, 0f)
            };

            bool alongX = Mathf.Abs(normal.x) < 0.1f;
            float faceX = center.x + normal.x * (size.x * 0.5f + 0.06f);
            float faceZ = center.y + normal.y * (size.y * 0.5f + 0.06f);

            Vector3 doorSize = alongX ? new Vector3(2.6f, 2.9f, 0.12f) : new Vector3(0.12f, 2.9f, 2.6f);
            Box("Door", new Vector3(faceX, 1.45f, faceZ), doorSize, Mat("MetalDark"), parent, null, false);

            // Козырёк и две ступени.
            Vector3 awningSize = alongX ? new Vector3(3.8f, 0.18f, 1.6f) : new Vector3(1.6f, 0.18f, 3.8f);
            Vector3 awningPosition = new Vector3(
                center.x + normal.x * (size.x * 0.5f + 0.8f),
                3.35f,
                center.y + normal.y * (size.y * 0.5f + 0.8f));

            Box("Awning", awningPosition, awningSize,
                Mat(Chance(0.5f) ? "CanvasGreen" : "CanvasBrown"), parent, null, false);

            Vector3 stepSize = alongX ? new Vector3(3.6f, 0.14f, 1.1f) : new Vector3(1.1f, 0.14f, 3.6f);
            Box("Step", new Vector3(center.x + normal.x * (size.x * 0.5f + 0.55f), 0.07f,
                    center.y + normal.y * (size.y * 0.5f + 0.55f)), stepSize, Mat("ConcreteDark"), parent, null,
                false);
            Box("Step", new Vector3(center.x + normal.x * (size.x * 0.5f + 1.15f), 0.035f,
                    center.y + normal.y * (size.y * 0.5f + 1.15f)), stepSize, Mat("ConcreteDark"), parent, null,
                false);

            // Вывеска над входом. У руин она погасла и покосилась.
            if (ruined && Chance(0.5f)) return;

            Material signMaterial = Mat(Chance(0.55f) ? "NeonCyan" : "NeonMagenta");
            Vector3 signSize = alongX ? new Vector3(2.4f, 0.5f, 0.14f) : new Vector3(0.14f, 0.5f, 2.4f);
            Box("Sign", new Vector3(center.x + normal.x * (size.x * 0.5f + 0.1f), 4.1f,
                    center.y + normal.y * (size.y * 0.5f + 0.1f)), signSize, signMaterial, parent, null, false);

            if (!ruined && Chance(0.45f))
            {
                Vector3 lightPosition = new Vector3(
                    center.x + normal.x * (size.x * 0.5f + 1.1f),
                    3.1f,
                    center.y + normal.y * (size.y * 0.5f + 1.1f));

                AddPointLight("EntranceLight", lightPosition, new Color(1f, 0.62f, 0.30f), 1.8f, 10f);
            }

            // Штабель ящиков у входа добавляет масштаб и укрытие.
            if (!ruined && Chance(0.7f))
            {
                Vector3 cratePosition = new Vector3(
                    center.x + normal.x * (size.x * 0.5f + 2.4f) + (alongX ? R(-1.5f, 1.5f) : 0f),
                    0f,
                    center.y + normal.y * (size.y * 0.5f + 2.4f) + (alongX ? 0f : R(-1.5f, 1.5f)));
                AddCrateStack(cratePosition, R(-20f, 20f));
            }
        }

        /// <summary>Крыша: надстройка выхода, вентиляция, бак и трубы.</summary>
        private static void AddRoofDetails(
            Transform parent,
            Vector2 center,
            Vector2 size,
            float height,
            Material wall,
            bool ruined,
            bool waterTank)
        {
            Vector3 corner = new Vector3(
                center.x + size.x * 0.5f - Mathf.Min(3f, size.x * 0.22f),
                height + 1.3f,
                center.y - size.y * 0.5f + Mathf.Min(3f, size.y * 0.22f));

            Box("Stairwell", corner, new Vector3(2.4f, 2.6f, 2.4f), Mat("ConcreteDark"), parent, null, false);

            if (size.x > 10f && size.y > 6f)
            {
                Box("RoofVent", new Vector3(center.x - size.x * 0.2f, height + 0.55f, center.y + size.y * 0.18f),
                    new Vector3(1.4f, 0.9f, 1.1f), Mat("Metal"), parent, null, false);

                Box("RoofVent", new Vector3(center.x + size.x * 0.18f, height + 0.45f, center.y + size.y * 0.05f),
                    new Vector3(0.9f, 0.7f, 0.9f), Mat("MetalRust"), parent, null, false);
            }

            if (waterTank)
            {
                float tankX = center.x - size.x * 0.2f;
                float tankZ = center.y - size.y * 0.2f;

                Cyl("WaterTank", new Vector3(tankX, height + 2.3f, tankZ), 1.35f, 2.6f, Mat("MetalRust"), parent,
                    false);
                Box("TankBase", new Vector3(tankX, height + 0.5f, tankZ), new Vector3(2.6f, 0.4f, 2.6f),
                    Mat("MetalDark"), parent, null, false);
            }

            if (ruined) return;

            // Пара вентиляционных труб на крыше.
            for (int i = 0; i < 2; i++)
            {
                Cyl("RoofPipe", new Vector3(center.x + R(-size.x * 0.3f, size.x * 0.3f), height + 0.8f,
                        center.y + R(-size.y * 0.3f, size.y * 0.3f)), 0.16f, 1.6f, Mat("Metal"), parent, false);
            }
        }

        private static void AddRoofRubble(Transform parent, Vector2 center, Vector2 size, float height)
        {
            if (size.x * size.y < 30f) return;

            int count = RI(3, 7);
            for (int i = 0; i < count; i++)
            {
                Vector3 position = new Vector3(
                    center.x + R(-size.x * 0.4f, size.x * 0.4f),
                    height + 0.15f,
                    center.y + R(-size.y * 0.4f, size.y * 0.4f));

                Box("RoofRubble", position, new Vector3(R(0.25f, 0.7f), R(0.12f, 0.4f), R(0.25f, 0.7f)),
                    Mat("ConcreteDark"), parent, Quaternion.Euler(0f, R(0f, 360f), R(-8f, 8f)), false);
            }
        }

        /// <summary>Антенна с красным маяком на крыше башни.</summary>
        private static void AddAntenna(Transform parent, Vector2 center, float height)
        {
            Cyl("AntennaMast", new Vector3(center.x, height + 4f, center.y), 0.09f, 8f, Mat("Metal"), parent, false);

            for (int i = 0; i < 3; i++)
            {
                Box("AntennaBar", new Vector3(center.x, height + 1.5f + i * 2.2f, center.y),
                    new Vector3(2.2f - i * 0.4f, 0.10f, 0.10f), Mat("MetalRust"), parent, null, false);
            }

            GameObject beacon = Capsule("Beacon", new Vector3(center.x, height + 8.2f, center.y), 0.28f, 0.56f,
                Mat("NeonRed"), parent, false);
            beacon.transform.localScale = new Vector3(0.56f, 0.56f, 0.56f);

            Light light = AddPointLight("TowerBeacon", new Vector3(center.x, height + 8.2f, center.y),
                new Color(1f, 0.12f, 0.08f), 2.2f, 14f);
            AddFlicker(light, 0.7f);
        }

        /// <summary>Разрушения: тёмный пролом, торчащая арматура и обломки у подножия.</summary>
        private static void AddRuinedDamage(
            Transform parent,
            Vector2 center,
            Vector2 size,
            float height,
            Material wall)
        {
            bool alongX = Chance(0.5f);
            float side = Chance(0.5f) ? 1f : -1f;
            float offset = R(-Mathf.Min(4f, size.x * 0.2f), Mathf.Min(4f, size.x * 0.2f));
            float holeY = R(5f, Mathf.Max(6f, height - 3f));

            Vector3 holePosition = alongX
                ? new Vector3(center.x + offset, holeY, center.y + side * (size.y * 0.5f + 0.05f))
                : new Vector3(center.x + side * (size.x * 0.5f + 0.05f), holeY, center.y + offset);

            Vector3 holeSize = alongX ? new Vector3(2.8f, 2.4f, 0.08f) : new Vector3(0.08f, 2.4f, 2.8f);
            Box("BlastHole", holePosition, holeSize, Mat("WindowDark"), parent, null, false);

            for (int i = 0; i < 3; i++)
            {
                Vector3 rebarPosition = holePosition + new Vector3(
                    alongX ? R(-1.2f, 1.2f) : side * 0.3f,
                    R(-0.9f, 0.9f),
                    alongX ? side * 0.3f : R(-1.2f, 1.2f));

                Cyl("Rebar", rebarPosition, 0.035f, R(0.7f, 1.5f), Mat("MetalRust"), parent, false,
                    alongX ? Quaternion.Euler(0f, 0f, R(60f, 120f)) : Quaternion.Euler(R(60f, 120f), 0f, 0f));
            }

            AddRubblePile(new Vector3(
                    center.x + (alongX ? offset : side * size.x * 0.5f) + R(-1f, 1f),
                    0f,
                    center.y + (alongX ? side * size.y * 0.5f : offset) + R(-1f, 1f)),
                R(1.6f, 2.8f), 5, Mat("ConcreteDark"));
        }

        /// <summary>Обломки, которыми можно заполнить пустырь или подножие стены.</summary>
        private static void AddRubblePile(Vector3 center, float radius, int count, Material material)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 offset = new Vector3(R(-radius, radius), 0f, R(-radius, radius));
                Vector3 position = center + offset;
                float size = R(0.18f, 0.9f);

                Box("Rubble", new Vector3(position.x, R(0.06f, 0.24f), position.z),
                    new Vector3(size, R(0.12f, 0.5f), size * R(0.7f, 1.3f)), material, _propsGroup,
                    Quaternion.Euler(R(-10f, 10f), R(0f, 360f), R(-10f, 10f)), false);
            }
        }
    }
}
