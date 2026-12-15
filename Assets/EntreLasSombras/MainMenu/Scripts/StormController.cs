using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace EntreLasSombras.MainMenu
{
    /// <summary>
    /// Layered storm for the main menu: scrolling rain inside the glass mask and spaced,
    /// irregular lightning that lights each masked zone with its own delay and intensity.
    /// </summary>
    public class StormController : MonoBehaviour
    {
        [Serializable]
        public class LightZone
        {
            public string name;
            [Tooltip("Additive layer (EntreLasSombras/UI Additive). Its colour alpha is driven 0..peak.")]
            public Graphic graphic;
            [Range(0, 1)] public float peak = 1f;
            [Tooltip("Seconds after the strike starts. The window goes first, the room follows.")]
            public float delay;
            public float attack = 0.07f;
            public float hold = 0.05f;
            public float decay = 0.9f;
        }

        [Serializable]
        public class RainLayer
        {
            public RawImage image;
            [Tooltip("Texture repeats per 256 background pixels.")] public float tiling = 1f;
            [Tooltip("UV units per second; larger = faster, closer rain.")] public float speed = 1f;
            public float drift = 0.02f;
        }

        [Header("Lluvia (dentro de la máscara del vidrio)")]
        public RainLayer[] rainLayers;

        [Header("Relámpagos")]
        public LightZone[] zones;
        [Tooltip("Random wait between strikes, seconds.")]
        public Vector2 interval = new Vector2(9f, 24f);
        public float firstStrikeDelay = 4f;
        [Tooltip("Chance of one softer after-pulse (never with reduced flashes).")]
        [Range(0, 1)] public float afterPulseChance = 0.3f;
        [Header("Reducir destellos")]
        [Range(0, 1)] public float reducedIntensity = 0.35f;
        [Tooltip("Attack and decay are stretched by this factor when reduced.")]
        public float reducedSlowdown = 3f;

        [Header("Audio (asigna los clips)")]
        public AudioSource rainSource;
        public AudioSource thunderSource;
        public AudioClip[] thunderClips;
        public Vector2 thunderDelay = new Vector2(0.6f, 2.0f);
        [Range(0, 1)] public float rainVolume = 0.6f;
        [Range(0, 1)] public float thunderVolume = 0.5f;

        [Header("Prueba")]
        [Tooltip("Editor / development builds: press to force a strike.")]
        public Key debugKey = Key.L;

        public event Action StrikeStarted;
        public bool IsStriking => _strike != null;
        public int StrikeCount { get; private set; }
        /// <summary>Highest zone alpha reached during the last strike (for checks).</summary>
        public float LastStrikeMaxAlpha { get; private set; }

        float _next;
        Coroutine _strike;

        void OnEnable()
        {
            MenuSettings.Changed += ApplyAudio;
            ApplyAudio();
            SetAllZones(0f);
            _next = Time.unscaledTime + firstStrikeDelay;
            if (rainSource != null && rainSource.clip != null && !rainSource.isPlaying) rainSource.Play();
        }

        void OnDisable()
        {
            MenuSettings.Changed -= ApplyAudio;
            _strike = null;
            SetAllZones(0f);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            ScrollRain(dt);

            if (_strike == null && Time.unscaledTime >= _next) TriggerLightning();

            if (Debug.isDebugBuild)
            {
                var kb = Keyboard.current;
                if (kb != null && debugKey != Key.None && kb[debugKey].wasPressedThisFrame) TriggerLightning();
            }
        }

        void ScrollRain(float dt)
        {
            if (rainLayers == null) return;
            foreach (var layer in rainLayers)
            {
                if (layer?.image == null || layer.image.texture == null) continue;
                var size = layer.image.rectTransform.rect.size;
                var tex = layer.image.texture;
                var uv = layer.image.uvRect;
                uv.width = size.x / (tex.width / Mathf.Max(0.01f, layer.tiling));
                uv.height = size.y / (tex.height / Mathf.Max(0.01f, layer.tiling));
                uv.y = Mathf.Repeat(uv.y + layer.speed * dt, 1f);
                uv.x = Mathf.Repeat(uv.x + layer.drift * dt, 1f);
                layer.image.uvRect = uv;
            }
        }

        /// <summary>Forces a lightning strike now (also from the component's context menu).</summary>
        [ContextMenu("Disparar relámpago")]
        public void TriggerLightning()
        {
            if (!isActiveAndEnabled) return;
            if (_strike != null) StopCoroutine(_strike);
            _strike = StartCoroutine(Strike());
            _next = Time.unscaledTime + Random.Range(interval.x, interval.y);
        }

        IEnumerator Strike()
        {
            StrikeCount++;
            StrikeStarted?.Invoke();
            bool reduced = MenuSettings.ReduceFlashes;
            float strength = Random.Range(0.8f, 1f) * (reduced ? reducedIntensity : 1f);
            float slow = reduced ? reducedSlowdown : 1f;
            bool afterPulse = !reduced && Random.value < afterPulseChance;
            float afterAt = Random.Range(0.18f, 0.26f);
            LastStrikeMaxAlpha = 0f;

            float end = 0f;
            foreach (var z in zones)
                end = Mathf.Max(end, z.delay * slow + (z.attack + z.hold + z.decay) * slow + (afterPulse ? afterAt : 0f));

            StartCoroutine(Thunder());

            float t = 0f;
            while (t < end)
            {
                foreach (var z in zones)
                {
                    if (z.graphic == null) continue;
                    float local = t - z.delay * slow;
                    float v = Envelope(local, z.attack * slow, z.hold * slow, z.decay * slow);
                    if (afterPulse) v = Mathf.Max(v, 0.5f * Envelope(local - afterAt, z.attack, z.hold, z.decay * 0.8f));
                    float a = Mathf.Clamp01(v * z.peak * strength);
                    SetAlpha(z.graphic, a);
                    LastStrikeMaxAlpha = Mathf.Max(LastStrikeMaxAlpha, a);
                }
                yield return null;
                // clamp so a frame hitch never skips the window-first, room-after order
                t += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            }

            SetAllZones(0f);
            _strike = null;
        }

        IEnumerator Thunder()
        {
            if (thunderSource == null || thunderClips == null || thunderClips.Length == 0) yield break;
            yield return new WaitForSecondsRealtime(Random.Range(thunderDelay.x, thunderDelay.y));
            var clip = thunderClips[Random.Range(0, thunderClips.Length)];
            if (clip == null) yield break;
            thunderSource.pitch = Random.Range(0.9f, 1.05f);
            thunderSource.PlayOneShot(clip, thunderVolume * MenuSettings.AmbientVolume);
        }

        static float Envelope(float t, float attack, float hold, float decay)
        {
            if (t <= 0f) return 0f;
            if (t < attack) return Mathf.SmoothStep(0f, 1f, t / attack);
            t -= attack;
            if (t < hold) return 1f;
            t -= hold;
            if (t < decay)
            {
                float k = 1f - t / decay;
                return k * k;
            }
            return 0f;
        }

        void ApplyAudio()
        {
            float amb = MenuSettings.AmbientVolume;
            if (rainSource != null) rainSource.volume = rainVolume * amb;
        }

        void SetAllZones(float a)
        {
            if (zones == null) return;
            foreach (var z in zones) if (z?.graphic != null) SetAlpha(z.graphic, a);
        }

        static void SetAlpha(Graphic g, float a)
        {
            var c = g.color;
            if (Mathf.Approximately(c.a, a)) return;
            c.a = a;
            g.color = c;
        }
    }
}
