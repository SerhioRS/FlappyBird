using Game.Configs;
using Game.Upgrades;
using UnityEngine;
using Game.Enemies;
using Game.Units;

namespace Game.Weapons
{
    /// <summary>
    /// Автоматический компонент бойца. При разрешении от системы наведения отсчитывает время, делает
    /// мгновенный запрос к физике и обходит его результаты до первого принятого пересечения.
    /// </summary>
    /// <remarks>
    /// Выбор цели не подменяет проверку попадания. Запрос идёт по фактическому направлению <c>_muzzle</c>, а
    /// тип объекта и последствия удара определяет <see cref="IWeaponHitHandler"/>.
    /// </remarks>
    public sealed class UnitWeapon : MonoBehaviour
    {
        /// <summary>
        /// Ёмкость буфера одного запроса. При заполнении сортируется только попавшая в буфер часть
        /// пересечений.
        /// </summary>
        private const int MaxHitsPerShot = 32;

        /// <summary>Трансформ, чьи мировая позиция и <c>forward</c> задают начало и направление луча.</summary>
        [SerializeField] private Transform _muzzle;

        /// <summary>Базовый интервал, урон и длина запроса для этого префаба.</summary>
        [SerializeField] private WeaponConfig _config;
        
        /// <summary>Общий материал локальной вспышки и искр на поверхности.</summary>
        [Header("Материалы эффектов")]
        [SerializeField] private Material _flashMaterial; 

        /// <summary>Материал локальных частиц при попадании в противника.</summary>
        [SerializeField] private Material _bloodMaterial; 

        /// <summary>Клип начала выстрела, проигрываемый локальным <c>AudioSource</c> даже при промахе.</summary>
        [Header("Звуки")]
        [SerializeField] private AudioClip _shootSound; 

        /// <summary>Необязательный клип в точке принятого пересечения, в том числе для бонуса.</summary>
        [SerializeField] private AudioClip _hitSound;   
        
        /// <summary>Громкость локального звука в диапазоне от 0 до 1.</summary>
        [SerializeField, Range(0f, 1f)] private float _shootVolume = 0.3f; 

        /// <summary>Громкость звука, создаваемого в точке попадания.</summary>
        [SerializeField, Range(0f, 1f)] private float _hitVolume = 0.5f;   

        /// <summary>Переиспользуемый трёхмерный источник звука на объекте компонента.</summary>
        private AudioSource _audioSource;
        /// <summary>Владелец, чей флаг <c>HasTarget</c> приостанавливает или разрешает таймер.</summary>
        private Unit _unit;

        /// <summary>
        /// Общий для последовательных запросов массив; действительны только первые <c>count</c> результатов.
        /// </summary>
        private readonly RaycastHit[] _hits = new RaycastHit[MaxHitsPerShot];

        /// <summary>Правила прохождения сквозь своих, изменения заряда бонуса и реакции на другие объекты.</summary>
        private IWeaponHitHandler _hitHandler;
        /// <summary>
        /// Актуальные коэффициенты отряда. Изменение скорострельности читается при каждом разрешённом
        /// обновлении.
        /// </summary>
        private PlayerUpgrades _upgrades;
        /// <summary>Игровые секунды, накопленные при наличии цели. При её потере значение не сбрасывается.</summary>
        private float _timer;
        /// <summary>Флаг, сбрасываемый при настройке. Текущий путь стрельбы его не проверяет.</summary>
        private bool _handlerWarningShown;
        
        /// <summary>Локальная система частиц, запускаемая до проверки пересечений.</summary>
        private ParticleSystem _muzzleFlash;
        /// <summary>Система искр для принятого попадания не по компоненту <c>Enemy</c>.</summary>
        private ParticleSystem _impactEffect; 
        /// <summary>Локальная система частиц, которую компонент ориентирует по направлению выстрела.</summary>
        private ParticleSystem _bloodSplash;  

        /// <summary>
        /// Один раз находит владельца, подготавливает источник звука и создаёт три переиспользуемые системы
        /// частиц для этого экземпляра.
        /// </summary>
        private void Awake()
        {
            // Компонент может находиться на самом бойце или внутри префаба. Поиск вверх по иерархии
            // выполняется один раз, до первого Update.
            _unit = GetComponentInParent<Unit>(); 

            // Если префаб уже содержит источник, используем его. Автозапуск отключён: момент
            // воспроизведения определяется таймером, а не активацией объекта.
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null) _audioSource = gameObject.AddComponent<AudioSource>();
            _audioSource.playOnAwake = false;
            _audioSource.spatialBlend = 1f; 

