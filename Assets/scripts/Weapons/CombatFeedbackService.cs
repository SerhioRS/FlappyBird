using System.Collections.Generic;
using Game.Core.Entities;
using Game.Core.Events;
using Game.Events;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Weapons
{
    /// <summary>
    /// РЎС†РµРЅРѕРІС‹Р№ СЃРµСЂРІРёСЃ РІРёР·СѓР°Р»СЊРЅРѕРіРѕ РѕС‚РєР»РёРєР°: РІСЃРїС‹С€РєР°, С‚СЂР°СЃСЃРµСЂ, СЃРІРµС‚, РіРёР»СЊР·Р°, РєСЂРѕРІСЊ, РёСЃРєСЂС‹ Рё Р·РІСѓРє. РџРѕРґРїРёСЃР°РЅ РЅР°
    /// СЃРѕР±С‹С‚РёСЏ РІС‹СЃС‚СЂРµР»Р° Рё РїРѕРїР°РґР°РЅРёСЏ Рё РЅРµ РјРµРЅСЏРµС‚ Р·РґРѕСЂРѕРІСЊРµ, С†РµР»СЊ РёР»Рё СЃРѕСЃС‚Р°РІ РѕС‚СЂСЏРґР°.
    /// </summary>
    /// <remarks>
    /// Р­С„С„РµРєС‚С‹ Р¶РёРІСѓС‚ РІ РїСѓР»Р°С… Рё РЅРµ РѕС‡РёС‰Р°СЋС‚ РґСЂСѓРі РґСЂСѓРіР°: РЅРµСЃРєРѕР»СЊРєРѕ РІС‹СЃС‚СЂРµР»РѕРІ РІ РѕРґРЅРѕРј РєР°РґСЂРµ РЅРµ СЃС‚РёСЂР°СЋС‚ РїСЂРµРґС‹РґСѓС‰РёРµ
    /// С‡Р°СЃС‚РёС†С‹. Р‘СЋРґР¶РµС‚ Рё РґРёСЃС‚Р°РЅС†РёРѕРЅРЅРѕРµ РѕС‚СЃРµС‡РµРЅРёРµ РѕРіСЂР°РЅРёС‡РёРІР°СЋС‚ РЅР°РіСЂСѓР·РєСѓ РїСЂРё РІС‹СЃРѕРєРѕР№ СЃРєРѕСЂРѕСЃС‚СЂРµР»СЊРЅРѕСЃС‚Рё РѕС‚СЂСЏРґР°.
    /// </remarks>
    public sealed class CombatFeedbackService
    {
        /// <summary>Р§РёСЃР»Рѕ РѕРґРЅРѕРІСЂРµРјРµРЅРЅС‹С… Р»РёРЅРёР№ С‚СЂР°СЃСЃРµСЂР°. РџРµСЂРµРёСЃРїРѕР»СЊР·СѓРµС‚СЃСЏ РїРѕ РєСЂСѓРіСѓ.</summary>
        private const int TracerCount = 18;
        /// <summary>Р§РёСЃР»Рѕ РіРёР»СЊР· РІ РїСѓР»Рµ.</summary>
        private const int ShellCount = 20;
        /// <summary>Р§РёСЃР»Рѕ РІСЃРїС‹С€РµРє СЃРІРµС‚Р°; Р±РѕР»СЊС€Рµ РЅРµ РЅСѓР¶РЅРѕ РїСЂРё РєРѕСЂРѕС‚РєРѕРј РІСЂРµРјРµРЅРё Р¶РёР·РЅРё.</summary>
        private const int LightCount = 6;
        /// <summary>Р§РёСЃР»Рѕ РіРѕР»РѕСЃРѕРІ РґР»СЏ РїСЂРѕСЃС‚СЂР°РЅСЃС‚РІРµРЅРЅРѕРіРѕ Р·РІСѓРєР°.</summary>
        private const int AudioVoices = 10;
        /// <summary>Р§РёСЃР»Рѕ РєРѕРјРёРєСЃ-Р±РµСЂСЃС‚РѕРІ РґР»СЏ РєСЂРёС‚РёС‡РµСЃРєРёС… РїРѕРїР°РґР°РЅРёР№.</summary>
        private const int BurstCount = 8;

        /// <summary>Р’СЂРµРјСЏ Р¶РёР·РЅРё С‚СЂР°СЃСЃРµСЂР° РІ СЃРµРєСѓРЅРґР°С….</summary>
        private const float TracerLife = 0.055f;
        /// <summary>Р’СЂРµРјСЏ Р¶РёР·РЅРё РІСЃРїС‹С€РєРё СЃРІРµС‚Р°.</summary>
        private const float LightLife = 0.06f;
        /// <summary>Р’СЂРµРјСЏ Р¶РёР·РЅРё РіРёР»СЊР·С‹.</summary>
        private const float ShellLife = 0.9f;
        /// <summary>Р’СЂРµРјСЏ Р¶РёР·РЅРё РєРѕРјРёРєСЃ-Р±РµСЂСЃС‚Р°.</summary>
        private const float BurstLife = 0.14f;
        /// <summary>РњР°РєСЃРёРјР°Р»СЊРЅР°СЏ РґРёСЃС‚Р°РЅС†РёСЏ РѕС‚ РєР°РјРµСЂС‹, РїРѕСЃР»Рµ РєРѕС‚РѕСЂРѕР№ СЌС„С„РµРєС‚ РЅРµ СЃРѕР·РґР°С‘С‚СЃСЏ.</summary>
        private const float MaxEffectDistance = 55f;
        /// <summary>РЎС‚РѕРёРјРѕСЃС‚СЊ СЌС„С„РµРєС‚РѕРІ, РєРѕС‚РѕСЂСѓСЋ РјРѕР¶РЅРѕ РїРѕС‚СЂР°С‚РёС‚СЊ Р·Р° РѕРґРёРЅ РєР°РґСЂ.</summary>
        private const int EffectsPerFrame = 64;

        /// <summary>РЁРёРЅР° СЃРѕРѕР±С‰РµРЅРёР№ Рѕ РІС‹СЃС‚СЂРµР»Рµ Рё РїСЂРёРЅСЏС‚РѕРј РїРѕРїР°РґР°РЅРёРё.</summary>
        private readonly IEventBus _events;
        /// <summary>РСЃС‚РѕС‡РЅРёРє РєР°РјРµСЂС‹ РґР»СЏ РѕС‚СЃРµС‡РµРЅРёСЏ Рё РѕСЂРёРµРЅС‚Р°С†РёРё РєРѕРјРёРєСЃ-Р±РµСЂСЃС‚Р°.</summary>
        private readonly ICameraProvider _cameras;
        /// <summary>РљР»РёРї РЅР°С‡Р°Р»Р° РІС‹СЃС‚СЂРµР»Р° РёР· РЅР°СЃС‚СЂРѕРµРє СЃС†РµРЅС‹.</summary>
        private readonly AudioClip _shootSound;
        /// <summary>РљР»РёРї РїРѕРїР°РґР°РЅРёСЏ РёР· РЅР°СЃС‚СЂРѕРµРє СЃС†РµРЅС‹.</summary>
        private readonly AudioClip _hitSound;
        /// <summary>Р“СЂРѕРјРєРѕСЃС‚СЊ РЅР°С‡Р°Р»Р° РІС‹СЃС‚СЂРµР»Р°.</summary>
        private readonly float _shootVolume;
        /// <summary>Р“СЂРѕРјРєРѕСЃС‚СЊ РїРѕРїР°РґР°РЅРёСЏ.</summary>
        private readonly float _hitVolume;

        /// <summary>РћР±С‰РёР№ СЂРѕРґРёС‚РµР»СЊ РІСЃРµС… РІСЂРµРјРµРЅРЅС‹С… РѕР±СЉРµРєС‚РѕРІ СЃРµСЂРІРёСЃР°.</summary>
        private readonly Transform _root;
        /// <summary>РЎРѕР·РґР°РЅРЅС‹Рµ РІ СЂР°РЅС‚Р°Р№РјРµ РјР°С‚РµСЂРёР°Р»С‹, РјРµС€Рё Рё С‚РµРєСЃС‚СѓСЂС‹ РґР»СЏ РѕСЃРІРѕР±РѕР¶РґРµРЅРёСЏ РїСЂРё СЂР°Р·Р±РѕСЂРєРµ СЃС†РµРЅС‹.</summary>
        private readonly List<Object> _createdAssets = new();

        /// <summary>РЎРёСЃС‚РµРјР° СЏСЂРєРѕРіРѕ СЏРґСЂР° РІСЃРїС‹С€РєРё.</summary>
        private readonly ParticleSystem _muzzleFlash;
        /// <summary>РљРѕСЂРѕС‚РєРёР№ РґС‹Рј Сѓ РґСѓР»Р°.</summary>
        private readonly ParticleSystem _muzzleSmoke;
        /// <summary>РСЃРєСЂС‹ РїСЂРё РїРѕРїР°РґР°РЅРёРё РІ РѕРєСЂСѓР¶РµРЅРёРµ Рё Р±РµР»С‹Рµ Р±СЂС‹Р·РіРё РїСЂРё РєСЂРёС‚Рµ.</summary>
        private readonly ParticleSystem _impactSparks;
        /// <summary>РџС‹Р»СЊ РѕС‚ РїРѕРїР°РґР°РЅРёСЏ РІ РїРѕРІРµСЂС…РЅРѕСЃС‚СЊ.</summary>
        private readonly ParticleSystem _impactDust;
        /// <summary>РћСЃРЅРѕРІРЅРѕР№ РЅР°РїСЂР°РІР»РµРЅРЅС‹Р№ РїРѕС‚РѕРє РєСЂРѕРІРё.</summary>
        private readonly ParticleSystem _bloodSpray;
        /// <summary>РњСЏРіРєРёР№ С‚СѓРјР°РЅ РєСЂРѕРІРё РґР»СЏ РѕР±СЉС‘РјР°.</summary>
        private readonly ParticleSystem _bloodMist;
        /// <summary>Р‘РѕР»РµРµ С‚СЏР¶С‘Р»С‹Рµ РєР°РїР»Рё, СЂР°СЃС‚СЏРЅСѓС‚С‹Рµ РїРѕ СЃРєРѕСЂРѕСЃС‚Рё.</summary>
        private readonly ParticleSystem _bloodDrops;

        /// <summary>РџРµСЂРµРёСЃРїРѕР»СЊР·СѓРµРјС‹Рµ Р»РёРЅРёРё С‚СЂР°СЃСЃРµСЂРѕРІ.</summary>
        private readonly LineRenderer[] _tracers;
        /// <summary>РћСЃС‚Р°С‚РѕРє РІСЂРµРјРµРЅРё РєР°Р¶РґРѕР№ Р»РёРЅРёРё.</summary>
        private readonly float[] _tracerTimers;
        /// <summary>РЎР»РµРґСѓСЋС‰Р°СЏ Р»РёРЅРёСЏ РґР»СЏ РІС‹РґР°С‡Рё.</summary>
        private int _tracerCursor;

        /// <summary>РџРµСЂРµРёСЃРїРѕР»СЊР·СѓРµРјС‹Рµ С‚РѕС‡РµС‡РЅС‹Рµ РёСЃС‚РѕС‡РЅРёРєРё СЃРІРµС‚Р°.</summary>
        private readonly Light[] _muzzleLights;
        /// <summary>РћСЃС‚Р°С‚РѕРє РІСЂРµРјРµРЅРё РєР°Р¶РґРѕРіРѕ РёСЃС‚РѕС‡РЅРёРєР°.</summary>
        private readonly float[] _lightTimers;
        /// <summary>РќР°С‡Р°Р»СЊРЅР°СЏ СЏСЂРєРѕСЃС‚СЊ РєР°Р¶РґРѕРіРѕ РёСЃС‚РѕС‡РЅРёРєР°.</summary>
        private readonly float[] _lightIntensities;
        /// <summary>РЎР»РµРґСѓСЋС‰РёР№ РёСЃС‚РѕС‡РЅРёРє РґР»СЏ РІС‹РґР°С‡Рё.</summary>
        private int _lightCursor;

        /// <summary>РџСѓР» РіРёР»СЊР·.</summary>
        private readonly ShellCasing[] _shells;
        /// <summary>РЎР»РµРґСѓСЋС‰Р°СЏ РіРёР»СЊР·Р° РґР»СЏ РІС‹РґР°С‡Рё.</summary>
        private int _shellCursor;

        /// <summary>РџСѓР» РєРѕРјРёРєСЃ-Р±РµСЂСЃС‚РѕРІ.</summary>
        private readonly ComicBurst[] _bursts;
        /// <summary>РЎР»РµРґСѓСЋС‰РёР№ Р±РµСЂСЃС‚ РґР»СЏ РІС‹РґР°С‡Рё.</summary>
        private int _burstCursor;

        /// <summary>РџСЂРѕСЃС‚СЂР°РЅСЃС‚РІРµРЅРЅС‹Рµ РёСЃС‚РѕС‡РЅРёРєРё Р·РІСѓРєР°, РёСЃРїРѕР»СЊР·СѓРµРјС‹Рµ РїРѕ РєСЂСѓРіСѓ.</summary>
        private readonly AudioSource[] _audioVoices;
        /// <summary>РЎР»РµРґСѓСЋС‰РёР№ РіРѕР»РѕСЃ РґР»СЏ РІС‹РґР°С‡Рё.</summary>
        private int _audioCursor;

        /// <summary>РљРІР°Рґ РґР»СЏ РєРѕРјРёРєСЃ-Р±РµСЂСЃС‚Р° Рё РґСЂСѓРіРёС… РїР»РѕСЃРєРёС… СЌС„С„РµРєС‚РѕРІ.</summary>
        private readonly Mesh _quadMesh;

        /// <summary>РљР°РґСЂ, РґР»СЏ РєРѕС‚РѕСЂРѕРіРѕ СѓР¶Рµ РїРѕСЃС‡РёС‚Р°РЅ РѕСЃС‚Р°С‚РѕРє Р±СЋРґР¶РµС‚Р°.</summary>
        private int _budgetFrame = -1;
        /// <summary>РЎРєРѕР»СЊРєРѕ РµС‰С‘ СЌС„С„РµРєС‚РѕРІ СЂР°Р·СЂРµС€РµРЅРѕ РІ С‚РµРєСѓС‰РµРј РєР°РґСЂРµ.</summary>
        private int _budgetLeft;
        /// <summary>Р—Р°С‰РёС‚Р° РѕС‚ РїРѕРІС‚РѕСЂРЅРѕРіРѕ Dispose.</summary>
        private bool _disposed;

        /// <summary>
        /// РЎРѕР·РґР°С‘С‚ РїСѓР»С‹ СЌС„С„РµРєС‚РѕРІ, РјР°С‚РµСЂРёР°Р»С‹ Рё РёСЃС‚РѕС‡РЅРёРєРё Р·РІСѓРєР°, Р·Р°С‚РµРј РїРѕРґРїРёСЃС‹РІР°РµС‚СЃСЏ РЅР° Р±РѕРµРІС‹Рµ СЃРѕР±С‹С‚РёСЏ.
        /// </summary>
        /// <param name="events">РЁРёРЅР° СЃРѕРѕР±С‰РµРЅРёР№ Рѕ РІС‹СЃС‚СЂРµР»Рµ Рё РїРѕРїР°РґР°РЅРёРё.</param>
        /// <param name="parent">Р РѕРґРёС‚РµР»СЊ РІСЂРµРјРµРЅРЅС‹С… РѕР±СЉРµРєС‚РѕРІ, РѕР±С‹С‡РЅРѕ С‚СЂР°РЅСЃС„РѕСЂРј <c>GameBootstrap</c>.</param>
        /// <param name="cameras">РџСЂРѕРІР°Р№РґРµСЂ РєР°РјРµСЂС‹ РґР»СЏ РѕС‚СЃРµС‡РµРЅРёСЏ Рё РѕСЂРёРµРЅС‚Р°С†РёРё СЌРєСЂР°РЅРЅС‹С… СЌС„С„РµРєС‚РѕРІ.</param>
        /// <param name="flashMaterial">Р—Р°РїР°СЃРЅРѕР№ РјР°С‚РµСЂРёР°Р» РІСЃРїС‹С€РµРє Рё РёСЃРєСЂ.</param>
        /// <param name="bloodMaterial">РњР°С‚РµСЂРёР°Р» СЃ С‚РµРєСЃС‚СѓСЂРѕР№ РєСЂРѕРІРё РґР»СЏ С‡Р°СЃС‚РёС†.</param>
        /// <param name="shootSound">РќРµРѕР±СЏР·Р°С‚РµР»СЊРЅС‹Р№ Р·РІСѓРє РЅР°С‡Р°Р»Р° РІС‹СЃС‚СЂРµР»Р°.</param>
        /// <param name="hitSound">РќРµРѕР±СЏР·Р°С‚РµР»СЊРЅС‹Р№ Р·РІСѓРє РїРѕРїР°РґР°РЅРёСЏ.</param>
        /// <param name="shootVolume">Р“СЂРѕРјРєРѕСЃС‚СЊ РЅР°С‡Р°Р»Р° РІС‹СЃС‚СЂРµР»Р°.</param>
        /// <param name="hitVolume">Р“СЂРѕРјРєРѕСЃС‚СЊ РїРѕРїР°РґР°РЅРёСЏ.</param>
        public CombatFeedbackService(
            IEventBus events, Transform parent, ICameraProvider cameras,
            Material flashMaterial, Material bloodMaterial,
            AudioClip shootSound, AudioClip hitSound,
            float shootVolume, float hitVolume)
        {
            _events = events;
            _cameras = cameras;
            _shootSound = shootSound;
            _hitSound = hitSound;
            _shootVolume = shootVolume;
            _hitVolume = hitVolume;

            var rootObject = new GameObject("Combat VFX");
            _root = rootObject.transform;
            _root.SetParent(parent, false);

            Material muzzleMaterial = CreateMaterial("Game/MuzzleFlash");
            if (muzzleMaterial == null) muzzleMaterial = flashMaterial;
            else
            {
                muzzleMaterial.SetColor("_Color", new Color(1.8f, 0.65f, 0.12f, 1f));
                muzzleMaterial.SetColor("_CoreColor", new Color(7f, 4.5f, 2f, 1f));
                muzzleMaterial.SetFloat("_Intensity", 1f);
            }

            Material smokeMaterial = CreateMaterial("Game/Smoke");
            if (smokeMaterial == null) smokeMaterial = CreateFallbackParticleMaterial();
            else
            {
                smokeMaterial.SetColor("_Color", new Color(0.32f, 0.29f, 0.26f, 0.5f));
                smokeMaterial.SetFloat("_SoftDistance", 0.5f);
                smokeMaterial.SetFloat("_NoiseScale", 4.5f);
            }

            Material sparkMaterial = CreateMaterial("Game/Spark");
            if (sparkMaterial == null) sparkMaterial = flashMaterial;
            else
            {
                sparkMaterial.SetColor("_Color", new Color(3f, 1.5f, 0.4f, 1f));
                sparkMaterial.SetFloat("_Intensity", 1f);
            }

            Material bloodParticleMaterial = CreateMaterial("Game/BloodParticle");
            if (bloodParticleMaterial == null) bloodParticleMaterial = bloodMaterial;
            else
            {
                Texture bloodTexture = bloodMaterial != null ? bloodMaterial.mainTexture : null;
                if (bloodTexture != null)
                {
                    bloodParticleMaterial.SetTexture("_BaseMap", bloodTexture);
                    bloodParticleMaterial.SetColor("_Color", Color.white);
                }
                else
                {
                    // Без текстуры белые частицы выглядели бы как снег. Тёмно-красный тинт сохраняет кровь.
                    bloodParticleMaterial.SetColor("_Color", new Color(0.62f, 0.02f, 0.02f, 1f));
                }

                bloodParticleMaterial.SetFloat("_SoftDistance", 0.3f);
                bloodParticleMaterial.SetFloat("_AlphaPower", 1f);
            }

            Material tracerMaterial = CreateMaterial("Game/Tracer");
            if (tracerMaterial == null) tracerMaterial = CreateFallbackUnlitMaterial(Color.white);
            else
            {
                tracerMaterial.SetColor("_Color", new Color(2.5f, 1.6f, 0.7f, 1f));
                tracerMaterial.SetFloat("_Intensity", 1f);
            }

            Material comicMaterial = CreateMaterial("Game/ComicBurst");
            if (comicMaterial == null) comicMaterial = CreateFallbackUnlitMaterial(Color.white);
            else
            {
                comicMaterial.SetColor("_Color", new Color(3.5f, 2.8f, 1.1f, 1f));
                comicMaterial.SetColor("_InkColor", new Color(0.05f, 0.02f, 0f, 1f));
                comicMaterial.SetFloat("_Progress", 1f);
            }

            Material shellMaterial = CreateFallbackUnlitMaterial(new Color(0.85f, 0.6f, 0.22f, 1f));

            _muzzleFlash = CreateParticles(
                "Muzzle Flash", muzzleMaterial, 48,
                new ParticleSystem.MinMaxCurve(0.04f, 0.08f),
                new ParticleSystem.MinMaxCurve(0.5f, 1.6f),
                new ParticleSystem.MinMaxCurve(0.12f, 0.24f),
                0f, 18f, ParticleSystemRenderMode.Billboard,
                MakeGradient(
                    new[] { Color.white, new Color(1f, 0.85f, 0.35f, 1f), new Color(1f, 0.35f, 0.05f, 1f) },
                    new[] { 0f, 0.22f, 1f },
                    new[] { 1f, 0.85f, 0f },
                    new[] { 0f, 0.45f, 1f }),
                new AnimationCurve(new Keyframe(0f, 0.65f), new Keyframe(0.35f, 1f), new Keyframe(1f, 1.35f)));

            _muzzleSmoke = CreateParticles(
                "Muzzle Smoke", smokeMaterial, 24,
                new ParticleSystem.MinMaxCurve(0.25f, 0.5f),
                new ParticleSystem.MinMaxCurve(0.25f, 0.8f),
                new ParticleSystem.MinMaxCurve(0.1f, 0.22f),
                -0.04f, 15f, ParticleSystemRenderMode.Billboard,
                MakeGradient(
                    new[] { new Color(0.7f, 0.7f, 0.7f, 1f), new Color(0.45f, 0.45f, 0.45f, 1f) },
                    new[] { 0f, 1f },
                    new[] { 0.45f, 0.25f, 0f },
                    new[] { 0f, 0.35f, 1f }),
                new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(1f, 1.6f)));

            _impactSparks = CreateParticles(
                "Impact Sparks", sparkMaterial, 56,
                new ParticleSystem.MinMaxCurve(0.12f, 0.3f),
                new ParticleSystem.MinMaxCurve(3.5f, 7.5f),
                new ParticleSystem.MinMaxCurve(0.025f, 0.06f),
                1.6f, 32f, ParticleSystemRenderMode.Stretch,
                MakeGradient(
                    new[] { Color.white, new Color(1f, 0.8f, 0.25f, 1f), new Color(1f, 0.25f, 0.03f, 1f) },
                    new[] { 0f, 0.3f, 1f },
                    new[] { 1f, 0.8f, 0f },
                    new[] { 0f, 0.5f, 1f }),
                new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.2f)),
                0.035f);

            _impactDust = CreateParticles(
                "Impact Dust", smokeMaterial, 32,
                new ParticleSystem.MinMaxCurve(0.2f, 0.45f),
                new ParticleSystem.MinMaxCurve(0.8f, 2f),
                new ParticleSystem.MinMaxCurve(0.06f, 0.15f),
                0.35f, 42f, ParticleSystemRenderMode.Billboard,
                MakeGradient(
                    new[] { new Color(0.65f, 0.6f, 0.5f, 1f), new Color(0.45f, 0.4f, 0.32f, 1f) },
                    new[] { 0f, 1f },
                    new[] { 0.35f, 0.2f, 0f },
                    new[] { 0f, 0.4f, 1f }),
                new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, 1.5f)));

            _bloodSpray = CreateParticles(
                "Blood Spray", bloodParticleMaterial, 96,
                new ParticleSystem.MinMaxCurve(0.22f, 0.55f),
                new ParticleSystem.MinMaxCurve(3f, 7f),
                new ParticleSystem.MinMaxCurve(0.045f, 0.13f),
                1.5f, 24f, ParticleSystemRenderMode.Billboard,
                MakeGradient(
                    new[] { Color.white, Color.white },
                    new[] { 0f, 1f },
                    new[] { 1f, 0.9f, 0f },
                    new[] { 0f, 0.55f, 1f }),
                new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.55f)));

            _bloodMist = CreateParticles(
                "Blood Mist", bloodParticleMaterial, 56,
                new ParticleSystem.MinMaxCurve(0.35f, 0.75f),
                new ParticleSystem.MinMaxCurve(0.5f, 1.8f),
                new ParticleSystem.MinMaxCurve(0.16f, 0.38f),
                0.12f, 38f, ParticleSystemRenderMode.Billboard,
                MakeGradient(
                    new[] { Color.white, Color.white },
                    new[] { 0f, 1f },
                    new[] { 0.45f, 0.28f, 0f },
                    new[] { 0f, 0.35f, 1f }),
                new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(1f, 1.5f)));

            _bloodDrops = CreateParticles(
                "Blood Drops", bloodParticleMaterial, 72,
                new ParticleSystem.MinMaxCurve(0.35f, 0.7f),
                new ParticleSystem.MinMaxCurve(2.5f, 6f),
                new ParticleSystem.MinMaxCurve(0.03f, 0.09f),
                2.2f, 32f, ParticleSystemRenderMode.Stretch,
                MakeGradient(
                    new[] { Color.white, Color.white },
                    new[] { 0f, 1f },
                    new[] { 1f, 0.95f, 0f },
                    new[] { 0f, 0.6f, 1f }),
                new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.4f)),
                0.05f);

            _tracers = CreateTracers(tracerMaterial);
            _tracerTimers = new float[_tracers.Length];
            _muzzleLights = CreateLights(out _lightTimers, out _lightIntensities);
            _shells = CreateShells(shellMaterial);
            _quadMesh = CreateQuadMesh();
            _bursts = CreateBursts(comicMaterial, _quadMesh);
            _audioVoices = CreateAudioVoices();

            // РЁРёРЅР° СЃРёРЅС…СЂРѕРЅРЅР°СЏ: РїРѕСЃР»Рµ СЂРµРіРёСЃС‚СЂР°С†РёРё РѕР±СЂР°Р±РѕС‚С‡РёРєРё РјРѕРіСѓС‚ Р±С‹С‚СЊ РІС‹Р·РІР°РЅС‹ СЃСЂР°Р·Сѓ. Р’СЃРµ РїСѓР»С‹ Рє СЌС‚РѕРјСѓ
            // РјРѕРјРµРЅС‚Сѓ СѓР¶Рµ СЃРѕР·РґР°РЅС‹.
            _events.Subscribe<WeaponFiredEvent>(OnWeaponFired);
            _events.Subscribe<EntityHitEvent>(OnEntityHit);
        }

        /// <summary>РЎРЅРёРјР°РµС‚ РїРѕРґРїРёСЃРєРё Рё СѓРЅРёС‡С‚РѕР¶Р°РµС‚ СЃРѕР·РґР°РЅРЅС‹Рµ РІ СЂР°РЅС‚Р°Р№РјРµ РјР°С‚РµСЂРёР°Р»С‹, РјРµС€Рё Рё РІСЂРµРјРµРЅРЅС‹Рµ РѕР±СЉРµРєС‚С‹.</summary>
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            if (_events != null)
            {
                _events.Unsubscribe<WeaponFiredEvent>(OnWeaponFired);
                _events.Unsubscribe<EntityHitEvent>(OnEntityHit);
            }

            if (_root != null) Object.Destroy(_root.gameObject);

            for (int i = 0; i < _createdAssets.Count; i++)
            {
                if (_createdAssets[i] != null) Object.Destroy(_createdAssets[i]);
            }

            _createdAssets.Clear();
        }

        /// <summary>
        /// РћР±РЅРѕРІР»СЏРµС‚ РєРѕСЂРѕС‚РєРѕР¶РёРІСѓС‰РёРµ РѕР±СЉРµРєС‚С‹, РєРѕС‚РѕСЂС‹Рµ РЅРµ РёРјРµСЋС‚ СЃРѕР±СЃС‚РІРµРЅРЅРѕРіРѕ <c>MonoBehaviour</c>: С‚СЂР°СЃСЃРµСЂС‹,
        /// СЃРІРµС‚, РіРёР»СЊР·С‹ Рё РєРѕРјРёРєСЃ-Р±РµСЂСЃС‚С‹.
        /// </summary>
        /// <param name="deltaTime">РРіСЂРѕРІРѕР№ С€Р°Рі РєР°РґСЂР°.</param>
        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f) return;

            UpdateTracers(deltaTime);
            UpdateLights(deltaTime);
            UpdateShells(deltaTime);
            UpdateBursts(deltaTime);
        }

        /// <summary>
        /// Р—Р°РїСѓСЃРєР°РµС‚ РІСЃРїС‹С€РєСѓ, С‚СЂР°СЃСЃРµСЂ, СЃРІРµС‚, РґС‹Рј, РіРёР»СЊР·Сѓ Рё Р·РІСѓРє РІ С‚РѕС‡РєРµ СЃРѕР±С‹С‚РёСЏ. Р”Р°Р»СЊРЅРёРµ РІС‹СЃС‚СЂРµР»С‹ РѕС‚СЃРµРєР°СЋС‚СЃСЏ,
        /// С‡С‚РѕР±С‹ РѕС‚СЂСЏРґ РЅР° РґСЂСѓРіРѕРј РєРѕРЅС†Рµ Р°СЂРµРЅС‹ РЅРµ С‚СЂР°С‚РёР» РєР°РґСЂ.
        /// </summary>
        /// <param name="e">РџРѕР·РёС†РёСЏ РґСѓР»Р°, РЅР°РїСЂР°РІР»РµРЅРёРµ Рё РєРѕРЅРµС‡РЅР°СЏ С‚РѕС‡РєР° С‚СЂР°СЃСЃРµСЂР°.</param>
        private void OnWeaponFired(WeaponFiredEvent e)
        {
            if (!IsVisible(e.Point)) return;

            // РћСЃРЅРѕРІРЅР°СЏ РїР°СЂР° СЌС„С„РµРєС‚РѕРІ СЃРѕР·РґР°С‘С‚СЃСЏ РІСЃРµРіРґР°; РґРѕРїРѕР»РЅРёС‚РµР»СЊРЅС‹Рµ СЃР»РѕРё РѕРіСЂР°РЅРёС‡РµРЅС‹ Р±СЋРґР¶РµС‚РѕРј.
            if (!ConsumeBudget(2)) return;

            EmitAt(_muzzleFlash, e.Point + e.Direction * 0.04f, e.Direction, 10);
            SpawnTracer(e.Point, e.EndPoint, e.Direction);
            PlayAt(_shootSound, e.Point, _shootVolume, 0.92f, 1.08f);

            if (!ConsumeBudget(3)) return;

            EmitAt(_muzzleSmoke, e.Point + e.Direction * 0.05f, e.Direction, 3);
            SpawnLight(e.Point + e.Direction * 0.25f);
            SpawnShell(e.Point, e.Direction);
        }

        /// <summary>
        /// Р’С‹Р±РёСЂР°РµС‚ СЌС„С„РµРєС‚ РїРѕ РІРёРґСѓ РїРѕРїР°РґР°РЅРёСЏ. РџРѕ РІСЂР°РіСѓ РєСЂРѕРІСЊ Р»РµС‚РёС‚ РІРґРѕР»СЊ РІС‹СЃС‚СЂРµР»Р°, РїРѕ РїРѕРІРµСЂС…РЅРѕСЃС‚Рё вЂ” РёСЃРєСЂС‹ Рё
        /// РїС‹Р»СЊ РІРґРѕР»СЊ РЅРѕСЂРјР°Р»Рё. РљСЂРёС‚ РґРѕР±Р°РІР»СЏРµС‚ РєРѕРјРёРєСЃ-Р±РµСЂСЃС‚ Рё СѓСЃРёР»РёРІР°РµС‚ РїРѕС‚РѕРє.
        /// </summary>
        /// <param name="e">РўРѕС‡РєР°, РЅРѕСЂРјР°Р»СЊ, РЅР°РїСЂР°РІР»РµРЅРёРµ, СѓСЂРѕРЅ Рё РїСЂРёР·РЅР°Рє РєСЂРёС‚Р°.</param>
        private void OnEntityHit(EntityHitEvent e)
        {
            if (!IsVisible(e.Point)) return;

            Vector3 direction = e.Direction.sqrMagnitude > 0.0001f
                ? e.Direction.normalized
                : e.Normal.normalized;
            if (direction.sqrMagnitude < 0.0001f) direction = Vector3.up;

            if (e.IsEnemy)
            {
                float damageScale = Mathf.Clamp(e.Damage / 16f, 0.8f, 2.2f);
                int spray = Mathf.RoundToInt((e.IsCritical ? 46 : 28) * damageScale);
                int mist = Mathf.RoundToInt((e.IsCritical ? 20 : 12) * damageScale);
                int drops = Mathf.RoundToInt((e.IsCritical ? 28 : 16) * damageScale);

                Vector3 origin = e.Point + e.Normal * 0.04f;

                if (!ConsumeBudget(3))
                {
                    EmitAt(_bloodSpray, origin, direction, 8);
                    PlayAt(_hitSound, e.Point, _hitVolume, 0.88f, 1.12f);
                    return;
                }

                EmitAt(_bloodSpray, origin, direction, spray);
                EmitAt(_bloodMist, origin, direction, mist);
                EmitAt(_bloodDrops, origin, direction, drops);

                if (e.IsCritical)
                {
                    EmitAt(_impactSparks, origin, direction, 8);
                    SpawnComicBurst(e.Point);
                }

                PlayAt(_hitSound, e.Point, _hitVolume, 0.88f, 1.12f);
                return;
            }

            if (!ConsumeBudget(2)) return;

            EmitAt(_impactSparks, e.Point, e.Normal, 14);
            EmitAt(_impactDust, e.Point, e.Normal, 8);
            PlayAt(_hitSound, e.Point, _hitVolume * 0.7f, 0.9f, 1.1f);
        }

        /// <summary>РџСЂРѕРІРµСЂСЏРµС‚, РЅР°С…РѕРґРёС‚СЃСЏ Р»Рё С‚РѕС‡РєР° РІ РїСЂРµРґРµР»Р°С… РґРёСЃС‚Р°РЅС†РёРё СЌС„С„РµРєС‚РѕРІ РѕС‚ РєР°РјРµСЂС‹.</summary>
        /// <param name="point">РњРёСЂРѕРІР°СЏ С‚РѕС‡РєР° СЃРѕР±С‹С‚РёСЏ.</param>
        /// <returns><c>true</c>, РµСЃР»Рё СЌС„С„РµРєС‚ СЃС‚РѕРёС‚ СЃРѕР·РґР°РІР°С‚СЊ.</returns>
        private bool IsVisible(Vector3 point)
        {
            Camera camera = _cameras?.Camera;
            if (camera == null) return true;
            return (camera.transform.position - point).sqrMagnitude <= MaxEffectDistance * MaxEffectDistance;
        }

        /// <summary>РЎРїРёСЃС‹РІР°РµС‚ СЃС‚РѕРёРјРѕСЃС‚СЊ СЌС„С„РµРєС‚РѕРІ СЃ РїРѕРєР°РґСЂРѕРІРѕРіРѕ Р±СЋРґР¶РµС‚Р°.</summary>
        /// <param name="cost">РЎРєРѕР»СЊРєРѕ РµРґРёРЅРёС† РЅСѓР¶РЅРѕ.</param>
        /// <returns><c>false</c>, РµСЃР»Рё Р±СЋРґР¶РµС‚ РєР°РґСЂР° СѓР¶Рµ РёСЃС‡РµСЂРїР°РЅ.</returns>
        private bool ConsumeBudget(int cost)
        {
            if (_budgetFrame != Time.frameCount)
            {
                _budgetFrame = Time.frameCount;
                _budgetLeft = EffectsPerFrame;
            }

            if (_budgetLeft < cost) return false;
            _budgetLeft -= cost;
            return true;
        }

        /// <summary>
        /// РџРµСЂРµРЅРѕСЃРёС‚ СЌРјРёС‚С‚РµСЂ РІ С‚РѕС‡РєСѓ Рё РІС‹РїСѓСЃРєР°РµС‚ РїРѕСЂС†РёСЋ С‡Р°СЃС‚РёС† Р±РµР· РѕС‡РёСЃС‚РєРё РїСЂРµРґС‹РґСѓС‰РёС…. РњРёСЂРѕРІР°СЏ СЃРёРјСѓР»СЏС†РёСЏ
        /// СЃРѕС…СЂР°РЅСЏРµС‚ СѓР¶Рµ РІС‹РїСѓС‰РµРЅРЅС‹Рµ С‡Р°СЃС‚РёС†С‹ РЅР° РјРµСЃС‚Рµ.
        /// </summary>
        /// <param name="system">РЎРёСЃС‚РµРјР° РЅСѓР¶РЅРѕРіРѕ СЃР»РѕСЏ; РїСѓСЃС‚Р°СЏ СЃСЃС‹Р»РєР° РёРіРЅРѕСЂРёСЂСѓРµС‚СЃСЏ.</param>
        /// <param name="position">РўРѕС‡РєР° РїРѕСЏРІР»РµРЅРёСЏ РЅРѕРІС‹С… С‡Р°СЃС‚РёС†.</param>
        /// <param name="direction">РћСЃСЊ РєРѕРЅСѓСЃР°; РІС‹СЂРѕР¶РґРµРЅРЅС‹Р№ РІРµРєС‚РѕСЂ Р·Р°РјРµРЅСЏРµС‚СЃСЏ РІРµСЂС‚РёРєР°Р»СЊСЋ.</param>
        /// <param name="count">Р—Р°РїСЂРѕС€РµРЅРЅРѕРµ С‡РёСЃР»Рѕ С‡Р°СЃС‚РёС†.</param>
        private static void EmitAt(ParticleSystem system, Vector3 position, Vector3 direction, int count)
        {
            if (system == null || count <= 0) return;
            if (direction.sqrMagnitude < 0.0001f) direction = Vector3.up;

            system.transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction));
            if (!system.gameObject.activeSelf) system.gameObject.SetActive(true);
            if (!system.isPlaying) system.Play();
            system.Emit(count);
        }

        /// <summary>РЎРѕР·РґР°С‘С‚ СЃРёСЃС‚РµРјСѓ С‡Р°СЃС‚РёС† СЃ СЂСѓС‡РЅРѕР№ СЌРјРёСЃСЃРёРµР№ Рё Р±РµСЃРєРѕРЅРµС‡РЅС‹Рј С†РёРєР»РѕРј РѕР¶РёРґР°РЅРёСЏ.</summary>
        /// <param name="name">РРјСЏ РѕР±СЉРµРєС‚Р° РІ РёРµСЂР°СЂС…РёРё.</param>
        /// <param name="material">РњР°С‚РµСЂРёР°Р» СЂРµРЅРґРµСЂРµСЂР°.</param>
        /// <param name="maxParticles">РџСЂРµРґРµР» РѕРґРЅРѕРІСЂРµРјРµРЅРЅРѕ Р¶РёРІС‹С… С‡Р°СЃС‚РёС†.</param>
        /// <param name="lifetime">Р”РёР°РїР°Р·РѕРЅ РІСЂРµРјРµРЅРё Р¶РёР·РЅРё РѕРґРЅРѕР№ С‡Р°СЃС‚РёС†С‹.</param>
        /// <param name="speed">Р”РёР°РїР°Р·РѕРЅ РЅР°С‡Р°Р»СЊРЅРѕР№ СЃРєРѕСЂРѕСЃС‚Рё.</param>
        /// <param name="size">Р”РёР°РїР°Р·РѕРЅ РЅР°С‡Р°Р»СЊРЅРѕРіРѕ СЂР°Р·РјРµСЂР°.</param>
        /// <param name="gravity">РњРЅРѕР¶РёС‚РµР»СЊ РіСЂР°РІРёС‚Р°С†РёРё.</param>
        /// <param name="coneAngle">РЈРіРѕР» РєРѕРЅСѓСЃР° СЂР°Р·Р»С‘С‚Р°.</param>
        /// <param name="renderMode">Р РµР¶РёРј СЂРµРЅРґРµСЂР° С‡Р°СЃС‚РёС†.</param>
        /// <param name="color">Р“СЂР°РґРёРµРЅС‚ С†РІРµС‚Р° Рё РїСЂРѕР·СЂР°С‡РЅРѕСЃС‚Рё Р·Р° РІСЂРµРјСЏ Р¶РёР·РЅРё.</param>
        /// <param name="sizeOverLife">РљСЂРёРІР°СЏ СЂР°Р·РјРµСЂР° Р·Р° РІСЂРµРјСЏ Р¶РёР·РЅРё.</param>
        /// <param name="velocityScale">Р Р°СЃС‚СЏР¶РµРЅРёРµ РїРѕ СЃРєРѕСЂРѕСЃС‚Рё РґР»СЏ Stretched Billboard.</param>
        /// <returns>РћСЃС‚Р°РЅРѕРІР»РµРЅРЅР°СЏ РґРѕ РїРµСЂРІРѕРіРѕ Emit СЃРёСЃС‚РµРјР°, РєРѕС‚РѕСЂР°СЏ СѓР¶Рµ РїСЂРѕРёРіСЂС‹РІР°РµС‚ РїСѓСЃС‚РѕР№ С†РёРєР».</returns>
        private ParticleSystem CreateParticles(
            string name, Material material, int maxParticles,
            ParticleSystem.MinMaxCurve lifetime,
            ParticleSystem.MinMaxCurve speed,
            ParticleSystem.MinMaxCurve size,
            float gravity, float coneAngle,
            ParticleSystemRenderMode renderMode,
            Gradient color, AnimationCurve sizeOverLife,
            float velocityScale = 0f)
        {
            var effectObject = new GameObject(name);
            effectObject.transform.SetParent(_root, false);

            var particles = effectObject.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = particles.main;
            main.duration = 1f;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = lifetime;
            main.startSpeed = speed;
            main.startSize = size;
            main.startColor = Color.white;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;
            main.stopAction = ParticleSystemStopAction.None;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

            var emission = particles.emission;
            emission.enabled = false;

            var shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = coneAngle;
            shape.radius = 0.02f;
            shape.radiusThickness = 1f;

            var colorOverLifetime = particles.colorOverLifetime;
            colorOverLifetime.enabled = true;
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(color);

            var sizeOverLifetime = particles.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, sizeOverLife);

            var renderer = effectObject.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = renderMode;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            if (renderMode == ParticleSystemRenderMode.Stretch)
            {
                renderer.velocityScale = velocityScale > 0f ? velocityScale : 0.035f;
                renderer.lengthScale = 2f;
            }

            particles.Play();
            return particles;
        }

        /// <summary>РЎРѕР·РґР°С‘С‚ РїСѓР» Р»РёРЅРёР№ С‚СЂР°СЃСЃРµСЂР° СЃ РѕР±С‰РёРј РіСЂР°РґРёРµРЅС‚РѕРј Рё СЃСѓР¶Р°СЋС‰РёРјСЃСЏ С…РІРѕСЃС‚РѕРј.</summary>
        /// <param name="material">РђРґРґРёС‚РёРІРЅС‹Р№ РјР°С‚РµСЂРёР°Р» Р»РёРЅРёРё.</param>
        /// <returns>РњР°СЃСЃРёРІ РІС‹РєР»СЋС‡РµРЅРЅС‹С… Р»РёРЅРёР№.</returns>
        private LineRenderer[] CreateTracers(Material material)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(new Color(1f, 0.85f, 0.45f, 1f), 0.45f),
                    new GradientColorKey(new Color(3f, 0.7f, 0.1f, 1f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0.9f, 0.35f),
                    new GradientAlphaKey(0f, 1f)
                });

            var width = new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(0.7f, 0.65f),
                new Keyframe(1f, 0.15f));

            var tracers = new LineRenderer[TracerCount];
            for (int i = 0; i < tracers.Length; i++)
            {
                var tracerObject = new GameObject("Tracer");
                tracerObject.transform.SetParent(_root, false);

                var line = tracerObject.AddComponent<LineRenderer>();
                line.useWorldSpace = true;
                line.positionCount = 2;
                line.alignment = LineAlignment.View;
                line.textureMode = LineTextureMode.Stretch;
                line.numCapVertices = 2;
                line.numCornerVertices = 2;
                line.widthMultiplier = 0.03f;
                line.widthCurve = width;
                line.colorGradient = gradient;
                line.sharedMaterial = material;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.enabled = false;

                tracers[i] = line;
            }

            return tracers;
        }

        /// <summary>РЎРѕР·РґР°С‘С‚ РїСѓР» С‚РѕС‡РµС‡РЅС‹С… РёСЃС‚РѕС‡РЅРёРєРѕРІ СЃРІРµС‚Р° РґР»СЏ РІСЃРїС‹С€РєРё РІС‹СЃС‚СЂРµР»Р°.</summary>
        /// <param name="timers">РњР°СЃСЃРёРІ РѕСЃС‚Р°С‚РєРѕРІ РІСЂРµРјРµРЅРё, СЃРѕР·РґР°РЅРЅС‹Р№ РІРјРµСЃС‚Рµ СЃ РёСЃС‚РѕС‡РЅРёРєР°РјРё.</param>
        /// <param name="intensities">РњР°СЃСЃРёРІ РЅР°С‡Р°Р»СЊРЅС‹С… СЏСЂРєРѕСЃС‚РµР№.</param>
        /// <returns>Р’С‹РєР»СЋС‡РµРЅРЅС‹Рµ РёСЃС‚РѕС‡РЅРёРєРё.</returns>
        private Light[] CreateLights(out float[] timers, out float[] intensities)
        {
            var lights = new Light[LightCount];
            timers = new float[LightCount];
            intensities = new float[LightCount];

            for (int i = 0; i < lights.Length; i++)
            {
                var lightObject = new GameObject("Muzzle Light");
                lightObject.transform.SetParent(_root, false);

                var light = lightObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, 0.62f, 0.28f);
                light.range = 5.5f;
                light.intensity = 0f;
                light.shadows = LightShadows.None;
                light.renderMode = LightRenderMode.Auto;
                light.enabled = false;

                lights[i] = light;
            }

            return lights;
        }

        /// <summary>РЎРѕР·РґР°С‘С‚ РїСѓР» РЅРµР±РѕР»СЊС€РёС… РіРёР»СЊР· СЃ СѓРїСЂРѕС‰С‘РЅРЅРѕР№ Р±Р°Р»Р»РёСЃС‚РёРєРѕР№.</summary>
        /// <param name="material">РњР°С‚РµСЂРёР°Р» Р»Р°С‚СѓРЅРЅРѕРіРѕ С†РІРµС‚Р°.</param>
        /// <returns>Р’С‹РєР»СЋС‡РµРЅРЅС‹Рµ РіРёР»СЊР·С‹.</returns>
        private ShellCasing[] CreateShells(Material material)
        {
            var temporaryCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh cubeMesh = temporaryCube.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(temporaryCube);

            var shells = new ShellCasing[ShellCount];
            for (int i = 0; i < shells.Length; i++)
            {
                var shellObject = new GameObject("Shell");
                shellObject.transform.SetParent(_root, false);
                shellObject.transform.localScale = new Vector3(0.035f, 0.035f, 0.085f);

                var filter = shellObject.AddComponent<MeshFilter>();
                filter.sharedMesh = cubeMesh;

                var renderer = shellObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;

                shellObject.SetActive(false);
                shells[i] = new ShellCasing { Transform = shellObject.transform };
            }

            return shells;
        }

        /// <summary>РЎРѕР·РґР°С‘С‚ РїР»РѕСЃРєРёР№ РјРµС€ СЃ UV РґР»СЏ РєРѕРјРёРєСЃ-Р±РµСЂСЃС‚Р°.</summary>
        /// <returns>РљРІР°Рґ РІ Р»РѕРєР°Р»СЊРЅРѕР№ РїР»РѕСЃРєРѕСЃС‚Рё XY.</returns>
        private Mesh CreateQuadMesh()
        {
            var mesh = new Mesh { name = "VFX Quad", hideFlags = HideFlags.DontSave };
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3(0.5f, -0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f)
            };
            mesh.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f)
            };
            mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            mesh.RecalculateNormals();

            _createdAssets.Add(mesh);
            return mesh;
        }

        /// <summary>РЎРѕР·РґР°С‘С‚ РїСѓР» РєРІР°РґРѕРІ РґР»СЏ РєРѕРјРёРєСЃ-Р±РµСЂСЃС‚Р°.</summary>
        /// <param name="material">РњР°С‚РµСЂРёР°Р» РїСЂРѕС†РµРґСѓСЂРЅРѕР№ Р·РІРµР·РґС‹.</param>
        /// <param name="quadMesh">РћР±С‰РёР№ РјРµС€ РєРІР°РґР°.</param>
        /// <returns>Р’С‹РєР»СЋС‡РµРЅРЅС‹Рµ Р±РµСЂСЃС‚С‹.</returns>
        private ComicBurst[] CreateBursts(Material material, Mesh quadMesh)
        {
            var bursts = new ComicBurst[BurstCount];
            for (int i = 0; i < bursts.Length; i++)
            {
                var burstObject = new GameObject("Comic Burst");
                burstObject.transform.SetParent(_root, false);

                var filter = burstObject.AddComponent<MeshFilter>();
                filter.sharedMesh = quadMesh;

                var renderer = burstObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;

                var block = new MaterialPropertyBlock();
                renderer.SetPropertyBlock(block);

                burstObject.SetActive(false);
                bursts[i] = new ComicBurst
                {
                    Transform = burstObject.transform,
                    Renderer = renderer,
                    Block = block
                };
            }

            return bursts;
        }

        /// <summary>РЎРѕР·РґР°С‘С‚ РїСЂРѕСЃС‚СЂР°РЅСЃС‚РІРµРЅРЅС‹Рµ РёСЃС‚РѕС‡РЅРёРєРё Р·РІСѓРєР°, РёСЃРїРѕР»СЊР·СѓРµРјС‹Рµ РїРѕ РєСЂСѓРіСѓ.</summary>
        /// <returns>Р“РѕР»РѕСЃР° РґР»СЏ РІС‹СЃС‚СЂРµР»Р° Рё РїРѕРїР°РґР°РЅРёСЏ.</returns>
        private AudioSource[] CreateAudioVoices()
        {
            var voices = new AudioSource[AudioVoices];
            for (int i = 0; i < voices.Length; i++)
            {
                var audioObject = new GameObject("Weapon Audio");
                audioObject.transform.SetParent(_root, false);

                var source = audioObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 1f;
                source.rolloffMode = AudioRolloffMode.Logarithmic;
                source.minDistance = 3f;
                source.maxDistance = 45f;
                source.dopplerLevel = 0f;

                voices[i] = source;
            }

            return voices;
        }

        /// <summary>РЎРѕР·РґР°С‘С‚ РјР°С‚РµСЂРёР°Р» РёР· РёРјРµРЅРѕРІР°РЅРЅРѕРіРѕ С€РµР№РґРµСЂР°, РµСЃР»Рё РѕРЅ РµСЃС‚СЊ РІ РїСЂРѕРµРєС‚Рµ.</summary>
        /// <param name="shaderName">РџРѕР»РЅРѕРµ РёРјСЏ С€РµР№РґРµСЂР°, РЅР°РїСЂРёРјРµСЂ <c>Game/BloodParticle</c>.</param>
        /// <returns>РќРѕРІС‹Р№ РјР°С‚РµСЂРёР°Р» РёР»Рё <c>null</c>, РµСЃР»Рё С€РµР№РґРµСЂ РЅРµ РЅР°Р№РґРµРЅ.</returns>
        private Material CreateMaterial(string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null) return null;

            var material = new Material(shader)
            {
                name = "Runtime " + shaderName,
                hideFlags = HideFlags.DontSave
            };
            _createdAssets.Add(material);
            return material;
        }

        /// <summary>РЎРѕР·РґР°С‘С‚ Р·Р°РїР°СЃРЅРѕР№ РјР°С‚РµСЂРёР°Р» URP Unlit СЃРїР»РѕС€РЅРѕРіРѕ С†РІРµС‚Р°.</summary>
        /// <param name="color">Р¦РІРµС‚ РјР°С‚РµСЂРёР°Р»Р°.</param>
        /// <returns>РќРѕРІС‹Р№ РјР°С‚РµСЂРёР°Р» РёР»Рё <c>null</c> РїСЂРё РѕС‚СЃСѓС‚СЃС‚РІРёРё С€РµР№РґРµСЂРѕРІ.</returns>
        private Material CreateFallbackUnlitMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null) return null;

            var material = new Material(shader)
            {
                name = "Runtime Unlit",
                hideFlags = HideFlags.DontSave
            };
            material.SetColor("_BaseColor", color);
            material.SetColor("_Color", color);

            _createdAssets.Add(material);
            return material;
        }

        /// <summary>РЎРѕР·РґР°С‘С‚ Р·Р°РїР°СЃРЅРѕР№ РјР°С‚РµСЂРёР°Р» РґР»СЏ С‡Р°СЃС‚РёС†, РµСЃР»Рё РїРѕР»СЊР·РѕРІР°С‚РµР»СЊСЃРєРёР№ С€РµР№РґРµСЂ РЅРµ РЅР°Р№РґРµРЅ.</summary>
        /// <returns>РњР°С‚РµСЂРёР°Р» СЃС‚Р°РЅРґР°СЂС‚РЅС‹С… С‡Р°СЃС‚РёС† URP РёР»Рё <c>null</c>.</returns>
        private Material CreateFallbackParticleMaterial()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) return null;

            var material = new Material(shader)
            {
                name = "Runtime Particle Fallback",
                hideFlags = HideFlags.DontSave
            };
            _createdAssets.Add(material);
            return material;
        }

        /// <summary>РЎРѕР±РёСЂР°РµС‚ РіСЂР°РґРёРµРЅС‚ РёР· РѕС‚РґРµР»СЊРЅС‹С… РєР»СЋС‡РµР№ С†РІРµС‚Р° Рё РїСЂРѕР·СЂР°С‡РЅРѕСЃС‚Рё.</summary>
        /// <param name="colors">Р¦РІРµС‚Р° РєР»СЋС‡РµР№.</param>
        /// <param name="colorTimes">Р’СЂРµРјРµРЅР° С†РІРµС‚РѕРІС‹С… РєР»СЋС‡РµР№.</param>
        /// <param name="alphas">Р—РЅР°С‡РµРЅРёСЏ РїСЂРѕР·СЂР°С‡РЅРѕСЃС‚Рё.</param>
        /// <param name="alphaTimes">Р’СЂРµРјРµРЅР° РєР»СЋС‡РµР№ РїСЂРѕР·СЂР°С‡РЅРѕСЃС‚Рё.</param>
        /// <returns>Р“СЂР°РґРёРµРЅС‚ РґР»СЏ РјРѕРґСѓР»СЏ <c>colorOverLifetime</c>.</returns>
        private static Gradient MakeGradient(Color[] colors, float[] colorTimes, float[] alphas, float[] alphaTimes)
        {
            var gradient = new Gradient();

            var colorKeys = new GradientColorKey[colors.Length];
            for (int i = 0; i < colors.Length; i++)
                colorKeys[i] = new GradientColorKey(colors[i], colorTimes[i]);

            var alphaKeys = new GradientAlphaKey[alphas.Length];
            for (int i = 0; i < alphas.Length; i++)
                alphaKeys[i] = new GradientAlphaKey(alphas[i], alphaTimes[i]);

            gradient.SetKeys(colorKeys, alphaKeys);
            return gradient;
        }

        /// <summary>РџРѕРєР°Р·С‹РІР°РµС‚ С‚СЂР°СЃСЃРµСЂ РјРµР¶РґСѓ РґСѓР»РѕРј Рё РєРѕРЅРµС‡РЅРѕР№ С‚РѕС‡РєРѕР№.</summary>
        /// <param name="start">РќР°С‡Р°Р»Рѕ Р»СѓС‡Р°.</param>
        /// <param name="end">РџСЂРёРЅСЏС‚РѕРµ РїРµСЂРµСЃРµС‡РµРЅРёРµ РёР»Рё РєРѕРЅРµС† РґРёСЃС‚Р°РЅС†РёРё.</param>
        /// <param name="direction">РќР°РїСЂР°РІР»РµРЅРёРµ РІС‹СЃС‚СЂРµР»Р° РґР»СЏ РЅРµР±РѕР»СЊС€РѕРіРѕ РІС‹РЅРѕСЃР° РёР· РґСѓР»Р°.</param>
        private void SpawnTracer(Vector3 start, Vector3 end, Vector3 direction)
        {
            if (_tracers == null || _tracers.Length == 0) return;
            if ((end - start).sqrMagnitude < 0.0001f) return;

            int index = _tracerCursor;
            _tracerCursor = (_tracerCursor + 1) % _tracers.Length;

            LineRenderer tracer = _tracers[index];
            if (tracer == null) return;

            tracer.SetPosition(0, start + direction * 0.06f);
            tracer.SetPosition(1, end);
            tracer.widthMultiplier = Random.Range(0.025f, 0.04f);
            tracer.enabled = true;
            _tracerTimers[index] = TracerLife;
        }

        /// <summary>Р’РєР»СЋС‡Р°РµС‚ РєРѕСЂРѕС‚РєСѓСЋ С‚РѕС‡РµС‡РЅСѓСЋ РІСЃРїС‹С€РєСѓ РІ С‚РѕС‡РєРµ РІС‹СЃС‚СЂРµР»Р°.</summary>
        /// <param name="position">РџРѕР·РёС†РёСЏ РїРµСЂРµРґ РґСѓР»РѕРј.</param>
        private void SpawnLight(Vector3 position)
        {
            if (_muzzleLights == null || _muzzleLights.Length == 0) return;

            int index = _lightCursor;
            _lightCursor = (_lightCursor + 1) % _muzzleLights.Length;

            Light light = _muzzleLights[index];
            if (light == null) return;

            light.transform.position = position;
            light.enabled = true;
            _lightTimers[index] = LightLife;
            _lightIntensities[index] = Random.Range(5f, 8f);
            light.intensity = _lightIntensities[index];
        }

        /// <summary>Р’С‹РґР°С‘С‚ РіРёР»СЊР·Сѓ РёР· РїСѓР»Р° Рё Р·Р°РґР°С‘С‚ РµР№ РЅР°С‡Р°Р»СЊРЅСѓСЋ СЃРєРѕСЂРѕСЃС‚СЊ РІСЂР°С‰РµРЅРёСЏ.</summary>
        /// <param name="muzzle">РўРѕС‡РєР° РґСѓР»Р°.</param>
        /// <param name="direction">РќР°РїСЂР°РІР»РµРЅРёРµ РІС‹СЃС‚СЂРµР»Р°.</param>
        private void SpawnShell(Vector3 muzzle, Vector3 direction)
        {
            if (_shells == null || _shells.Length == 0) return;

            int index = _shellCursor;
            _shellCursor = (_shellCursor + 1) % _shells.Length;

            ShellCasing shell = _shells[index];
            if (shell.Transform == null) return;

            Vector3 right = Vector3.Cross(Vector3.up, direction);
            if (right.sqrMagnitude < 0.001f) right = Vector3.right;
            right.Normalize();

            Vector3 up = Vector3.Cross(direction, right).normalized;
            Vector3 position = muzzle + direction * 0.12f + right * 0.08f + up * 0.02f;

            shell.Transform.position = position;
            shell.Transform.rotation = Random.rotation;
            shell.Velocity = right * Random.Range(1.4f, 2.4f) +
                             up * Random.Range(1.6f, 3f) +
                             direction * Random.Range(0.1f, 0.5f);
            shell.Spin = new Vector3(
                Random.Range(-720f, 720f),
                Random.Range(-720f, 720f),
                Random.Range(-720f, 720f));
            shell.Life = ShellLife;
            shell.Transform.gameObject.SetActive(true);
        }

        /// <summary>РџРѕРєР°Р·С‹РІР°РµС‚ РєРѕРјРёРєСЃ-Р±РµСЂСЃС‚ РІ С‚РѕС‡РєРµ РєСЂРёС‚Р°, СЂР°Р·РІС‘СЂРЅСѓС‚С‹Р№ Рє РєР°РјРµСЂРµ.</summary>
        /// <param name="position">РўРѕС‡РєР° РїРѕРїР°РґР°РЅРёСЏ.</param>
        private void SpawnComicBurst(Vector3 position)
        {
            if (_bursts == null || _bursts.Length == 0) return;

            Camera camera = _cameras?.Camera;
            if (camera == null) return;

            Vector3 toCamera = camera.transform.position - position;
            if (toCamera.sqrMagnitude < 0.001f) return;
            toCamera.Normalize();

            int index = _burstCursor;
            _burstCursor = (_burstCursor + 1) % _bursts.Length;

            ComicBurst burst = _bursts[index];
            if (burst.Transform == null || burst.Renderer == null) return;

            burst.Transform.position = position + toCamera * 0.06f;
            burst.Transform.rotation = Quaternion.LookRotation(toCamera, camera.transform.up);
            burst.Transform.localScale = Vector3.one * Random.Range(0.55f, 0.85f);
            burst.Transform.gameObject.SetActive(true);

            burst.Block.SetFloat("_Progress", 1f);
            burst.Block.SetFloat("_Seed", Random.Range(0f, 10f));
            burst.Block.SetColor("_Color", new Color(3.5f, 2.8f, 1.1f, 1f));
            burst.Renderer.SetPropertyBlock(burst.Block);

            burst.Life = BurstLife;
        }

        /// <summary>Р’РѕСЃРїСЂРѕРёР·РІРѕРґРёС‚ РєР»РёРї РёР· Р±Р»РёР¶Р°Р№С€РµРіРѕ СЃРІРѕР±РѕРґРЅРѕРіРѕ РїСЂРѕСЃС‚СЂР°РЅСЃС‚РІРµРЅРЅРѕРіРѕ РёСЃС‚РѕС‡РЅРёРєР°.</summary>
        /// <param name="clip">РљР»РёРї РёР»Рё <c>null</c>.</param>
        /// <param name="position">РњРёСЂРѕРІР°СЏ С‚РѕС‡РєР° Р·РІСѓРєР°.</param>
        /// <param name="volume">Р“СЂРѕРјРєРѕСЃС‚СЊ РѕС‚ 0 РґРѕ 1.</param>
        /// <param name="pitchMin">РќРёР¶РЅСЏСЏ РіСЂР°РЅРёС†Р° СЃР»СѓС‡Р°Р№РЅРѕР№ РІС‹СЃРѕС‚С‹.</param>
        /// <param name="pitchMax">Р’РµСЂС…РЅСЏСЏ РіСЂР°РЅРёС†Р° СЃР»СѓС‡Р°Р№РЅРѕР№ РІС‹СЃРѕС‚С‹.</param>
        private void PlayAt(AudioClip clip, Vector3 position, float volume, float pitchMin, float pitchMax)
        {
            if (clip == null || _audioVoices == null || _audioVoices.Length == 0) return;

            int index = _audioCursor;
            _audioCursor = (_audioCursor + 1) % _audioVoices.Length;

            AudioSource source = _audioVoices[index];
            if (source == null) return;

            source.transform.position = position;
            source.pitch = Random.Range(pitchMin, pitchMax);
            source.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        /// <summary>РћР±РЅРѕРІР»СЏРµС‚ РІСЂРµРјСЏ Р¶РёР·РЅРё Рё РІРёРґРёРјРѕСЃС‚СЊ Р»РёРЅРёР№ С‚СЂР°СЃСЃРµСЂР°.</summary>
        /// <param name="deltaTime">РРіСЂРѕРІРѕР№ С€Р°Рі РєР°РґСЂР°.</param>
        private void UpdateTracers(float deltaTime)
        {
            if (_tracers == null || _tracerTimers == null) return;

            for (int i = 0; i < _tracers.Length; i++)
            {
                if (_tracerTimers[i] <= 0f) continue;

                _tracerTimers[i] -= deltaTime;
                if (_tracerTimers[i] > 0f) continue;

                if (_tracers[i] != null) _tracers[i].enabled = false;
            }
        }

        /// <summary>Р—Р°С‚СѓС…Р°РµС‚ Рё РІС‹РєР»СЋС‡Р°РµС‚ РІСЃРїС‹С€РєРё СЃРІРµС‚Р°.</summary>
        /// <param name="deltaTime">РРіСЂРѕРІРѕР№ С€Р°Рі РєР°РґСЂР°.</param>
        private void UpdateLights(float deltaTime)
        {
            if (_muzzleLights == null || _lightTimers == null) return;

            for (int i = 0; i < _muzzleLights.Length; i++)
            {
                if (_lightTimers[i] <= 0f) continue;

                _lightTimers[i] -= deltaTime;
                Light light = _muzzleLights[i];
                if (light == null) continue;

                if (_lightTimers[i] <= 0f)
                {
                    light.intensity = 0f;
                    light.enabled = false;
                    continue;
                }

                light.intensity = _lightIntensities[i] * (_lightTimers[i] / LightLife);
            }
        }

        /// <summary>Р”РІРёРіР°РµС‚ РіРёР»СЊР·С‹ РїРѕ СѓРїСЂРѕС‰С‘РЅРЅРѕР№ Р±Р°Р»Р»РёСЃС‚РёРєРµ Рё РІРѕР·РІСЂР°С‰Р°РµС‚ РёС… РІ РїСѓР» РїРѕ С‚Р°Р№РјРµСЂСѓ.</summary>
        /// <param name="deltaTime">РРіСЂРѕРІРѕР№ С€Р°Рі РєР°РґСЂР°.</param>
        private void UpdateShells(float deltaTime)
        {
            if (_shells == null) return;

            for (int i = 0; i < _shells.Length; i++)
            {
                ShellCasing shell = _shells[i];
                if (shell?.Transform == null || shell.Life <= 0f) continue;

                shell.Life -= deltaTime;
                if (shell.Life <= 0f)
                {
                    shell.Transform.gameObject.SetActive(false);
                    continue;
                }

                shell.Velocity += Vector3.down * 9.81f * deltaTime;
                shell.Transform.position += shell.Velocity * deltaTime;
                shell.Transform.Rotate(shell.Spin * deltaTime, Space.Self);
            }
        }

        /// <summary>Р Р°СЃС‚РёС‚ Рё СЂР°СЃС‚РІРѕСЂСЏРµС‚ РєРѕРјРёРєСЃ-Р±РµСЂСЃС‚С‹.</summary>
        /// <param name="deltaTime">РРіСЂРѕРІРѕР№ С€Р°Рі РєР°РґСЂР°.</param>
        private void UpdateBursts(float deltaTime)
        {
            if (_bursts == null) return;

            for (int i = 0; i < _bursts.Length; i++)
            {
                ComicBurst burst = _bursts[i];
                if (burst?.Transform == null || burst.Life <= 0f) continue;

                burst.Life -= deltaTime;
                float progress = 1f - Mathf.Clamp01(burst.Life / BurstLife);
                float scale = Mathf.Lerp(0.55f, 1.15f, Mathf.SmoothStep(0f, 1f, progress));
                burst.Transform.localScale = Vector3.one * scale;

                burst.Block.SetFloat("_Progress", 1f - Mathf.SmoothStep(0.55f, 1f, progress));
                if (burst.Renderer != null) burst.Renderer.SetPropertyBlock(burst.Block);

                if (burst.Life <= 0f) burst.Transform.gameObject.SetActive(false);
            }
        }

        /// <summary>Р“РёР»СЊР·Р° СЃ РїРѕР»РѕР¶РµРЅРёРµРј, СЃРєРѕСЂРѕСЃС‚СЊСЋ Рё РЅР°РїСЂР°РІР»РµРЅРёРµРј РІСЂР°С‰РµРЅРёСЏ.</summary>
        private sealed class ShellCasing
        {
            /// <summary>РўСЂР°РЅСЃС„РѕСЂРј РІС‹РґР°РЅРЅРѕРіРѕ РѕР±СЉРµРєС‚Р°.</summary>
            public Transform Transform;
            /// <summary>РўРµРєСѓС‰Р°СЏ СЃРєРѕСЂРѕСЃС‚СЊ РІ РјРёСЂРѕРІС‹С… РµРґРёРЅРёС†Р°С… РІ СЃРµРєСѓРЅРґСѓ.</summary>
            public Vector3 Velocity;
            /// <summary>РЈРіР»РѕРІР°СЏ СЃРєРѕСЂРѕСЃС‚СЊ РІ РіСЂР°РґСѓСЃР°С… РІ СЃРµРєСѓРЅРґСѓ.</summary>
            public Vector3 Spin;
            /// <summary>РћСЃС‚Р°С‚РѕРє РІСЂРµРјРµРЅРё РґРѕ РІРѕР·РІСЂР°С‚Р° РІ РїСѓР».</summary>
            public float Life;
        }

        /// <summary>РљРѕРјРёРєСЃ-Р±РµСЂСЃС‚ СЃ РёРЅРґРёРІРёРґСѓР°Р»СЊРЅС‹Рј Р±Р»РѕРєРѕРј СЃРІРѕР№СЃС‚РІ.</summary>
        private sealed class ComicBurst
        {
            /// <summary>РўСЂР°РЅСЃС„РѕСЂРј РєРІР°РґР°.</summary>
            public Transform Transform;
            /// <summary>Р РµРЅРґРµСЂРµСЂ СЃ РїСЂРѕС†РµРґСѓСЂРЅС‹Рј РјР°С‚РµСЂРёР°Р»РѕРј.</summary>
            public MeshRenderer Renderer;
            /// <summary>Р‘Р»РѕРє СЃРІРѕР№СЃС‚РІ РґР»СЏ РїСЂРѕРіСЂРµСЃСЃР° Рё СЃРёРґР°.</summary>
            public MaterialPropertyBlock Block;
            /// <summary>РћСЃС‚Р°С‚РѕРє РІСЂРµРјРµРЅРё Р¶РёР·РЅРё.</summary>
            public float Life;
        }
    }
}

