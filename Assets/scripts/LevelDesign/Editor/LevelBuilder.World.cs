using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.LevelDesign.Editor
{
    /// <summary>
    /// Наполнение арены: площадь-блокпост, парк, стены по периметру, уличная мебель и декор зон появления.
    /// </summary>
    /// <remarks>
    /// Крупные объекты (машины, мешки, ящики, лавки) получают собственный коллайдер и работают как укрытие.
    /// Мелкий декор — окна, лужи, кровь, обломки — создаётся без коллайдеров, чтобы не останавливать
    /// попадания о незаметную геометрию.
    /// </remarks>
    public static partial class LevelBuilder
    {
        #region Площадь и лагерь

        /// <summary>Восточная площадь: блокпост отряда с мешками, палаткой, костром и техникой.</summary>
        private static void BuildPlaza()
        {
            const float plazaX = 58f;
            const float plazaZ = 2f;

            // Бетонная площадка поверх асфальта: визуально отделяет лагерь от проезжей части.
            Box("PlazaPaving", new Vector3(plazaX, 0.035f, plazaZ), new Vector3(26f, 0.07f, 18f),
                Mat("Sidewalk"), _groundGroup, null, false);

            Box("PlazaStripe", new Vector3(plazaX, 0.078f, plazaZ + 8.4f), new Vector3(26f, 0.01f, 0.35f),
                Mat("PaintYellow"), _groundGroup, null, false);
            Box("PlazaStripe", new Vector3(plazaX, 0.078f, plazaZ - 8.4f), new Vector3(26f, 0.01f, 0.35f),
                Mat("PaintYellow"), _groundGroup, null, false);

            BuildCheckpointGate();
            AddSandbagWall(new Vector3(46f, 0f, -4.6f), 4.2f, 90f, 2);
            AddSandbagWall(new Vector3(46f, 0f, 8.6f), 4.2f, 90f, 2);

            BuildCampfire(new Vector3(61f, 0f, -2.6f));
            BuildTent(new Vector3(67f, 0f, 7.2f), 34f);

            AddCrateStack(new Vector3(64.5f, 0f, 9.2f), 14f);
            AddCrateStack(new Vector3(69.5f, 0f, 4.2f), -28f);
            AddBarrel(new Vector3(63.2f, 0f, 6.1f));
            AddBarrel(new Vector3(64.0f, 0f, 6.8f));
            AddBarrel(new Vector3(66.4f, 0f, -5.6f), true);

            AddTruck(new Vector3(68.5f, 0f, -5.2f), 4f, Mat("CarOlive"), true);
            AddCar("PlazaCar", new Vector3(48.5f, 0f, 8.6f), 90f, Mat("CarYellow"), false);

            // Фонарь на столбе освещает лагерь тёплым светом.
            AddStreetLamp(new Vector3(50.5f, 0f, 10.6f), -135f, true, 0f);

            AddPuddle(new Vector3(55f, 0f, -5.6f), new Vector2(3.2f, 2.0f), 18f, 0.085f);
            AddPuddle(new Vector3(45.8f, 0f, 1.4f), new Vector2(2.4f, 1.6f), -24f, 0.085f);
            AddRubblePile(new Vector3(72.5f, 0f, 0.5f), 1.8f, 6, Mat("ConcreteDark"));

            Reserve(new Vector3(61f, 0f, -2.6f), 3.5f);
            Reserve(new Vector3(67f, 0f, 7.2f), 4.5f);
            Reserve(new Vector3(68.5f, 0f, -5.2f), 3.5f);
        }

        /// <summary>КПП поперёк проспекта: бетонные опоры, балка и погасшая вывеска.</summary>
        private static void BuildCheckpointGate()
        {
            const float gateX = 46.5f;

            Box("CheckpointPillar", new Vector3(gateX, 2.4f, -7.6f), new Vector3(1.1f, 4.8f, 1.1f),
                Mat("ConcreteDark"), _propsGroup);
            Box("CheckpointPillar", new Vector3(gateX, 2.4f, 11.0f), new Vector3(1.1f, 4.8f, 1.1f),
                Mat("ConcreteDark"), _propsGroup);

            Box("CheckpointBeam", new Vector3(gateX, 4.95f, 1.7f), new Vector3(0.9f, 0.7f, 19.5f),
                Mat("ConcreteB"), _propsGroup);

            // Полосатый шлагбаум поднят вверх и закреплён у правой опоры.
            for (int i = 0; i < 6; i++)
            {
                Material stripe = i % 2 == 0 ? Mat("PaintRed") : Mat("PaintWhite");
                Box("BarrierStripe", new Vector3(gateX + 0.75f, 2.2f + i * 0.0f, 9.4f + i * 0.62f),
                    new Vector3(0.16f, 0.16f, 0.62f), stripe, _propsGroup, Quaternion.Euler(0f, 0f, 0f), false);
            }

            Box("CheckpointSign", new Vector3(gateX - 0.62f, 5.0f, 1.7f), new Vector3(0.12f, 1.1f, 5.6f),
                Mat("NeonRed"), _propsGroup, null, false);

            Box("CheckpointLamp", new Vector3(gateX - 0.7f, 5.9f, 1.7f), new Vector3(0.5f, 0.18f, 0.5f),
                Mat("MetalDark"), _propsGroup, null, false);

            Light light = AddPointLight("CheckpointLight", new Vector3(gateX - 1.4f, 6.0f, 1.7f),
                new Color(1f, 0.30f, 0.22f), 1.5f, 9f);
            AddFlicker(light, 0.55f);

            Reserve(new Vector3(gateX, 0f, 1.7f), 3f);
        }

        /// <summary>Костёр в кольце камней с углями и мерцающим светом.</summary>
        private static void BuildCampfire(Vector3 position)
        {
            Transform fire = CreateGroup("Campfire", _propsGroup);
            fire.localPosition = position;

            for (int i = 0; i < 9; i++)
            {
                float angle = i / 9f * Mathf.PI * 2f;
                Box("Stone", new Vector3(Mathf.Cos(angle) * 0.95f, 0.12f, Mathf.Sin(angle) * 0.95f),
                    new Vector3(R(0.32f, 0.48f), R(0.18f, 0.3f), R(0.32f, 0.48f)), Mat("ConcreteDark"), fire,
                    Quaternion.Euler(0f, R(0f, 360f), 0f), false);
            }

            for (int i = 0; i < 4; i++)
            {
                Cyl("Log", new Vector3(R(-0.2f, 0.2f), 0.2f, R(-0.2f, 0.2f)), 0.13f, 1.15f, Mat("Wood"), fire,
                    false, Quaternion.Euler(R(60f, 88f), i * 47f, 0f));
            }

            Box("Embers", new Vector3(0f, 0.12f, 0f), new Vector3(1.15f, 0.06f, 1.15f), Mat("NeonRed"), fire,
                null, false);

            Light light = AddPointLight("CampfireLight", position + Vector3.up * 1.0f,
                new Color(1f, 0.45f, 0.16f), 2.6f, 11f);
            AddFlicker(light, 0.45f);
        }

        /// <summary>Армейская палатка из двух скатов, с ящиками и спальным мешком внутри.</summary>
        private static void BuildTent(Vector3 position, float yaw)
        {
            Transform tent = CreateGroup("Tent", _propsGroup);
            tent.localPosition = position;
            tent.localRotation = Quaternion.Euler(0f, yaw, 0f);

            Box("TentFloor", new Vector3(0f, 0.03f, 0f), new Vector3(3.6f, 0.06f, 4.6f), Mat("CanvasBrown"),
                tent, null, false);

            Box("TentLeft", new Vector3(-0.95f, 1.05f, 0f), new Vector3(2.1f, 0.08f, 4.5f), Mat("CanvasGreen"),
                tent, Quaternion.Euler(0f, 0f, 52f), false);
            Box("TentRight", new Vector3(0.95f, 1.05f, 0f), new Vector3(2.1f, 0.08f, 4.5f), Mat("CanvasGreen"),
                tent, Quaternion.Euler(0f, 0f, -52f), false);

            Box("TentBack", new Vector3(0f, 0.95f, -2.2f), new Vector3(3.1f, 1.9f, 0.08f), Mat("CanvasGreen"),
                tent, null, false);

            Box("TentRidge", new Vector3(0f, 1.72f, 0f), new Vector3(0.1f, 0.1f, 4.6f), Mat("MetalRust"), tent,
                null, false);

            Box("SleepingBag", new Vector3(0.7f, 0.16f, -1.0f), new Vector3(0.9f, 0.16f, 1.9f), Mat("PaintRed"),
                tent, Quaternion.Euler(0f, 12f, 0f), false);

            AddBoxCollider(tent.gameObject, new Vector3(0f, 1.0f, 0f), new Vector3(3.4f, 2.0f, 4.4f));
        }

        #endregion

        #region Парк

        /// <summary>Северный парк: газоны, крестовые дорожки, сухой фонтан, лавки и мёртвые деревья.</summary>
        private static void BuildPark()
        {
            const float centerX = 3f;
            const float centerZ = 29.5f;

            Box("ParkLawn", new Vector3(centerX, 0.02f, centerZ), new Vector3(42f, 0.04f, 29f),
                Mat("GrassDead"), _groundGroup, null, false);

            Box("ParkPathX", new Vector3(centerX, 0.05f, centerZ), new Vector3(42f, 0.1f, 3.0f),
                Mat("Sidewalk"), _groundGroup, null, false);
            Box("ParkPathZ", new Vector3(centerX, 0.05f, centerZ), new Vector3(3.0f, 0.1f, 29f),
                Mat("Sidewalk"), _groundGroup, null, false);

            BuildFountain(new Vector3(centerX, 0f, centerZ));

            AddBench(new Vector3(8.5f, 0f, 26.5f), 152f);
            AddBench(new Vector3(8.5f, 0f, 33.5f), 208f);
            AddBench(new Vector3(-2.5f, 0f, 26.5f), 28f);
            AddBench(new Vector3(-2.5f, 0f, 33.5f), -28f);
            AddBench(new Vector3(14f, 0f, 21.5f), 170f);
            AddBench(new Vector3(-8f, 0f, 21.5f), 10f);

            Vector3[] trees =
            {
                new Vector3(11f, 0f, 39f), new Vector3(-10f, 0f, 39f), new Vector3(18f, 0f, 33f),
                new Vector3(-14f, 0f, 33f), new Vector3(16f, 0f, 17.5f), new Vector3(-15f, 0f, 17.5f),
                new Vector3(0f, 0f, 20f), new Vector3(21f, 0f, 41.5f)
            };

            foreach (Vector3 tree in trees) AddDeadTree(tree, R(0f, 360f));

            AddStreetLamp(new Vector3(-12f, 0f, 22f), 45f, true, 0f);
            AddStreetLamp(new Vector3(16f, 0f, 22f), -45f, true, 0f);
            AddStreetLamp(new Vector3(-12f, 0f, 38f), 135f, false, 0.3f);
            AddStreetLamp(new Vector3(16f, 0f, 38f), -135f, true, 0f);

            // Клумбы вдоль дорожек: низкие бетонные борта и сухая трава.
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -16f : 20f;
                float z = i < 2 ? 24f : 35f;
                AddPlanter(new Vector3(x, 0f, z), R(-10f, 10f));
            }

            AddPuddle(new Vector3(-5.5f, 0f, 27.5f), new Vector2(2.6f, 1.5f), 32f);
            AddPuddle(new Vector3(9.5f, 0f, 35.5f), new Vector2(1.8f, 1.1f), -18f);
            AddBloodPool(new Vector3(-7f, 0f, 36.5f), 1.5f);
            AddRubblePile(new Vector3(22f, 0f, 28f), 1.4f, 5, Mat("ConcreteDark"));

            Reserve(new Vector3(centerX, 0f, centerZ), 5.5f);
        }

        /// <summary>Сухой фонтан: чаша, вода-плёнка, постамент и обломки статуи.</summary>
        private static void BuildFountain(Vector3 position)
        {
            Cyl("FountainBase", position + Vector3.up * 0.22f, 4.1f, 0.44f, Mat("Concrete"), _propsGroup);
            Cyl("FountainWater", position + Vector3.up * 0.46f, 3.55f, 0.06f, Mat("Puddle"), _propsGroup, false);
            Cyl("FountainColumn", position + Vector3.up * 1.15f, 0.75f, 1.5f, Mat("ConcreteB"), _propsGroup);

            Cyl("FountainBowl", position + Vector3.up * 1.95f, 1.9f, 0.35f, Mat("Concrete"), _propsGroup, false);

            Box("FountainStatue", position + new Vector3(0f, 2.75f, 0f), new Vector3(0.7f, 1.3f, 0.5f),
                Mat("ConcreteB"), _propsGroup, Quaternion.Euler(0f, 18f, 12f), false);

            AddRubblePile(position + new Vector3(0.4f, 0f, 1.8f), 1.2f, 5, Mat("ConcreteDark"));
            AddPuddle(position + new Vector3(2.7f, 0f, -1.9f), new Vector2(2.2f, 1.4f), 12f);
            Reserve(position, 5.5f);
        }

        /// <summary>Парковая лавка с деревянными рейками и чугунными ногами.</summary>
        private static void AddBench(Vector3 position, float yaw)
        {
            Transform bench = CreateGroup("Bench", _propsGroup);
            bench.localPosition = position;
            bench.localRotation = Quaternion.Euler(0f, yaw, 0f);

            Box("BenchSeat", new Vector3(0f, 0.47f, 0f), new Vector3(1.9f, 0.1f, 0.58f), Mat("Wood"), bench, null,
                false);
            Box("BenchBack", new Vector3(0f, 0.86f, 0.27f), new Vector3(1.9f, 0.5f, 0.09f), Mat("Wood"), bench,
                Quaternion.Euler(-12f, 0f, 0f), false);

            for (int side = -1; side <= 1; side += 2)
            {
                Box("BenchLeg", new Vector3(side * 0.76f, 0.24f, 0f), new Vector3(0.09f, 0.48f, 0.5f),
                    Mat("MetalDark"), bench, null, false);
                Box("BenchArm", new Vector3(side * 0.95f, 0.68f, 0.05f), new Vector3(0.08f, 0.08f, 0.6f),
                    Mat("MetalDark"), bench, null, false);
            }

            AddBoxCollider(bench.gameObject, new Vector3(0f, 0.55f, 0f), new Vector3(2.0f, 1.1f, 0.75f));
        }

        /// <summary>Сухое дерево: ствол и несколько голых веток.</summary>
        private static void AddDeadTree(Vector3 position, float yaw)
        {
            Transform tree = CreateGroup("DeadTree", _propsGroup);
            tree.localPosition = position;
            tree.localRotation = Quaternion.Euler(0f, yaw, 0f);

            float height = R(3.0f, 4.4f);
            Cyl("Trunk", new Vector3(0f, height * 0.5f, 0f), R(0.16f, 0.24f), height, Mat("Wood"), tree, false);

            int branches = RI(3, 6);
            for (int i = 0; i < branches; i++)
            {
                float angle = i * (360f / branches) + R(-25f, 25f);
                float radius = Mathf.Deg2Rad * angle;
                float y = height * R(0.45f, 0.92f);
                float length = R(1.1f, 2.4f);
                float tilt = R(38f, 74f);

                Cyl("Branch",
                    new Vector3(Mathf.Cos(radius) * length * 0.32f, y, Mathf.Sin(radius) * length * 0.32f),
                    R(0.05f, 0.1f), length, Mat("Wood"), tree, false,
                    Quaternion.Euler(tilt, -angle, 0f));
            }

            Reserve(position, 1.2f);
        }

        /// <summary>Бетонная клумба с сухой травой.</summary>
        private static void AddPlanter(Vector3 position, float yaw)
        {
            Transform planter = CreateGroup("Planter", _propsGroup);
            planter.localPosition = position;
            planter.localRotation = Quaternion.Euler(0f, yaw, 0f);

            Box("PlanterBody", new Vector3(0f, 0.24f, 0f), new Vector3(2.4f, 0.48f, 1.2f), Mat("ConcreteDark"),
                planter);
            Box("PlanterSoil", new Vector3(0f, 0.48f, 0f), new Vector3(2.2f, 0.06f, 1.0f), Mat("Dirt"), planter,
                null, false);

            for (int i = 0; i < 6; i++)
            {
                Capsule("DryGrass", new Vector3(R(-0.95f, 0.95f), 0.72f, R(-0.35f, 0.35f)), 0.05f, R(0.4f, 0.7f),
                    Mat("GrassDead"), planter, false, Quaternion.Euler(R(-12f, 12f), 0f, R(-12f, 12f)));
            }
        }

        #endregion

        #region Периметр и дальний план

        /// <summary>Глухие стены по краям карты, контрфорсы, колючая проволока и дальний силуэт города.</summary>
        private static void BuildPerimeter()
        {
            float width = MaxX - MinX + 4f;
            float depth = MaxZ - MinZ + 4f;
            float centerX = (MinX + MaxX) * 0.5f;
            float centerZ = (MinZ + MaxZ) * 0.5f;
            const float height = 9f;

            Box("WallNorth", new Vector3(centerX, height * 0.5f, MaxZ + 1f), new Vector3(width, height, 2f),
                Mat("ConcreteDark"), _perimeterGroup);
            Box("WallSouth", new Vector3(centerX, height * 0.5f, MinZ - 1f), new Vector3(width, height, 2f),
                Mat("ConcreteDark"), _perimeterGroup);
            Box("WallWest", new Vector3(MinX - 1f, height * 0.5f, centerZ), new Vector3(2f, height, depth),
                Mat("ConcreteDark"), _perimeterGroup);
            Box("WallEast", new Vector3(MaxX + 1f, height * 0.5f, centerZ), new Vector3(2f, height, depth),
                Mat("ConcreteDark"), _perimeterGroup);

            // Контрфорсы через каждые 14 метров и ржавая проволока по гребню.
            for (float x = MinX + 7f; x < MaxX - 4f; x += 14f)
            {
                Box("Buttress", new Vector3(x, height * 0.5f, MaxZ - 0.3f), new Vector3(1.1f, height, 1.1f),
                    Mat("ConcreteB"), _perimeterGroup, null, false);
                Box("Buttress", new Vector3(x, height * 0.5f, MinZ + 0.3f), new Vector3(1.1f, height, 1.1f),
                    Mat("ConcreteB"), _perimeterGroup, null, false);
            }

            for (float z = MinZ + 7f; z < MaxZ - 4f; z += 14f)
            {
                Box("Buttress", new Vector3(MinX + 0.3f, height * 0.5f, z), new Vector3(1.1f, height, 1.1f),
                    Mat("ConcreteB"), _perimeterGroup, null, false);
                Box("Buttress", new Vector3(MaxX - 0.3f, height * 0.5f, z), new Vector3(1.1f, height, 1.1f),
                    Mat("ConcreteB"), _perimeterGroup, null, false);
            }

            Box("WireNorth", new Vector3(centerX, height + 0.35f, MaxZ - 0.05f), new Vector3(width - 2f, 0.06f, 0.06f),
                Mat("MetalRust"), _perimeterGroup, null, false);
            Box("WireSouth", new Vector3(centerX, height + 0.35f, MinZ + 0.05f), new Vector3(width - 2f, 0.06f, 0.06f),
                Mat("MetalRust"), _perimeterGroup, null, false);

            BuildWestGate();
            BuildSkyline();

            // Прожекторы по углам площадки.
            AddFloodlight(new Vector3(MinX + 6f, 0f, MinZ + 6f), new Color(1f, 0.62f, 0.32f));
            AddFloodlight(new Vector3(MaxX - 6f, 0f, MinZ + 6f), new Color(0.75f, 0.85f, 1f));
            AddFloodlight(new Vector3(MinX + 6f, 0f, MaxZ - 6f), new Color(1f, 0.62f, 0.32f));
            AddFloodlight(new Vector3(MaxX - 6f, 0f, MaxZ - 6f), new Color(0.75f, 0.85f, 1f));
        }

        /// <summary>Западные ворота, через которые прорвались мертвецы: арка, створки и красный маяк.</summary>
        private static void BuildWestGate()
        {
            const float wallX = -79.7f;

            Box("GatePillar", new Vector3(wallX, 3.2f, -5.2f), new Vector3(2.2f, 6.4f, 2.2f), Mat("ConcreteB"),
                _perimeterGroup);
            Box("GatePillar", new Vector3(wallX, 3.2f, 9.2f), new Vector3(2.2f, 6.4f, 2.2f), Mat("ConcreteB"),
                _perimeterGroup);
            Box("GateBeam", new Vector3(wallX, 6.7f, 2f), new Vector3(2.0f, 0.9f, 16.6f), Mat("ConcreteDark"),
                _perimeterGroup, null, false);

            // Одна створка сорвана и висит на петлях, вторая лежит на земле.
            Box("GateLeafHanging", new Vector3(wallX + 1.3f, 2.6f, 6.1f), new Vector3(0.25f, 4.6f, 5.6f),
                Mat("MetalRust"), _perimeterGroup, Quaternion.Euler(0f, 0f, -9f), false);
            Box("GateLeafFallen", new Vector3(wallX + 2.6f, 0.14f, -2.9f), new Vector3(0.25f, 0.28f, 5.4f),
                Mat("MetalRust"), _perimeterGroup, Quaternion.Euler(0f, 21f, 4f), false);

            Box("GateSign", new Vector3(wallX + 1.12f, 5.5f, 2f), new Vector3(0.1f, 0.9f, 4.6f), Mat("NeonCyan"),
                _perimeterGroup, null, false);

            Light light = AddPointLight("GateBeacon", new Vector3(wallX + 2f, 7.4f, 2f),
                new Color(1f, 0.16f, 0.10f), 2.2f, 16f);
            AddFlicker(light, 0.7f);

            AddRubblePile(new Vector3(wallX + 4f, 0f, 3.2f), 2.2f, 8, Mat("ConcreteDark"));
            AddBloodPool(new Vector3(wallX + 7f, 0f, 1.2f), 2.2f);
        }

        /// <summary>Силуэты домов за стеной, чтобы горизонт не обрывался в пустоту.</summary>
        private static void BuildSkyline()
        {
            // Северный ряд.
            for (int i = 0; i < 7; i++)
            {
                float x = -72f + i * 24f + R(-5f, 5f);
                AddSkylineBlock(new Vector3(x, 0f, MaxZ + R(10f, 30f)), new Vector2(R(10f, 20f), R(8f, 14f)),
                    R(12f, 28f), 1);
            }

            // Восточный и западный ряды.
            for (int i = 0; i < 5; i++)
            {
                AddSkylineBlock(new Vector3(MaxX + R(10f, 28f), 0f, -34f + i * 21f + R(-4f, 4f)),
                    new Vector2(R(8f, 15f), R(10f, 18f)), R(14f, 32f), 2);
                AddSkylineBlock(new Vector3(MinX - R(10f, 28f), 0f, -34f + i * 21f + R(-4f, 4f)),
                    new Vector2(R(8f, 15f), R(10f, 18f)), R(12f, 26f), 3);
            }

            // Южный ряд.
            for (int i = 0; i < 6; i++)
            {
                float x = -68f + i * 27f + R(-6f, 6f);
                AddSkylineBlock(new Vector3(x, 0f, MinZ - R(10f, 26f)), new Vector2(R(11f, 20f), R(8f, 14f)),
                    R(10f, 24f), 4);
            }
        }

        /// <summary>Один дом дальнего плана; сторона 1–4 задаёт фасад с окнами.</summary>
        private static void AddSkylineBlock(Vector3 position, Vector2 size, float height, int facing)
        {
            Transform block = CreateGroup("Skyline", _perimeterGroup);
            block.localPosition = position;

            Box("SkylineBody", new Vector3(0f, height * 0.5f, 0f), new Vector3(size.x, height, size.y),
                Mat(Chance(0.65f) ? "ConcreteDark" : "Glass"), block, null, false);

            int strips = RI(2, 5);
            for (int i = 0; i < strips; i++)
            {
                float y = R(height * 0.2f, height * 0.9f);
                float along = R(-0.4f, 0.4f);
                Material material = Mat(Chance(0.25f) ? "WindowCyan" : "WindowWarm");

                Vector3 local = facing switch
                {
                    1 => new Vector3(along * size.x, y, -size.y * 0.5f - 0.03f),
                    2 => new Vector3(-size.x * 0.5f - 0.03f, y, along * size.y),
                    3 => new Vector3(size.x * 0.5f + 0.03f, y, along * size.y),
                    _ => new Vector3(along * size.x, y, size.y * 0.5f + 0.03f)
                };

                Vector3 scale = facing is 1 or 4
                    ? new Vector3(R(0.7f, 1.6f), R(1.4f, 3.4f), 0.06f)
                    : new Vector3(0.06f, R(1.4f, 3.4f), R(0.7f, 1.6f));

                Box("SkylineWindow", local, scale, material, block, null, false);
            }

            Reserve(new Vector3(position.x, 0f, position.z), 2f);
        }

        /// <summary>Мачта прожектора с направленным вниз светом.</summary>
        private static void AddFloodlight(Vector3 position, Color color)
        {
            Cyl("FloodlightPole", position + Vector3.up * 4.5f, 0.16f, 9f, Mat("Metal"), _perimeterGroup, false);
            Box("FloodlightHead", position + new Vector3(0f, 9.1f, 0f), new Vector3(1.0f, 0.4f, 0.6f),
                Mat("MetalDark"), _perimeterGroup, null, false);

            Light light = AddPointLight("Floodlight", position + Vector3.up * 8.6f, color, 2.6f, 22f);
            AddFlicker(light, 0.12f);
        }

        #endregion

        #region Проходимая лестница

        /// <summary>
        /// Ставит самодостаточный prefab с площадкой и точками схода. Он намеренно находится вне reserve
        /// PlayerSpawn и резервируется до случайной расстановки Props, поэтому rebuild не создаёт дубликат.
        /// </summary>
        private static void BuildTraversalCourse()
        {
            const string prefabPath = "Assets/prefabs/Ladder.prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogError("[LevelDesign] Не найден prefab лестницы: " + prefabPath);
                return;
            }

            GameObject ladder = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (ladder == null)
            {
                Debug.LogError("[LevelDesign] Не удалось создать экземпляр лестницы: " + prefabPath);
                return;
            }

            ladder.name = LadderRootName;
            ladder.transform.SetPositionAndRotation(LadderPosition, Quaternion.identity);
            Reserve(LadderPosition, 4f);
            _objectCount++;
        }

        #endregion

        #region Уличная мебель и декор

        /// <summary>Машины, фонари, урны, баки, шины, лужи и кровь по всей арене.</summary>
        private static void BuildProps()
        {
            // Припаркованные и брошенные машины вдоль проспекта.
            AddCar("CarWest1", new Vector3(-58f, 0f, 8.4f), 90f, Mat("CarBlue"), false);
            AddCar("CarWest2", new Vector3(-47f, 0f, 8.4f), 90f, Mat("CarRed"), false);
            AddCar("CarWest3", new Vector3(-15f, 0f, 8.4f), 90f, Mat("CarRust"), true);
            AddCar("CarCenter", new Vector3(18f, 0f, 8.4f), 90f, Mat("CarYellow"), false);
            AddCar("CarSouth1", new Vector3(-8f, 0f, -4.6f), 90f, Mat("CarOlive"), false);
            AddCar("CarSouth2", new Vector3(12f, 0f, -4.6f), 90f, Mat("CarRust"), true);
            AddCar("CarSouth3", new Vector3(-64f, 0f, -4.6f), 90f, Mat("CarBlue"), false);

            AddCar("CarStreetEast", new Vector3(37.4f, 0f, 28f), 0f, Mat("CarRed"), false);
            AddCar("CarStreetWest", new Vector3(-32f, 0f, -18f), 0f, Mat("CarYellow"), true);
            AddCar("CarSouthStreet", new Vector3(37.4f, 0f, -24f), 0f, Mat("CarOlive"), false);
            AddCar("CarNorthStreet", new Vector3(-32f, 0f, 41f), 0f, Mat("CarRust"), true);

            // Фонари вдоль тротуаров.
            for (float x = -70f; x <= 40f; x += 18f)
            {
                if (Mathf.Abs(x - 34f) < 9f || Mathf.Abs(x + 30f) < 9f) continue;
                AddStreetLamp(new Vector3(x, 0f, 13.4f), 90f, true, x % 36f == 0f ? 0.35f : 0f);

                float southX = x + 9f;
                if (southX > 24f && southX < 44f) continue;
                if (southX > -40f && southX < -20f) continue;

                AddStreetLamp(new Vector3(southX, 0f, -9.4f), -90f, true, 0f);
            }

            AddStreetLamp(new Vector3(-21.5f, 0f, 22f), 180f, true, 0f);
            AddStreetLamp(new Vector3(-21.5f, 0f, 44f), 180f, false, 0.3f);
            AddStreetLamp(new Vector3(43.5f, 0f, -20f), 180f, true, 0f);
            AddStreetLamp(new Vector3(43.5f, 0f, 36f), 180f, false, 0.2f);

            AddBusStop(new Vector3(57f, 0f, 12.2f), 0f);
            AddTrafficLight(new Vector3(41.4f, 0f, 11.6f), 200f);

            AddDumpster(new Vector3(-43.5f, 0f, -20.5f), 8f);
            AddDumpster(new Vector3(-40.5f, 0f, -20.5f), -6f);
            AddDumpster(new Vector3(44f, 0f, -20.5f), 172f);

            AddCrateStack(new Vector3(-41.5f, 0f, 16.6f), 22f);
            AddCrateStack(new Vector3(44.5f, 0f, -16.5f), -12f);
            AddCrateStack(new Vector3(-73.5f, 0f, -6.4f), 8f);

            AddBarrel(new Vector3(-44.8f, 0f, -16.2f));
            AddBarrel(new Vector3(-45.6f, 0f, -15.4f), true);
            AddBarrel(new Vector3(47.6f, 0f, 20.4f));
            AddBarrel(new Vector3(48.4f, 0f, 19.8f));

            // Шины и мусор у обочин.
            AddTire(new Vector3(-25.5f, 0f, 12.4f));
            AddTire(new Vector3(-24.8f, 0f, 13.1f), true);
            AddTire(new Vector3(26.2f, 0f, -8.6f));

            AddPuddle(new Vector3(-34f, 0f, 3.5f), new Vector2(3.4f, 2.2f), 24f);
            AddPuddle(new Vector3(2f, 0f, -2.8f), new Vector2(4.2f, 2.4f), -8f);
            AddPuddle(new Vector3(30f, 0f, 34f), new Vector2(2.2f, 1.4f), 62f);
            AddPuddle(new Vector3(-31.5f, 0f, -26f), new Vector2(2.8f, 1.8f), -32f);
            AddPuddle(new Vector3(52f, 0f, 6.2f), new Vector2(2.4f, 1.2f), 8f);

            AddBloodPool(new Vector3(-55f, 0f, 2.2f), 1.4f);
            AddBloodPool(new Vector3(6f, 0f, 5.4f), 1.0f);
            AddBloodPool(new Vector3(31f, 0f, 44f), 1.6f);
            AddBloodPool(new Vector3(31f, 0f, -30f), 1.4f);
            AddBloodPool(new Vector3(-69f, 0f, 5.2f), 1.8f);

            // Обломки у стен и на перекрёстках.
            AddRubblePile(new Vector3(-72f, 0f, -38f), 2.6f, 8, Mat("ConcreteDark"));
            AddRubblePile(new Vector3(22f, 0f, -40f), 2.2f, 7, Mat("ConcreteDark"));
            AddRubblePile(new Vector3(-25f, 0f, 55f), 2.0f, 6, Mat("ConcreteB"));
            AddRubblePile(new Vector3(65f, 0f, 46f), 2.4f, 7, Mat("ConcreteDark"));
            AddRubblePile(new Vector3(-55f, 0f, -40f), 2.0f, 6, Mat("ConcreteB"));
            AddRubblePile(new Vector3(3f, 0f, 52f), 1.6f, 5, Mat("ConcreteDark"));

            // Случайная мелочь: куски бетона, кирпичи и доски в свободных местах.
            for (int i = 0; i < 26; i++)
            {
                Vector3 point = new Vector3(R(MinX + 4f, MaxX - 4f), 0f, R(MinZ + 4f, MaxZ - 4f));
                if (!IsFree(point, 2.2f)) continue;

                if (Chance(0.55f))
                {
                    AddRubblePile(point, R(0.8f, 1.6f), RI(3, 6), Mat(Chance(0.5f) ? "ConcreteDark" : "Brick"));
                }
                else
                {
                    Box("Plank", new Vector3(point.x, 0.09f, point.z), new Vector3(R(1.2f, 2.6f), 0.1f, 0.22f),
                        Mat("Wood"), _propsGroup, Quaternion.Euler(0f, R(0f, 360f), 0f), false);
                }
            }
        }

        /// <summary>Уличный фонарь с тёплым светом и необязательным мерцанием.</summary>
        private static void AddStreetLamp(Vector3 position, float yaw, bool lit, float flickerAmount)
        {
            Transform lamp = CreateGroup("StreetLamp", _lightGroup);
            lamp.localPosition = position;
            lamp.localRotation = Quaternion.Euler(0f, yaw, 0f);

            Cyl("LampBase", new Vector3(0f, 0.18f, 0f), 0.34f, 0.36f, Mat("MetalDark"), lamp, false);
            Cyl("LampPole", new Vector3(0f, 3.3f, 0f), 0.11f, 6.4f, Mat("MetalDark"), lamp, false);

            Box("LampArm", new Vector3(0.95f, 6.35f, 0f), new Vector3(1.9f, 0.10f, 0.10f), Mat("MetalDark"), lamp,
                null, false);
            Box("LampHead", new Vector3(1.85f, 6.24f, 0f), new Vector3(0.95f, 0.2f, 0.42f), Mat("MetalDark"), lamp,
                null, false);

            if (!lit) return;

            Box("LampGlass", new Vector3(1.85f, 6.09f, 0f), new Vector3(0.78f, 0.1f, 0.32f), Mat("WindowWarm"),
                lamp, null, false);

            var lightObject = new GameObject("LampLight");
            lightObject.transform.SetParent(lamp, false);
            lightObject.transform.localPosition = new Vector3(1.85f, 6.0f, 0f);

            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.72f, 0.42f);
            light.intensity = 2.1f;
            light.range = 15f;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.Auto;

            if (flickerAmount > 0f) AddFlicker(light, flickerAmount);
        }

        /// <summary>Простая машина: кузов, кабина, окна и четыре колеса; может быть разбитой.</summary>
        private static void AddCar(string name, Vector3 position, float yaw, Material body, bool wrecked)
        {
            Transform car = CreateGroup(name, _propsGroup);
            car.localPosition = position;
            car.localRotation = Quaternion.Euler(0f, yaw, wrecked ? R(-4f, 4f) : 0f);

            Box("CarBody", new Vector3(0f, 0.58f, 0f), new Vector3(1.9f, 0.56f, 4.2f), body, car, null, false);
            Box("CarCabin", new Vector3(0f, 1.03f, -0.18f), new Vector3(1.68f, 0.52f, 2.15f), body, car, null,
                false);
            Box("CarHood", new Vector3(0f, 0.78f, 1.55f), new Vector3(1.8f, 0.18f, 0.95f), body, car, null, false);

            if (!wrecked)
            {
                Box("CarGlass", new Vector3(0f, 1.06f, 0.92f), new Vector3(1.55f, 0.42f, 0.08f), Mat("Glass"), car,
                    Quaternion.Euler(-18f, 0f, 0f), false);
                Box("CarGlassBack", new Vector3(0f, 1.06f, -1.28f), new Vector3(1.55f, 0.42f, 0.08f), Mat("Glass"),
                    car, Quaternion.Euler(16f, 0f, 0f), false);

                for (int side = -1; side <= 1; side += 2)
                {
                    Box("CarSideGlass", new Vector3(side * 0.85f, 1.08f, -0.2f),
                        new Vector3(0.06f, 0.36f, 1.85f), Mat("Glass"), car, null, false);
                }
            }
            else
            {
                Box("CarHole", new Vector3(0f, 1.04f, 0.55f), new Vector3(1.4f, 0.5f, 0.9f), Mat("MetalRust"), car,
                    Quaternion.Euler(12f, 0f, 0f), false);
            }

            int missingWheel = wrecked ? RI(0, 4) : -1;
            int index = 0;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int front = -1; front <= 1; front += 2)
                {
                    if (index++ == missingWheel) continue;

                    Cyl("Wheel", new Vector3(side * 0.92f, 0.36f, front * 1.32f), 0.36f, 0.26f, Mat("Tire"), car,
                        false, Quaternion.Euler(0f, 0f, 90f));
                }
            }

            if (Chance(0.4f))
            {
                Box("CarRust", new Vector3(R(-0.6f, 0.6f), R(0.4f, 0.8f), R(-1.6f, 1.6f)),
                    new Vector3(R(0.4f, 0.9f), R(0.15f, 0.35f), R(0.4f, 0.9f)), Mat("MetalRust"), car, null, false);
            }

            AddBoxCollider(car.gameObject, new Vector3(0f, 0.75f, 0f), new Vector3(2.0f, 1.45f, 4.3f));
            Reserve(position, 2.8f);
        }

        /// <summary>Армейский грузовик-фургон, пригодный как большое укрытие.</summary>
        private static void AddTruck(Vector3 position, float yaw, Material body, bool wrecked)
        {
            Transform truck = CreateGroup("Truck", _propsGroup);
            truck.localPosition = position;
            truck.localRotation = Quaternion.Euler(0f, yaw, 0f);

            Box("TruckCabin", new Vector3(0f, 1.35f, 2.5f), new Vector3(2.4f, 1.7f, 2.0f), body, truck, null,
                false);
            Box("TruckCargo", new Vector3(0f, 1.65f, -0.9f), new Vector3(2.5f, 2.3f, 5.4f), Mat("CanvasBrown"),
                truck, null, false);
            Box("TruckBed", new Vector3(0f, 0.62f, -0.9f), new Vector3(2.5f, 0.3f, 5.8f), Mat("MetalRust"), truck,
                null, false);
            Box("TruckGlass", new Vector3(0f, 1.65f, 3.52f), new Vector3(2.0f, 0.75f, 0.08f), Mat("Glass"), truck,
                null, false);
            Box("TruckBumper", new Vector3(0f, 0.62f, 3.55f), new Vector3(2.5f, 0.3f, 0.25f), Mat("MetalDark"),
                truck, null, false);

            for (int side = -1; side <= 1; side += 2)
            {
                for (int front = 2; front >= -2; front -= 4)
                {
                    Cyl("TruckWheel", new Vector3(side * 1.2f, 0.5f, front * 1.1f), 0.5f, 0.34f, Mat("Tire"),
                        truck, false, Quaternion.Euler(0f, 0f, 90f));
                }
            }

            if (wrecked)
            {
                Box("TruckBurn", new Vector3(0.3f, 1.8f, 2.4f), new Vector3(1.8f, 1.2f, 1.5f), Mat("MetalDark"),
                    truck, Quaternion.Euler(8f, 0f, 4f), false);
            }

            AddBoxCollider(truck.gameObject, new Vector3(0f, 1.3f, 0f), new Vector3(2.7f, 2.6f, 8.0f));
            Reserve(position, 4.2f);
        }

        /// <summary>Автобусная остановка: навес, стеклянные панели и лавка.</summary>
        private static void AddBusStop(Vector3 position, float yaw)
        {
            Transform stop = CreateGroup("BusStop", _propsGroup);
            stop.localPosition = position;
            stop.localRotation = Quaternion.Euler(0f, yaw, 0f);

            Box("BusStopFloor", new Vector3(0f, 0.16f, 0f), new Vector3(4.6f, 0.08f, 1.9f), Mat("ConcreteDark"),
                stop, null, false);
            Box("BusStopRoof", new Vector3(0f, 2.65f, 0f), new Vector3(4.8f, 0.16f, 2.1f), Mat("Metal"), stop,
                Quaternion.Euler(0f, 0f, 2f), false);

            for (int side = -1; side <= 1; side += 2)
            {
                Box("BusStopPost", new Vector3(side * 2.2f, 1.32f, -0.8f), new Vector3(0.12f, 2.6f, 0.12f),
                    Mat("MetalDark"), stop, null, false);
                Box("BusStopGlass", new Vector3(side * 2.25f, 1.45f, 0.1f), new Vector3(0.06f, 1.9f, 1.7f),
                    Mat("Glass"), stop, null, false);
            }

            Box("BusStopPanel", new Vector3(0f, 1.5f, -0.92f), new Vector3(4.3f, 2.0f, 0.06f), Mat("Glass"), stop,
                null, false);
            Box("BusStopBench", new Vector3(0f, 0.5f, -0.45f), new Vector3(3.2f, 0.12f, 0.5f), Mat("Wood"), stop,
                null, false);

            AddBoxCollider(stop.gameObject, new Vector3(0f, 1.2f, 0f), new Vector3(4.8f, 2.4f, 2.0f));
            Reserve(position, 3f);
        }

        /// <summary>Светофор на перекрёстке; работает только красный сигнал.</summary>
        private static void AddTrafficLight(Vector3 position, float yaw)
        {
            Transform traffic = CreateGroup("TrafficLight", _propsGroup);
            traffic.localPosition = position;
            traffic.localRotation = Quaternion.Euler(0f, yaw, 0f);

            Cyl("TrafficPole", new Vector3(0f, 2.2f, 0f), 0.10f, 4.4f, Mat("MetalDark"), traffic, false);
            Box("TrafficBox", new Vector3(0f, 4.7f, 0f), new Vector3(0.42f, 1.15f, 0.32f), Mat("MetalDark"),
                traffic, null, false);
            Box("TrafficRed", new Vector3(0f, 5.08f, 0.18f), new Vector3(0.24f, 0.24f, 0.05f), Mat("NeonRed"),
                traffic, null, false);
            Box("TrafficAmber", new Vector3(0f, 4.70f, 0.18f), new Vector3(0.24f, 0.24f, 0.05f), Mat("MetalDark"),
                traffic, null, false);
            Box("TrafficGreen", new Vector3(0f, 4.32f, 0.18f), new Vector3(0.24f, 0.24f, 0.05f), Mat("MetalDark"),
                traffic, null, false);

            Light light = AddPointLight("TrafficGlow", position + new Vector3(0f, 5.1f, 0f),
                new Color(1f, 0.15f, 0.08f), 0.9f, 7f);
            AddFlicker(light, 0.25f);
        }

        /// <summary>Мусорный контейнер с крышкой и колёсами.</summary>
        private static void AddDumpster(Vector3 position, float yaw)
        {
            Transform dumpster = CreateGroup("Dumpster", _propsGroup);
            dumpster.localPosition = position;
            dumpster.localRotation = Quaternion.Euler(0f, yaw, 0f);

            Box("DumpsterBody", new Vector3(0f, 0.72f, 0f), new Vector3(2.3f, 1.25f, 1.25f), Mat("CanvasGreen"),
                dumpster, null, false);
            Box("DumpsterLid", new Vector3(0.25f, 1.43f, 0f), new Vector3(2.4f, 0.1f, 1.35f), Mat("MetalRust"),
                dumpster, Quaternion.Euler(0f, 0f, 8f), false);
            Box("DumpsterBar", new Vector3(0f, 0.9f, 0.64f), new Vector3(2.2f, 0.12f, 0.06f), Mat("MetalDark"),
                dumpster, null, false);

            for (int side = -1; side <= 1; side += 2)
            {
                Cyl("DumpsterWheel", new Vector3(side * 0.95f, 0.15f, 0.25f), 0.14f, 0.1f, Mat("Tire"),
                    dumpster, false, Quaternion.Euler(0f, 0f, 90f));
            }

            AddBoxCollider(dumpster.gameObject, new Vector3(0f, 0.75f, 0f), new Vector3(2.4f, 1.5f, 1.35f));
            Reserve(position, 2f);
        }

        /// <summary>Штабель деревянных ящиков с общей коробкой-коллайдером.</summary>
        private static void AddCrateStack(Vector3 position, float yaw)
        {
            Transform stack = CreateGroup("CrateStack", _propsGroup);
            stack.localPosition = position;
            stack.localRotation = Quaternion.Euler(0f, yaw, 0f);

            Box("Pallet", new Vector3(0f, 0.07f, 0f), new Vector3(2.3f, 0.14f, 2.2f), Mat("Wood"), stack, null,
                false);

            int rows = RI(2, 4);
            for (int i = 0; i < rows; i++)
            {
                float yawOffset = R(-16f, 16f);
                float size = R(0.95f, 1.25f);
                float x = R(-0.45f, 0.45f);
                float z = R(-0.45f, 0.45f);
                float y = 0.14f + i * 1.05f + size * 0.5f;

                Box("Crate", new Vector3(x, y, z), new Vector3(size, size, size), Mat("Wood"), stack,
                    Quaternion.Euler(0f, yawOffset, 0f), false);
                Box("CrateEdge", new Vector3(x, y, z), new Vector3(size + 0.03f, size * 0.12f, size + 0.03f),
                    Mat("MetalDark"), stack, Quaternion.Euler(0f, yawOffset, 0f), false);
            }

            AddBoxCollider(stack.gameObject, new Vector3(0f, 1.1f, 0f), new Vector3(2.4f, 2.3f, 2.3f));
            Reserve(position, 1.8f);
        }

        /// <summary>Ржавая бочка с обручами; часть бочек лежит на боку.</summary>
        private static void AddBarrel(Vector3 position, bool tipped = false)
        {
            Transform barrel = CreateGroup("Barrel", _propsGroup);
            barrel.localPosition = position;

            if (tipped)
            {
                barrel.localRotation = Quaternion.Euler(0f, R(0f, 360f), 90f);
                barrel.localPosition = position + Vector3.up * 0.36f;
            }

            Cyl("BarrelBody", Vector3.zero, 0.38f, 1.05f, Mat("MetalRust"), barrel);
            Cyl("BarrelRing", new Vector3(0f, 0.36f, 0f), 0.40f, 0.06f, Mat("MetalDark"), barrel, false);
            Cyl("BarrelRing", new Vector3(0f, -0.36f, 0f), 0.40f, 0.06f, Mat("MetalDark"), barrel, false);

            Reserve(position, 0.9f);
        }

        /// <summary>Старая шина, иногда лежащая плашмя.</summary>
        private static void AddTire(Vector3 position, bool flat = false)
        {
            Cyl("Tire", position + Vector3.up * (flat ? 0.12f : 0.34f), 0.36f, 0.24f, Mat("Tire"), _propsGroup,
                true, flat ? Quaternion.identity : Quaternion.Euler(0f, R(0f, 360f), 90f));
        }

        /// <summary>Тонкая лужа с почти зеркальной поверхностью.</summary>
        private static void AddPuddle(Vector3 position, Vector2 size, float yaw, float height = 0.033f)
        {
            Box("Puddle", new Vector3(position.x, height, position.z), new Vector3(size.x, 0.008f, size.y),
                Mat("Puddle"), _groundGroup, Quaternion.Euler(0f, yaw, 0f), false);
        }

        /// <summary>Пятно крови из нескольких плоских тёмных клякс.</summary>
        private static void AddBloodPool(Vector3 position, float radius)
        {
            int count = RI(2, 5);
            for (int i = 0; i < count; i++)
            {
                Vector3 offset = new Vector3(R(-radius, radius), 0f, R(-radius, radius));
                Box("BloodPool",
                    new Vector3(position.x + offset.x, 0.055f, position.z + offset.z),
                    new Vector3(R(0.8f, 2.0f) * radius, 0.008f, R(0.6f, 1.5f) * radius),
                    Mat("Blood"), _groundGroup, Quaternion.Euler(0f, R(0f, 360f), 0f), false);
            }
        }

        #endregion

        #region Декор зон появления

        /// <summary>Обломки, баррикады и аварийный свет у западных ворот и на восточных перекрёстках.</summary>
        private static void BuildSpawnZoneDressing(bool buildSpawnZones)
        {
            if (!buildSpawnZones) return;

            DressWestSpawn();
            DressNorthSpawn();
            DressSouthSpawn();
        }

        private static void DressWestSpawn()
        {
            AddSandbagWall(new Vector3(-69f, 0f, -4.6f), 4.6f, 90f, 2);
            AddSandbagWall(new Vector3(-69f, 0f, 8.4f), 4.6f, 90f, 2);
            AddCar("SpawnCarWest", new Vector3(-66f, 0f, -3.8f), 72f, Mat("CarRust"), true);

            AddEmergencyPole(new Vector3(-76f, 0f, -7.4f), new Color(1f, 0.12f, 0.08f));
            AddEmergencyPole(new Vector3(-74f, 0f, 11.4f), new Color(1f, 0.42f, 0.10f));

            AddBloodPool(new Vector3(-73f, 0f, 3.4f), 2.4f);
            AddRubblePile(new Vector3(-71f, 0f, -0.5f), 2.2f, 8, Mat("ConcreteDark"));
        }

        private static void DressNorthSpawn()
        {
            AddSandbagWall(new Vector3(27.2f, 0f, 55f), 5.4f, 0f, 2);
            AddSandbagWall(new Vector3(40.8f, 0f, 55f), 5.4f, 0f, 2);
            AddCar("SpawnCarNorth", new Vector3(38.2f, 0f, 61.5f), 24f, Mat("CarOlive"), true);

            AddEmergencyPole(new Vector3(42.5f, 0f, 50.5f), new Color(1f, 0.12f, 0.08f));

            AddBloodPool(new Vector3(33.5f, 0f, 57.5f), 2.2f);
            AddRubblePile(new Vector3(29f, 0f, 62.5f), 2.4f, 8, Mat("ConcreteB"));
        }

        private static void DressSouthSpawn()
        {
            AddSandbagWall(new Vector3(27.2f, 0f, -36f), 5.4f, 0f, 2);
            AddSandbagWall(new Vector3(40.8f, 0f, -36f), 5.4f, 0f, 2);
            AddCar("SpawnCarSouth", new Vector3(30.2f, 0f, -43.5f), 168f, Mat("CarBlue"), true);

            AddEmergencyPole(new Vector3(42.5f, 0f, -33f), new Color(1f, 0.12f, 0.08f));

            AddBloodPool(new Vector3(34f, 0f, -40.5f), 2.4f);
            AddRubblePile(new Vector3(37.5f, 0f, -44f), 2.0f, 7, Mat("ConcreteDark"));
        }

        /// <summary>Столб с аварийной лампой: цветной мигающий ориентир для зоны появления.</summary>
        private static void AddEmergencyPole(Vector3 position, Color color)
        {
            Cyl("EmergencyPole", position + Vector3.up * 1.6f, 0.10f, 3.2f, Mat("MetalDark"), _propsGroup, false);
            Box("EmergencyLamp", position + new Vector3(0f, 3.24f, 0f), new Vector3(0.34f, 0.34f, 0.34f),
                Mat(color.r > 0.5f && color.g < 0.3f ? "NeonRed" : "WindowWarm"), _propsGroup, null, false);

            Light light = AddPointLight("EmergencyLight", position + Vector3.up * 3.2f, color, 2.4f, 13f);
            AddFlicker(light, 0.8f);
            Reserve(position, 1.4f);
        }

        /// <summary>Стена из мешков с песком; длина задаётся вдоль локальной оси X.</summary>
        private static void AddSandbagWall(Vector3 position, float length, float yaw, int rows)
        {
            Transform wall = CreateGroup("SandbagWall", _propsGroup);
            wall.localPosition = position;
            wall.localRotation = Quaternion.Euler(0f, yaw, 0f);

            int bags = Mathf.Max(1, Mathf.RoundToInt(length / 1.05f));

            for (int row = 0; row < rows; row++)
            {
                float y = 0.24f + row * 0.44f;
                float offset = row % 2 == 0 ? 0f : 0.52f;

                for (int i = 0; i < bags; i++)
                {
                    float x = -length * 0.5f + 0.55f + i * 1.05f + offset;
                    if (x > length * 0.5f - 0.35f) continue;

                    Capsule("Sandbag", new Vector3(x, y, R(-0.05f, 0.05f)), 0.48f, 1.12f, Mat("Sandbag"), wall,
                        false, Quaternion.Euler(R(-5f, 5f), R(-6f, 6f), 90f + R(-4f, 4f)));
                }
            }

            AddBoxCollider(wall.gameObject, new Vector3(0f, rows * 0.28f, 0f), new Vector3(length, rows * 0.55f, 1.05f));
            Reserve(position, length * 0.5f + 0.8f);
        }

        #endregion

        #region Служебные

        /// <summary>Вешает на свет компонент мерцания с заданной глубиной.</summary>
        private static void AddFlicker(Light light, float amount)
        {
            if (light == null || amount <= 0f) return;

            LampFlicker flicker = light.gameObject.AddComponent<LampFlicker>();
            flicker.Configure(light.intensity, amount);
        }

        #endregion
    }
}
