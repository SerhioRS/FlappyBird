using Game.Core.Events;
using Game.Events;
using UnityEngine;

namespace Game.Weapons
{
    /// <summary>
    /// Воспроизводит общие эффекты по сообщениям шины, не выбирая цель и не меняя здоровье. Использует по
    /// одной системе частиц каждого вида на всю сцену.
    /// </summary>
    /// <remarks>
    /// Этот путь дополняет локальные эффекты <see cref="UnitWeapon"/>. В текущем коде приходит событие
    /// попадания, а событие начала выстрела компонент не публикует.
    /// </remarks>
    public sealed class CombatFeedbackService
    {
        /// <summary>Шина уведомлений о начале выстрела и принятом попадании.</summary>
        private readonly IEventBus _events;
        
        /// <summary>Общая вспышка, управляемая только <c>WeaponFiredEvent</c>.</summary>
        private readonly ParticleSystem _muzzleFlash;
        /// <summary>Система искр для пересечений с окружением.</summary>
        private readonly ParticleSystem _impactEffect; 
        /// <summary>Система частиц для сообщений о попаданиях по противнику.</summary>
        private readonly ParticleSystem _bloodSplash;
        /// <summary>Единственный источник звука начала выстрела в ветке общего сервиса.</summary>
        private readonly AudioSource _audioSource;
        
        /// <summary>Клип для уведомления о начале выстрела; отсутствие клипа не мешает показу вспышки.</summary>
        private readonly AudioClip _shootSound;
        /// <summary>Клип, запускаемый в мировой точке принятого попадания.</summary>
        private readonly AudioClip _hitSound;
        /// <summary>Громкость звука начала выстрела, переданная из настроек сцены.</summary>
        private readonly float _shootVolume;
        /// <summary>Громкость общего отклика в точке попадания.</summary>
        private readonly float _hitVolume;

        /// <summary>
        /// Создаёт вспомогательные объекты под общим родителем и подписывается на боевые события только после
        /// подготовки эффектов.
        /// </summary>
        /// <param name="events">Шина, на которой будут слушаться сообщения.</param>
        /// <param name="parent">Родитель создаваемых объектов сцены, обычно трансформ <c>GameBootstrap</c>.</param>
        /// <param name="flashMaterial">Материал коротких вспышек и искр.</param>
        /// <param name="bloodMaterial">Материал частиц при попадании во врага.</param>
        /// <param name="shootSound">Необязательный звук начала выстрела.</param>
        /// <param name="hitSound">Необязательный звук попадания.</param>
        /// <param name="shootVolume">Коэффициент громкости начала выстрела.</param>
        /// <param name="hitVolume">Коэффициент громкости попадания.</param>
        public CombatFeedbackService(
            IEventBus events, Transform parent, 
            Material flashMaterial, Material bloodMaterial, 
            AudioClip shootSound, AudioClip hitSound, 
            float shootVolume, float hitVolume)
        {
            _events = events;
            _shootSound = shootSound;
            _hitSound = hitSound;
            _shootVolume = shootVolume;
            _hitVolume = hitVolume;

            // Сервис не является MonoBehaviour. Создаваемым компонентам Unity нужен собственный объект в
            // сцене; родитель связывает его срок жизни с объектом сборки.
            var audioObj = new GameObject("WeaponAudio");
            audioObj.transform.SetParent(parent);
            _audioSource = audioObj.AddComponent<AudioSource>();
            _audioSource.playOnAwake = false;
            _audioSource.spatialBlend = 1f;

            // Вспышка и искры используют один материал, но разную длительность и размер. Для попадания по
            // противнику создаётся отдельная система с другой динамикой.
            _muzzleFlash = CreateEffect("Muzzle Flash", 0.18f, 15, new Vector3(0.05f, 0.05f, 0.05f),
                new Color(1f, 0.72f, 0.18f), new Color(1f, 0.18f, 0.025f), flashMaterial, parent);
                
            _impactEffect = CreateEffect("Bullet Impact", 0.28f, 8, new Vector3(0.04f, 0.04f, 0.04f),
                new Color(1f, 0.78f, 0.25f), new Color(1f, 0.28f, 0.06f), flashMaterial, parent);

            _bloodSplash = CreateBloodEffect("Blood Splash", 30, new Vector3(0.08f, 0.08f, 0.08f), bloodMaterial, parent);

            // Шина синхронная: после регистрации обработчики могут быть вызваны сразу. Поэтому все поля
            // эффектов и аудио к этому моменту должны быть настроены.
            _events.Subscribe<WeaponFiredEvent>(OnWeaponFired);
            _events.Subscribe<EntityHitEvent>(OnEntityHit);
        }

