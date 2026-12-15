using UnityEngine;

namespace EntreLasSombras.MainMenu
{
    /// <summary>
    /// Main menu music and UI sounds.
    /// Music: gentle fade-in, then a gapless loop on two DSP-scheduled sources. The track ends
    /// mid-note and the MP3 starts with encoder silence, so each repeat starts after that silence
    /// and overlaps the end with a short equal-power crossfade instead of a hard cut.
    /// </summary>
    public class MenuAudio : MonoBehaviour
    {
        [Header("Continuidad")]
        [Tooltip("Keeps the piano playing across the menu flow (MainMenu <-> CharacterCreation). " +
                 "Only one instance survives; copies in later scenes remove themselves.")]
        public bool persistAcrossScenes = true;

        /// <summary>The menu audio currently playing (the one that survived scene loads), or null.</summary>
        public static MenuAudio Active { get; private set; }

        [Header("Música")]
        public AudioSource musicA;
        public AudioSource musicB;
        public AudioClip music;
        [Tooltip("Level at 100% music volume. Kept low under the menu.")]
        [Range(0, 1)] public float musicLevel = 0.45f;
        public float fadeInSeconds = 4f;
        [Tooltip("Repeats start here, skipping the MP3 encoder silence.")]
        public float loopStartSeconds = 0.045f;
        public float loopCrossfadeSeconds = 0.25f;

        [Header("Interfaz")]
        public AudioSource uiSource;
        [Tooltip("Separate source: its pitch changes with the slider direction.")]
        public AudioSource sliderSource;
        public AudioClip navigateClip;
        public AudioClip confirmClip;
        public AudioClip sliderClip;
        [Range(0, 1)] public float navigateVolume = 0.22f;
        [Range(0, 1)] public float confirmVolume = 0.3f;
        [Range(0, 1)] public float sliderVolume = 0.2f;
        [Tooltip("Pitch when the value goes down / up.")]
        public Vector2 sliderPitch = new Vector2(0.93f, 1.07f);
        [Tooltip("Minimum seconds between slider ticks while dragging.")]
        public float sliderRepeatInterval = 0.08f;

        AudioSource _cur, _next;
        bool _nextScheduled;
        double _nextStartDsp;
        float _fadeIn, _fadeOut = 1f, _fadeOutSpeed;
        float _lastSlider = -10f, _lastConfirm = -10f;
        bool _duplicate, _releasing;

        /// <summary>Times the music wrapped back to the start (for checks).</summary>
        public int LoopCount { get; private set; }
        public int NavigateCount { get; private set; }
        public int ConfirmCount { get; private set; }
        public int SliderCount { get; private set; }
        public AudioSource CurrentMusicSource => _cur;
        public float MusicTime => _cur != null && _cur.clip != null ? _cur.time : 0f;

        void Awake()
        {
            if (Active != null && Active != this)
            {
                // The piano from the previous scene is still playing: this copy steps aside.
                _duplicate = true;
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }
            Active = this;
            if (persistAcrossScenes)
            {
                if (transform.parent != null) transform.SetParent(null, true);
                DontDestroyOnLoad(gameObject);
            }
        }

        void OnDestroy()
        {
            if (Active == this) Active = null;
        }

        // Without domain reload the static would outlive Play Mode.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Active = null;

        /// <summary>
        /// Fades the music out and removes this audio once silent. Use when leaving the menu flow
        /// (Continuar, entering gameplay), so the next visit to the menu starts its own piano.
        /// </summary>
        public void Release(float seconds)
        {
            FadeOutMusic(seconds);
            _releasing = true;
        }

        /// <summary>Releases the surviving menu audio, if any.</summary>
        public static void ReleaseActive(float seconds)
        {
            if (Active != null) Active.Release(seconds);
        }

        void Start()
        {
            if (_duplicate) return;
            if (music == null || musicA == null || musicB == null) return;
            foreach (var s in new[] { musicA, musicB })
            {
                s.clip = music;
                s.loop = false;
                s.playOnAwake = false;
                s.volume = 0f;
            }
            _cur = musicA;
            _next = musicB;
            _cur.timeSamples = 0;
            _cur.PlayScheduled(AudioSettings.dspTime + 0.1);
        }