            // Вспышка, искры и эффект попадания по врагу живут независимо. Повторный запуск одного эффекта
            // не требует создавать новый GameObject для каждой частицы.
            _muzzleFlash = CreateEffect("Muzzle Flash", 0.18f, 15, new Vector3(0.05f, 0.05f, 0.05f),
                new Color(1f, 0.72f, 0.18f), new Color(1f, 0.18f, 0.025f), _flashMaterial);
                
            _impactEffect = CreateEffect("Bullet Impact", 0.28f, 8, new Vector3(0.04f, 0.04f, 0.04f),
                new Color(1f, 0.78f, 0.25f), new Color(1f, 0.28f, 0.06f), _flashMaterial);

            _bloodSplash = CreateBloodEffect("Blood Splash", 30, new Vector3(0.08f, 0.08f, 0.08f), _bloodMaterial);
                
            // Родитель задаёт срок жизни объектов эффекта. Сами частицы симулируются в мировом
            // пространстве, поэтому уже выпущенные частицы не следуют за бойцом.
            _muzzleFlash.transform.SetParent(transform, true);
            _impactEffect.transform.SetParent(transform, true);
            _bloodSplash.transform.SetParent(transform, true);
        }


        /// <summary>
        /// Создаёт систему вспышки или искр без зацикливания. Каждый новый запуск выполняется вручную.
        /// </summary>
        /// <param name="effectName">Имя нового объекта в иерархии Unity.</param>
        /// <param name="duration">Длительность цикла системы в секундах, не время жизни отдельной частицы.</param>
        /// <param name="particleCount">Предел одновременно живущих частиц.</param>
        /// <param name="startSize">Верхние границы стартового размера по трём осям; нижние вдвое меньше.</param>
        /// <param name="startColor">Исходный цвет частиц и один из цветов диапазона.</param>
        /// <param name="endColor">Второй цвет диапазона модуля <c>colorOverLifetime</c>.</param>
        /// <param name="material">Разделяемый материал рендерера.</param>
        /// <returns>Настроенная система без автоматической эмиссии, готовая к <see cref="EmitEffect"/>.</returns>
        private static ParticleSystem CreateEffect(string effectName, float duration, int particleCount,
            Vector3 startSize, Color startColor, Color endColor, Material material)
        {
            var effectObject = new GameObject(effectName);
            var particles = effectObject.AddComponent<ParticleSystem>();
            // Вновь добавленная система может уже проигрываться. Останавливаем и очищаем её до настройки
            // длительности, автозапуска и режима симуляции.
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            
            var main = particles.main;
            main.duration = duration;
            main.loop = false;
            main.playOnAwake = false;
            // Время жизни и скорость выбираются отдельно для каждой частицы. Независимый разброс по трём
            // осям уменьшает визуальную повторяемость.
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.05f, 0.1f); 
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2f); 
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(startSize.x * 0.5f, startSize.x);
            main.startSizeY = new ParticleSystem.MinMaxCurve(startSize.y * 0.5f, startSize.y);
            main.startSizeZ = new ParticleSystem.MinMaxCurve(startSize.z * 0.5f, startSize.z);
            main.startColor = startColor;
            // Система перемещается к месту следующего события, но симуляция идёт в координатах мира. После
            // завершения выключается объект эффекта, не сам боец.
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = particleCount;
            main.gravityModifier = 0f; 
            main.stopAction = ParticleSystemStopAction.Disable;

            // Обычный поток частиц не нужен: их число задаётся явным вызовом Emit. Модуль формы задаёт
            // конус направлений при таком запуске.
            var emission = particles.emission;
            emission.enabled = false;
            
            var shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 15f; 
            shape.radius = 0.01f;

            var color = particles.colorOverLifetime;
            color.enabled = true;
            color.color = new ParticleSystem.MinMaxGradient(startColor, endColor);

            // За время жизни частица уменьшается до нуля. Ориентация Billboard разворачивает её плоскость к
            // камере, не меняя траекторию.
            var size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f)));

            var renderer = effectObject.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard; 
            renderer.sharedMaterial = material; 

            return particles;
        }

        /// <summary>
        /// Создаёт систему более долгоживущих частиц с гравитацией, широким разбросом и постепенным
        /// исчезновением.
        /// </summary>
        /// <param name="effectName">Имя объекта эффекта.</param>
        /// <param name="particleCount">Максимум частиц в этой системе.</param>
        /// <param name="startSize">Максимальные начальные размеры по осям.</param>
        /// <param name="material">Материал, задающий вид частиц при белом стартовом цвете.</param>
        /// <returns>Остановленная система, которую можно разместить в точке попадания и запустить вручную.</returns>
        private static ParticleSystem CreateBloodEffect(string effectName, int particleCount, Vector3 startSize, Material material)
        {
            var effectObject = new GameObject(effectName);
            var particles = effectObject.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            
            // По сравнению с короткими искрами частицы живут дольше. Длительность всей системы и время
            // жизни одной частицы задаются независимо.
            var main = particles.main;
            main.duration = 0.5f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.6f); 
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 6f); 
            
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(startSize.x * 0.5f, startSize.x);
            main.startSizeY = new ParticleSystem.MinMaxCurve(startSize.y * 0.5f, startSize.y);
            main.startSizeZ = new ParticleSystem.MinMaxCurve(startSize.z * 0.5f, startSize.z);
            
            // Белый цвет не переокрашивает текстуру материала. Мировая симуляция и усиленная гравитация
            // отделяют движение частиц от последующих поворотов модели.
            main.startColor = Color.white; 
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = particleCount;
            main.gravityModifier = 2f; 
            main.stopAction = ParticleSystemStopAction.Disable;

            var emission = particles.emission;
            emission.enabled = false;
            
            var shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 45f; 
            shape.radius = 0.05f;

            // Цветовые ключи сохраняют белый оттенок. Альфа остаётся единичной до середины жизни, затем
            // плавно убывает к нулю.
            var color = particles.colorOverLifetime;
            color.enabled = true;
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0f, 1f) }
            );
            color.color = new ParticleSystem.MinMaxGradient(gradient);

            // К концу жизни размер падает до 30% исходного. Полное исчезновение достигается прозрачностью,
            // а не обнулением размера.
            var size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.3f))); 

            var renderer = effectObject.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard; 
            renderer.sharedMaterial = material; 

            return particles;
        }

        /// <summary>
        /// Назначает правила попаданий и источник улучшений при выдаче бойца. Уже накопленное время не
        /// обнуляется.
        /// </summary>
        /// <param name="hitHandler">Обработчик, принимающий решение по каждому коллайдеру.</param>
        /// <param name="upgrades">Общая модель, из которой читается коэффициент скорострельности.</param>
        public void Compose(IWeaponHitHandler hitHandler, PlayerUpgrades upgrades)
        {
            _upgrades = upgrades;
            _hitHandler = hitHandler;
            _handlerWarningShown = false;
        }

        /// <summary>
        /// Пока разрешена стрельба, накапливает игровое время, пересчитывает фактическую задержку и выполняет
        /// не более одного выстрела за кадр.
        /// </summary>
        private void Update()
        {
            if (_hitHandler == null || _config == null || _muzzle == null || _upgrades == null) return;

            // Если найден владелец, отсутствие цели замораживает уже накопленное время. После нового
            // захвата отсчёт продолжится с того же места. Без владельца проверка пропускается.
            if (_unit != null && !_unit.HasTarget) return;

            _timer += Time.deltaTime;

            // Здесь коэффициент вычитается из интервала, а не делит его. Например, при Interval = 1,3 и
            // множителе 1 итоговая задержка равна 0,3 с. Оба ограничения снизу равны 0,01.
            float multiplier = Mathf.Max(_upgrades.FireRateMultiplier, 0.01f);
            float actualDelay = Mathf.Max(_config.Interval - multiplier, 0.01f);

            if (_timer < actualDelay) return;

            // Обнуляем счётчик, а не вычитаем задержку. При длинном кадре пропущенные интервалы не
            // превращаются в несколько выстрелов подряд.
            _timer = 0f;
            Fire();
        }

        /// <summary>
        /// Запускает локальные эффекты, запрашивает пересечения по направлению модели и передаёт их
        /// обработчику от ближнего к дальнему.
        /// </summary>
        /// <remarks>
        /// Промах не отменяет вспышку. Принятое пересечение завершает обход независимо от того, произошла
        /// потеря HP, зарядился бонус или встретилось препятствие.
        /// </remarks>
        private void Fire()
        {
            // HasTarget только разрешил выстрел: координаты выбранного врага сюда не передаются. Из-за
            // незавершённого поворота луч может пройти мимо него.
            Vector3 origin = _muzzle.position;
            Vector3 direction = _muzzle.forward;
            
            // Эти эффекты принадлежат компоненту. WeaponFiredEvent в этом пути не публикуется, поэтому
            // одноимённый обработчик общего сервиса здесь не запускается.
            EmitEffect(_muzzleFlash, origin, direction, 15);
            PlayShootSound();

            // В запрос включены триггеры, иначе предмет с триггерным коллайдером не получил бы попадание.
            // Буфер выделен заранее, и Unity не гарантирует порядок выдачи результатов.
            int count = Physics.RaycastNonAlloc(
                origin, direction, _hits, _config.Range,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);

            if (count <= 0) return;

            // Сортируем только заполненный префикс массива. За его пределами могут остаться данные от более
            // длинного предыдущего запроса.
            SortByDistance(count);

            for (int i = 0; i < count; i++)
            {
                if (_hits[i].collider == null) continue;

                var hit = new WeaponHit(_config.Damage, direction, in _hits[i]);

                // Отказ обработчика означает «идти дальше», например для своего бойца. Принятие уже
                // включает все игровые последствия, ниже остаются только локальный визуал и звук.
                if (!_hitHandler.TryConsume(in hit)) continue;

                // Для локального эффекта тип определяется отдельно через родителя коллайдера, а не по
                // реестру. На этом этапе общий обработчик мог уже вернуть погибшего врага в пул.
                bool isEnemy = _hits[i].collider.GetComponentInParent<Enemy>() != null; 
                
                if (isEnemy)
                {
                    Vector3 spawnPos = _hits[i].point + _hits[i].normal * 0.1f;
                    EmitEffect(_bloodSplash, spawnPos, direction, 30);
                }
                else
                {
                    EmitEffect(_impactEffect, _hits[i].point, _hits[i].normal, 12);
                }

                // Звук привязан к мировой точке, а не к источнику на бойце. У общего сервиса есть отдельный
                // отклик на EntityHitEvent, если ему тоже назначен клип.
                if (_hitSound != null)
                {
                    AudioSource.PlayClipAtPoint(_hitSound, _hits[i].point, _hitVolume);
                }

                break; 
            }
        }

        /// <summary>
        /// При наличии клипа воспроизводит его у источника с небольшим случайным изменением высоты звука.
        /// </summary>
        private void PlayShootSound()
        {
            if (_audioSource != null && _shootSound != null)
            {
                // Меняется высота воспроизведения этого источника, а не исходный AudioClip. Громкость
                // каждой команды задаётся отдельно.
                _audioSource.pitch = Random.Range(0.9f, 1.1f);
                _audioSource.PlayOneShot(_shootSound, _shootVolume);
            }
        }

        /// <summary>
        /// Переносит и поворачивает локальную систему, затем вручную выпускает заданную порцию частиц.
        /// </summary>
        /// <param name="effect">Переиспользуемая система; пустая ссылка игнорируется.</param>
        /// <param name="position">Точка размещения эффекта.</param>
        /// <param name="direction">Вектор ориентации. При почти нулевой длине заменяется направлением вверх.</param>
        /// <param name="count">Запрошенное число частиц; реальный максимум ограничен настройкой системы.</param>
        private static void EmitEffect(ParticleSystem effect, Vector3 position, Vector3 direction, int count)
        {
            if (effect == null) return;

            if (direction.sqrMagnitude < 0.0001f) direction = Vector3.up;
            
            // Очищаем остатки предыдущего запуска перед переносом. После stopAction = Disable объект может
            // быть неактивен, поэтому перед Play он явно включается.
            effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            effect.transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction));
            
            effect.gameObject.SetActive(true);
            effect.Play(true);
            effect.Emit(count);
        }

        /// <summary>
        /// Сортирует заполненную часть буфера по возрастанию дистанции методом вставок, без дополнительного
        /// списка.
        /// </summary>
        /// <param name="count">Число результатов текущего запроса, не полная длина массива.</param>
        private void SortByDistance(int count)
        {
            // Перед каждой итерацией диапазон слева уже упорядочен. Текущий элемент сохраняем отдельно,
            // чтобы можно было сдвинуть более далёкие результаты вправо.
            for (int i = 1; i < count; i++)
            {
                RaycastHit current = _hits[i];
                int j = i - 1;
                // Строгое сравнение не переставляет равные расстояния. Их исходный взаимный порядок
                // остаётся таким, каким его вернул физический движок.
                while (j >= 0 && _hits[j].distance > current.distance)
                {
                    _hits[j + 1] = _hits[j];
                    j--;
                }
                _hits[j + 1] = current;
            }
        }
    }
}