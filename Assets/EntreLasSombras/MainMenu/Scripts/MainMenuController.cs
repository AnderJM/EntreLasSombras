using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EntreLasSombras.MainMenu
{
    /// <summary>
    /// Main menu: Nueva partida, Continuar, Opciones, Salir. Mouse and keyboard share one focus,
    /// marked by the cream brush stroke behind the focused label.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Serializable]
        public class Item
        {
            public Selectable selectable;
            public TMP_Text label;
        }

        [Header("Menú principal")]
        public GameObject mainPanel;
        public RectTransform mainBrush;
        public Button newGameButton;
        public Button continueButton;
        public Button optionsButton;
        public Button quitButton;
        public Item[] mainItems;

        [Header("Opciones")]
        public GameObject optionsPanel;
        public RectTransform optionsBrush;
        public Toggle reduceFlashesToggle;
        public TMP_Text reduceFlashesValue;
        public Slider ambientVolumeSlider;
        public TMP_Text ambientVolumeValue;
        public Slider musicVolumeSlider;
        public TMP_Text musicVolumeValue;
        public Button optionsBackButton;

        [Header("Audio")]
        public MenuAudio menuAudio;
        public Item[] optionItems;

        [Header("Foco (pincelada crema)")]
        public Color normalTextColor = new Color(0.93f, 0.89f, 0.81f);
        public Color focusTextColor = new Color(0.08f, 0.07f, 0.07f);
        public Color disabledTextColor = new Color(0.55f, 0.55f, 0.55f, 0.85f);
        public float brushPadLeft = 34f;
        public float brushPadRight = 54f;
        public float brushHeightScale = 1.7f;
        public float brushFollow = 18f;

        [Header("Transición a la pantalla de personaje")]
        [Tooltip("Scene loaded by Nueva partida. Add it to Build Settings to connect it.")]
        public string characterSceneName = "CharacterCreation";
        [Tooltip("Scene loaded by Continuar when a save exists.")]
        public string continueSceneName = "";
        public CanvasGroup fade;
        public float fadeDuration = 0.8f;
        public TMP_Text statusLabel;
        public UnityEvent onNewGame;
        public UnityEvent onContinue;

        GameObject _lastSelected;
        GameObject _focusForSound;
        bool _silentFocusChange;
        bool _busy;
        float _statusTimer;
        float _ambientPrev, _musicPrev;

        void Awake()
        {
            // Coming back from character creation: keep using the piano that never stopped.
            if (MenuAudio.Active != null) menuAudio = MenuAudio.Active;

            // Confirm sound first, then the action; onClick only fires on enabled buttons.
            newGameButton.onClick.AddListener(() => Activate(NewGame));
            continueButton.onClick.AddListener(() => Activate(Continue));
            optionsButton.onClick.AddListener(() => Activate(OpenOptions));
            quitButton.onClick.AddListener(() => Activate(Quit));
            optionsBackButton.onClick.AddListener(() => Activate(CloseOptions));

            reduceFlashesToggle.SetIsOnWithoutNotify(MenuSettings.ReduceFlashes);
            reduceFlashesToggle.onValueChanged.AddListener(v =>
            {
                if (menuAudio != null) menuAudio.PlayConfirm();
                MenuSettings.ReduceFlashes = v;
                RefreshOptionValues();
            });

            _ambientPrev = MenuSettings.AmbientVolume;
            ambientVolumeSlider.SetValueWithoutNotify(_ambientPrev);
            ambientVolumeSlider.onValueChanged.AddListener(v =>
            {
                if (menuAudio != null) menuAudio.PlaySlider(v, _ambientPrev);
                _ambientPrev = v;
                MenuSettings.AmbientVolume = v;
                RefreshOptionValues();
            });

            if (musicVolumeSlider != null)
            {
                _musicPrev = MenuSettings.MusicVolume;
                musicVolumeSlider.SetValueWithoutNotify(_musicPrev);
                musicVolumeSlider.onValueChanged.AddListener(v =>
                {
                    if (menuAudio != null) menuAudio.PlaySlider(v, _musicPrev);
                    _musicPrev = v;
                    MenuSettings.MusicVolume = v;
                    RefreshOptionValues();
                });
            }
            RefreshOptionValues();
        }

        void Activate(Action action)
        {
            if (_busy) return;
            if (menuAudio != null) menuAudio.PlayConfirm();
            action();
        }

        void Start()
        {
            continueButton.interactable = MenuSettings.HasSave;
            optionsPanel.SetActive(false);
            mainPanel.SetActive(true);
            if (statusLabel != null) statusLabel.alpha = 0f;
            Select(newGameButton.gameObject);
            if (fade != null) { fade.alpha = 1f; StartCoroutine(FadeTo(0f, 1.6f)); }
        }

        void Update()
        {
            var es = EventSystem.current;
            if (es == null) return;

            bool optionsOpen = optionsPanel.activeSelf;
            var items = optionsOpen ? optionItems : mainItems;

            var sel = es.currentSelectedGameObject;
            if (sel == null || !IsItem(items, sel) || !sel.activeInHierarchy)
            {
                if (_lastSelected != null && IsItem(items, _lastSelected) && _lastSelected.activeInHierarchy)
                    es.SetSelectedGameObject(_lastSelected);
                else
                    es.SetSelectedGameObject(optionsOpen ? reduceFlashesToggle.gameObject : FirstInteractable(mainItems));
                sel = es.currentSelectedGameObject;
            }
            _lastSelected = sel;

            // One navigate sound per focus change, whether it came from arrows, hover or both.
            if (sel != _focusForSound)
            {
                if (!_silentFocusChange && _focusForSound != null && sel != null && menuAudio != null) menuAudio.PlayNavigate();
                _focusForSound = sel;
                _silentFocusChange = false;
            }

            UpdateFocus(items, optionsOpen ? optionsBrush : mainBrush, sel);

            if (optionsOpen && CancelPressed()) CloseOptions();

            if (statusLabel != null && _statusTimer > 0f)
            {
                _statusTimer -= Time.unscaledDeltaTime;
                statusLabel.alpha = Mathf.Clamp01(_statusTimer);
            }
        }

        static bool CancelPressed()
        {
            var kb = Keyboard.current;
            if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame)) return true;
            var gp = Gamepad.current;
            return gp != null && gp.buttonEast.wasPressedThisFrame;
        }

        // ---------- Actions

        public void NewGame()
        {
            if (_busy) return;
            StartCoroutine(NewGameRoutine());
        }

        IEnumerator NewGameRoutine()
        {
            _busy = true;
            onNewGame?.Invoke();
            bool canLoad = !string.IsNullOrEmpty(characterSceneName) && Application.CanStreamedLevelBeLoaded(characterSceneName);
            // The fade lasts at least as long as the confirm sound, so it is heard before the scene changes.
            // The piano keeps playing into character creation (MenuAudio survives the scene load).
            float fadeTime = Mathf.Max(fadeDuration, ConfirmLength());
            if (canLoad && menuAudio != null && !menuAudio.persistAcrossScenes) menuAudio.FadeOutMusic(fadeTime);
            yield return FadeTo(1f, fadeTime);
            if (canLoad)
            {
                SceneManager.LoadScene(characterSceneName);
                yield break;
            }
            Debug.LogWarning($"[MainMenu] Nueva partida: la escena '{characterSceneName}' no está en Build Settings. " +
                             "Crea la pantalla de personaje y añádela, o cambia 'Character Scene Name' en MainMenuController.");
            ShowStatus("La pantalla de personaje aún no está disponible.");
            yield return FadeTo(0f, fadeDuration * 0.6f);
            _busy = false;
        }

        public void Continue()
        {
            if (_busy || !MenuSettings.HasSave) return;
            onContinue?.Invoke();
            if (!string.IsNullOrEmpty(continueSceneName) && Application.CanStreamedLevelBeLoaded(continueSceneName))
                StartCoroutine(LoadAfterFade(continueSceneName));
        }

        IEnumerator LoadAfterFade(string scene)
        {
            _busy = true;
            float fadeTime = Mathf.Max(fadeDuration, ConfirmLength());
            if (menuAudio != null) menuAudio.Release(fadeTime);
            yield return FadeTo(1f, fadeTime);
            SceneManager.LoadScene(scene);
        }

        float ConfirmLength() => menuAudio != null && menuAudio.confirmClip != null ? menuAudio.confirmClip.length : 0f;

        public void OpenOptions()
        {
            if (_busy) return;
            SelectOnHover.BlockUntilPointerMoves();
            mainPanel.SetActive(false);
            optionsPanel.SetActive(true);
            RefreshOptionValues();
            Select(reduceFlashesToggle.gameObject);
        }

        public void CloseOptions()
        {
            SelectOnHover.BlockUntilPointerMoves();
            optionsPanel.SetActive(false);
            mainPanel.SetActive(true);
            Select(optionsButton.gameObject);
        }

        public void Quit()
        {
            if (_busy) return;
            StartCoroutine(QuitRoutine());
        }

        IEnumerator QuitRoutine()
        {
            _busy = true;
            float t = Mathf.Max(0.5f, ConfirmLength());
            if (menuAudio != null) menuAudio.Release(t);
            yield return FadeTo(1f, t);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------- Visuals

        void RefreshOptionValues()
        {
            if (reduceFlashesValue != null) reduceFlashesValue.text = reduceFlashesToggle.isOn ? "Sí" : "No";
            if (ambientVolumeValue != null) ambientVolumeValue.text = Mathf.RoundToInt(ambientVolumeSlider.value * 100f) + "%";
            if (musicVolumeValue != null && musicVolumeSlider != null) musicVolumeValue.text = Mathf.RoundToInt(musicVolumeSlider.value * 100f) + "%";
        }

        void UpdateFocus(Item[] items, RectTransform brush, GameObject selected)
        {
            TMP_Text focusLabel = null;
            foreach (var it in items)
            {
                if (it?.label == null || it.selectable == null) continue;
                bool isSel = it.selectable.gameObject == selected;
                if (isSel) focusLabel = it.label;
                Color target = !it.selectable.IsInteractable() ? disabledTextColor : isSel ? focusTextColor : normalTextColor;
                it.label.color = Color.Lerp(it.label.color, target, 1f - Mathf.Exp(-brushFollow * Time.unscaledDeltaTime));
            }

            if (brush == null) return;
            brush.gameObject.SetActive(focusLabel != null);
            if (focusLabel == null) return;

            var parent = (RectTransform)brush.parent;
            var lr = focusLabel.rectTransform;
            Vector3 leftMid = lr.TransformPoint(new Vector3(lr.rect.xMin, lr.rect.center.y));
            Vector2 local = parent.InverseTransformPoint(leftMid);
            float width = focusLabel.GetPreferredValues(focusLabel.text).x + brushPadLeft + brushPadRight;
            float height = focusLabel.fontSize * brushHeightScale;

            var targetPos = new Vector2(local.x - brushPadLeft, local.y);
            var targetSize = new Vector2(width, height);
            float k = 1f - Mathf.Exp(-brushFollow * Time.unscaledDeltaTime);
            bool jump = brush.sizeDelta.x < 1f;
            brush.anchoredPosition = jump ? targetPos : Vector2.Lerp(brush.anchoredPosition, targetPos, k);
            brush.sizeDelta = jump ? targetSize : Vector2.Lerp(brush.sizeDelta, targetSize, k);
        }

        void ShowStatus(string msg)
        {
            if (statusLabel == null) return;
            statusLabel.text = msg;
            _statusTimer = 3.5f;
            statusLabel.alpha = 1f;
        }

        IEnumerator FadeTo(float target, float duration)
        {
            if (fade == null) yield break;
            fade.blocksRaycasts = true;
            float start = fade.alpha, t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                fade.alpha = Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t / duration));
                yield return null;
            }
            fade.alpha = target;
            fade.blocksRaycasts = target > 0.01f;
        }

        /// <summary>Programmatic focus (panel open/close): moves the brush without the navigate sound.</summary>
        void Select(GameObject go)
        {
            _lastSelected = go;
            if (go != _focusForSound) _silentFocusChange = true;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(go);
        }

        static bool IsItem(Item[] items, GameObject go)
        {
            foreach (var it in items)
                if (it?.selectable != null && it.selectable.gameObject == go && it.selectable.IsInteractable()) return true;
            return false;
        }

        static GameObject FirstInteractable(Item[] items)
        {
            foreach (var it in items)
                if (it?.selectable != null && it.selectable.IsInteractable()) return it.selectable.gameObject;
            return null;
        }
    }
}