        void Update()
        {
            if (_cur == null) return;
            // clamped so a loading hitch can't skip the fade
            float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            _fadeIn = fadeInSeconds > 0f ? Mathf.MoveTowards(_fadeIn, 1f, dt / fadeInSeconds) : 1f;
            if (_fadeOutSpeed > 0f) _fadeOut = Mathf.MoveTowards(_fadeOut, 0f, dt * _fadeOutSpeed);
            float level = musicLevel * MenuSettings.MusicVolume * Mathf.SmoothStep(0f, 1f, _fadeIn) * _fadeOut;

            int freq = music.frequency;
            double now = AudioSettings.dspTime;

            if (!_nextScheduled && _cur.isPlaying)
            {
                double remaining = (music.samples - _cur.timeSamples) / (double)freq;
                if (remaining < 1.0)
                {
                    _next.Stop();
                    _next.timeSamples = Mathf.RoundToInt(loopStartSeconds * freq);
                    _next.volume = 0f;
                    _nextStartDsp = now + remaining - loopCrossfadeSeconds;
                    _next.PlayScheduled(_nextStartDsp);
                    _nextScheduled = true;
                }
            }

            float curGain = 1f, nextGain = 0f;
            if (_nextScheduled && now >= _nextStartDsp)
            {
                float k = Mathf.Clamp01((float)((now - _nextStartDsp) / loopCrossfadeSeconds));
                curGain = Mathf.Cos(k * Mathf.PI * 0.5f);
                nextGain = Mathf.Sin(k * Mathf.PI * 0.5f);
                if (!_cur.isPlaying || k >= 1f)
                {
                    _cur.Stop();
                    (_cur, _next) = (_next, _cur);
                    _nextScheduled = false;
                    LoopCount++;
                    curGain = 1f;
                    nextGain = 0f;
                }
            }
            else if (!_cur.isPlaying && !_nextScheduled && _cur.timeSamples == 0 && Time.unscaledTime > 1f && !AudioListener.pause)
            {
                // Recover if playback was interrupted (device change, etc.).
                _cur.PlayScheduled(now + 0.05);
            }

            _cur.volume = level * curGain;
            _next.volume = level * nextGain;

            // Released: wait for silence and for any UI sound to finish, then go away.
            if (_releasing && _fadeOut <= 0f && (uiSource == null || !uiSource.isPlaying))
                Destroy(gameObject);
        }

        /// <summary>Fades the music out (used before leaving the menu).</summary>
        public void FadeOutMusic(float seconds)
        {
            _fadeOutSpeed = seconds > 0f ? 1f / seconds : 1000f;
        }

        public void PlayNavigate()
        {
            if (uiSource != null && navigateClip != null) { uiSource.PlayOneShot(navigateClip, navigateVolume); NavigateCount++; }
        }

        /// <summary>Plays the confirm sound once (repeat calls within 0.1 s are ignored). Returns its length.</summary>
        public float PlayConfirm()
        {
            if (uiSource == null || confirmClip == null) return 0f;
            if (Time.unscaledTime - _lastConfirm < 0.1f) return confirmClip.length;
            _lastConfirm = Time.unscaledTime;
            uiSource.PlayOneShot(confirmClip, confirmVolume);
            ConfirmCount++;
            return confirmClip.length;
        }

        /// <summary>Slider tick: higher pitch going up, lower going down, rate-limited, silent at zero.</summary>
        public void PlaySlider(float newValue, float oldValue)
        {
            if (sliderSource == null || sliderClip == null) return;
            if (newValue <= 0.0001f) return;
            if (Mathf.Approximately(newValue, oldValue)) return;
            if (Time.unscaledTime - _lastSlider < sliderRepeatInterval) return;
            _lastSlider = Time.unscaledTime;
            sliderSource.pitch = newValue > oldValue ? sliderPitch.y : sliderPitch.x;
            sliderSource.PlayOneShot(sliderClip, sliderVolume);
            SliderCount++;
        }
    }
}