        /// <summary>
        /// Удаляет обе подписки. Вспомогательные объекты не уничтожаются этим методом, они остаются дочерними
        /// объектами переданного родителя.
        /// </summary>
        public void Dispose()
        {
            _events.Unsubscribe<WeaponFiredEvent>(OnWeaponFired);
            _events.Unsubscribe<EntityHitEvent>(OnEntityHit);
        }

        /// <summary>
        /// Запускает общую вспышку в точке события и при наличии клипа воспроизводит звук на источнике
        /// сервиса.
        /// </summary>
        /// <param name="e">Мировые координаты и направление вспышки.</param>
        private void OnWeaponFired(WeaponFiredEvent e)
        {
            EmitEffect(_muzzleFlash, e.Point, e.Direction, 15);
            
            // Позиция из сообщения используется только для частиц. PlayOneShot звучит у сохранённого
            // AudioSource, который здесь не перемещается к точке события.
            if (_shootSound != null)
            {
                _audioSource.pitch = Random.Range(0.9f, 1.1f);
                _audioSource.PlayOneShot(_shootSound, _shootVolume);
            }
        }

        /// <summary>
        /// Выбирает эффект по признаку попадания во врага, затем независимо от варианта воспроизводит звук в
        /// точке события.
        /// </summary>
        /// <param name="e">Точка, нормаль и вид поверхности, уже определённые обработчиком попаданий.</param>
        private void OnEntityHit(EntityHitEvent e)
        {
            if (e.IsEnemy)
            {
                // Небольшое смещение вдоль нормали выносит источник частиц из поверхности. В отличие от
                // локального эффекта бойца, направление здесь тоже задаёт нормаль.
                Vector3 spawnPos = e.Point + e.Normal * 0.1f;
                EmitEffect(_bloodSplash, spawnPos, e.Normal, 30);
            }
            else
            {
                EmitEffect(_impactEffect, e.Point, e.Normal, 12);
            }

            // PlayClipAtPoint привязывает звук к мировой позиции события. Наличие или отсутствие общего
            // клипа не затрагивает локальную реакцию UnitWeapon.
            if (_hitSound != null)
            {
                AudioSource.PlayClipAtPoint(_hitSound, e.Point, _hitVolume);
            }
        }

        /// <summary>
        /// Очищает предыдущий запуск общей системы, перемещает её и вручную выпускает новую порцию частиц.
        /// </summary>
        /// <param name="effect">Система выбранного вида, допускается <c>null</c>.</param>
        /// <param name="position">Новое положение источника в мире.</param>
        /// <param name="direction">
        /// Направление для <c>LookRotation</c>; при вырожденном векторе используется вертикаль.
        /// </param>
        /// <param name="count">Запрошенное число частиц с учётом лимита самой системы.</param>
        private static void EmitEffect(ParticleSystem effect, Vector3 position, Vector3 direction, int count)
        {
            if (effect == null) return;
            if (direction.sqrMagnitude < 0.0001f) direction = Vector3.up;
            
            // Несколько сообщений одного вида используют общий экземпляр. Новый запуск очищает предыдущие
            // частицы этого вида, а другие системы не затрагивает.
            effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            effect.transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction));
            effect.gameObject.SetActive(true);
            effect.Play(true);
            effect.Emit(count);
        }

        /// <summary>
        /// Подготавливает короткоживущую вспышку или искры с ручной эмиссией и уменьшением размера к концу
        /// жизни.
        /// </summary>
        /// <param name="effectName">Отображаемое имя объекта.</param>
        /// <param name="duration">Длительность одного цикла системы в секундах.</param>
        /// <param name="particleCount">Ограничение числа живых частиц.</param>
        /// <param name="startSize">Верхняя граница размеров; каждая ось может быть уменьшена до половины.</param>
        /// <param name="startColor">Исходный цвет и первая граница цветового диапазона.</param>
        /// <param name="endColor">Второй цвет диапазона.</param>
        /// <param name="material">Общий материал частиц.</param>
        /// <param name="parent">Родитель объекта в иерархии сцены.</param>
        /// <returns>Остановленная система для повторных запусков через <see cref="EmitEffect"/>.</returns>
        private static ParticleSystem CreateEffect(string effectName, float duration, int particleCount,
            Vector3 startSize, Color startColor, Color endColor, Material material, Transform parent)
        {
            var effectObject = new GameObject(effectName);
            effectObject.transform.SetParent(parent);
            var particles = effectObject.AddComponent<ParticleSystem>();
            // Останавливаем систему до изменения главного модуля. Автозапуск и зацикливание не нужны:
            // единственный источник команд — сообщения шины.
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.duration = duration;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.05f, 0.1f); 
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2f); 
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(startSize.x * 0.5f, startSize.x);
            main.startSizeY = new ParticleSystem.MinMaxCurve(startSize.y * 0.5f, startSize.y);
            main.startSizeZ = new ParticleSystem.MinMaxCurve(startSize.z * 0.5f, startSize.z);
            main.startColor = startColor;
            // В мировом пространстве движение родителя не меняет координаты уже выпущенных частиц. После
            // завершения объект эффекта выключается до следующего запуска.
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = particleCount;
            main.gravityModifier = 0f; 
            main.stopAction = ParticleSystemStopAction.Disable;
            // Выключается непрерывный поток, а не сама система. Ручной Emit использует заданную форму
            // конуса и лимит maxParticles.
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
            // Кривая задаёт долю исходного размера от 1 до 0. Рендерер разворачивает плоскость частицы к
            // камере и разделяет материал с другими эффектами.
            var size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f)));
            var renderer = effectObject.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard; 
            renderer.sharedMaterial = material; 
            return particles;
        }

        /// <summary>
        /// Создаёт систему с широким конусом разлёта, гравитацией и затуханием альфа-канала. Она не создаёт
        /// декали сама.
        /// </summary>
        /// <param name="effectName">Имя объекта эффекта.</param>
        /// <param name="particleCount">Предел одновременно существующих частиц.</param>
        /// <param name="startSize">Максимальные стартовые размеры по осям.</param>
        /// <param name="material">Материал для отображения частиц.</param>
        /// <param name="parent">Общий родитель в иерархии сцены.</param>
        /// <returns>Система для ветки попадания по противнику в <see cref="OnEntityHit"/>.</returns>
        private static ParticleSystem CreateBloodEffect(string effectName, int particleCount, Vector3 startSize, Material material, Transform parent)
        {
            var effectObject = new GameObject(effectName);
            effectObject.transform.SetParent(parent);
            var particles = effectObject.AddComponent<ParticleSystem>();
            // Перед настройкой очищаем возможную начальную эмиссию компонента. Жизнь отдельной частицы
            // выбирается независимо от длительности цикла системы.
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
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
            // Белый начальный цвет сохраняет оттенок материала. В отличие от короткой вспышки, траектория
            // меняется под действием гравитации.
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
            // Цвет остаётся белым, а прозрачность меняют три альфа-ключа: до половины времени частица
            // непрозрачна, затем исчезает.
            var color = particles.colorOverLifetime;
            color.enabled = true;
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0f, 1f) }
            );
            color.color = new ParticleSystem.MinMaxGradient(gradient);
            // К концу жизни остаётся 30% первоначального размера. Полное исчезновение обеспечивает нулевая
            // альфа, а не уменьшение геометрии до нуля.
            var size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.3f))); 
            var renderer = effectObject.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard; 
            renderer.sharedMaterial = material; 
            return particles;
        }
    }
}