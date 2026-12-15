using System;
using System.Collections;
using EntreLasSombras.MainMenu;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EntreLasSombras.CharacterCreation
{
    /// <summary>
    /// Nueva partida flow: choose Chico or Chica, then name them, then hand both to the chapter screen.
    /// Mouse and keyboard share one focus (hover moves it, like the main menu); the menu's navigate and
    /// confirm sounds are reused and the piano keeps playing from the main menu.
    /// Nothing is saved here: cancelling leaves the previous game untouched.
    /// </summary>
    public class CharacterCreationController : MonoBehaviour
    {
        [Header("Selección")]
        public GameObject selectionPanel;
        [Tooltip("Left to right: Chico, Chica.")]
        public CharacterCard[] cards;
        public Button selectionBackButton;
        public Button selectionContinueButton;

        [Header("Nombre")]
        public GameObject namePanel;
        public Image namePortrait;
        public TMP_InputField nameField;
        public TMP_Text namePlaceholder;
        public Button useDefaultButton;
        public Button nameBackButton;
        public Button nameConfirmButton;

        [Header("Transiciones")]
        public string mainMenuScene = "MainMenu";
        [Tooltip("Chapter screen loaded after confirming. Add it to Build Settings to connect it; " +
                 "it reads NewGameSession.Character and NewGameSession.PlayerName.")]
        public string chapterSceneName = "ChapterSelect";
        public CanvasGroup fade;
        public float fadeInDuration = 0.9f;
        public float fadeDuration = 0.8f;
        public TMP_Text statusLabel;
        [Tooltip("Called after confirming, once NewGameSession holds the character and name.")]
        public UnityEvent onConfirmed;

        readonly string[] _names = new string[2];
        bool _hasChoice;
        PlayableCharacter _chosen;
        bool _busy;
        GameObject _lastSelected, _focusForSound;
        bool _silentFocusChange;
        float _statusTimer;
        FocusFx[] _fx;

        // ---- state for checks
        public bool HasChoice => _hasChoice;
        public PlayableCharacter ChosenCharacter => _chosen;
        public bool NamePanelOpen => namePanel != null && namePanel.activeSelf;
        public bool Busy => _busy;
        public string StatusText => statusLabel != null ? statusLabel.text : "";

        static MenuAudio Audio => MenuAudio.Active;

        void Awake()
        {
            _names[0] = NewGameSession.DefaultName(PlayableCharacter.Chico);
            _names[1] = NewGameSession.DefaultName(PlayableCharacter.Chica);
            _fx = GetComponentsInChildren<FocusFx>(true);

            foreach (var card in cards)
            {
                var c = card;
                c.Button.onClick.AddListener(() => Activate(() => Choose(c.character)));
            }
            selectionContinueButton.onClick.AddListener(() => Activate(OpenNamePanel));
            selectionBackButton.onClick.AddListener(() => Activate(BackToMenu));
            useDefaultButton.onClick.AddListener(() => Activate(UseDefaultName));
            nameBackButton.onClick.AddListener(() => Activate(CloseNamePanel));
            nameConfirmButton.onClick.AddListener(() => Activate(ConfirmName));

            nameField.characterLimit = NewGameSession.MaxNameLength;
            nameField.onValueChanged.AddListener(v => { if (NamePanelOpen) _names[(int)_chosen] = v; });
            nameField.onSubmit.AddListener(_ =>
            {
                if (!NamePanelOpen || _busy) return;
                Audio?.PlayConfirm();
                ConfirmName();
            });
        }

        void Start()
        {
            namePanel.SetActive(false);
            selectionPanel.SetActive(true);
            selectionContinueButton.interactable = false;
            UpdateNavigation();
            if (statusLabel != null) statusLabel.alpha = 0f;
            Select(cards[0].gameObject);
            SnapVisuals();
            if (fade != null) { fade.alpha = 1f; StartCoroutine(FadeTo(0f, fadeInDuration)); }
        }

        void Update()
        {
            var es = EventSystem.current;
            if (es == null) return;

            var sel = es.currentSelectedGameObject;
            if (sel == null || !IsCurrentItem(sel))
            {
                es.SetSelectedGameObject(_lastSelected != null && IsCurrentItem(_lastSelected) ? _lastSelected : DefaultFocus());
                sel = es.currentSelectedGameObject;
            }
            _lastSelected = sel;

            // One navigate sound per focus change, from arrows or hover.
            if (sel != _focusForSound)
            {
                if (!_silentFocusChange && _focusForSound != null && sel != null) Audio?.PlayNavigate();
                _focusForSound = sel;
                _silentFocusChange = false;
            }

            float dt = Time.unscaledDeltaTime;
            foreach (var card in cards) card.Tick(sel == card.gameObject, _hasChoice && card.character == _chosen, dt);
            foreach (var fx in _fx) if (fx.gameObject.activeInHierarchy) fx.Tick(sel == fx.gameObject, dt);

            if (!_busy && CancelPressed())
            {
                if (NamePanelOpen) CloseNamePanel();
                else BackToMenu();
            }

            if (statusLabel != null && _statusTimer > 0f)
            {
                _statusTimer -= dt;
                statusLabel.alpha = Mathf.Clamp01(_statusTimer);
            }
        }

        // ---------------------------------------------------------------- actions

        void Activate(Action action)
        {
            if (_busy) return;
            Audio?.PlayConfirm();
            action();
        }

        /// <summary>Marks a card as the chosen character and enables Continuar.</summary>
        public void Choose(PlayableCharacter c)
        {
            if (_busy) return;
            _hasChoice = true;
            _chosen = c;
            selectionContinueButton.interactable = true;
            UpdateNavigation();
        }

        public void OpenNamePanel()
        {
            if (_busy || !_hasChoice) return;
            SelectOnHover.BlockUntilPointerMoves();
            selectionPanel.SetActive(false);
            namePanel.SetActive(true);

            var card = CardFor(_chosen);
            if (namePortrait != null && card != null) namePortrait.sprite = card.PortraitSprite;
            if (namePlaceholder != null) namePlaceholder.text = NewGameSession.DefaultName(_chosen);
            nameField.SetTextWithoutNotify(_names[(int)_chosen]);
            Select(nameField.gameObject);   // selecting activates the field with its text selected
            SnapVisuals();
        }

        /// <summary>Volver from the name panel: back to the cards with the previous choice kept.</summary>
        public void CloseNamePanel()
        {
            if (_busy || !NamePanelOpen) return;
            _names[(int)_chosen] = nameField.text;
            if (nameField.isFocused) nameField.DeactivateInputField();
            SelectOnHover.BlockUntilPointerMoves();
            namePanel.SetActive(false);
            selectionPanel.SetActive(true);
            Select(CardFor(_chosen).gameObject);
            SnapVisuals();
        }

        public void UseDefaultName()
        {
            string d = NewGameSession.DefaultName(_chosen);
            _names[(int)_chosen] = d;
            nameField.text = d;
        }

        /// <summary>Confirms character and name and moves on to the chapter screen when it exists.</summary>
        public void ConfirmName()
        {
            if (_busy || !_hasChoice) return;
            string name = NewGameSession.ResolveName(_chosen, nameField.text);
            nameField.SetTextWithoutNotify(name);
            _names[(int)_chosen] = name;
            NewGameSession.Confirm(_chosen, name);
            onConfirmed?.Invoke();

            if (!string.IsNullOrEmpty(chapterSceneName) && Application.CanStreamedLevelBeLoaded(chapterSceneName))
            {
                StartCoroutine(LoadAfterFade(chapterSceneName));
                return;
            }
            Debug.LogWarning($"[CharacterCreation] Personaje confirmado: {NewGameSession.DisplayName(_chosen)} \"{name}\". La escena " +
                             $"'{chapterSceneName}' no está en Build Settings. Crea la pantalla de capítulos, añádela a Build Settings " +
                             "(o cambia 'Chapter Scene Name') y lee NewGameSession.Character / PlayerName allí.");
            ShowStatus($"Personaje confirmado: {name}. La pantalla de capítulos aún no está conectada.");
        }

        /// <summary>Volver from the cards: back to the main menu. Nothing was saved, so the previous game stays.</summary>
        public void BackToMenu()
        {
            if (_busy) return;
            NewGameSession.Clear();
            if (Application.CanStreamedLevelBeLoaded(mainMenuScene)) StartCoroutine(LoadAfterFade(mainMenuScene));
            else Debug.LogWarning($"[CharacterCreation] La escena '{mainMenuScene}' no está en Build Settings.");
        }

        IEnumerator LoadAfterFade(string scene)
        {
            _busy = true;
            // The piano keeps playing (MenuAudio survives the load); only the picture fades.
            float t = Mathf.Max(fadeDuration, Audio != null && Audio.confirmClip != null ? Audio.confirmClip.length : 0f);
            yield return FadeTo(1f, t);
            SceneManager.LoadScene(scene);
        }

        // ---------------------------------------------------------------- focus and navigation

        bool IsCurrentItem(GameObject go)
        {
            if (go == null || !go.activeInHierarchy) return false;
            var s = go.GetComponent<Selectable>();
            if (s == null || !s.IsInteractable()) return false;
            var panel = NamePanelOpen ? namePanel.transform : selectionPanel.transform;
            return go.transform.IsChildOf(panel);
        }

        GameObject DefaultFocus()
        {
            if (NamePanelOpen) return nameField.gameObject;
            return _hasChoice ? CardFor(_chosen).gameObject : cards[0].gameObject;
        }

        CharacterCard CardFor(PlayableCharacter c)
        {
            foreach (var card in cards) if (card.character == c) return card;
            return cards[0];
        }

        void UpdateNavigation()
        {
            Selectable left = cards[0].Button, right = cards[1].Button;
            Selectable back = selectionBackButton, cont = selectionContinueButton;
            Selectable contOrBack = cont.interactable ? cont : back;
            SetNav(left, null, null, right, back);
            SetNav(right, null, left, null, contOrBack);
            SetNav(back, left, null, cont.interactable ? cont : null, null);
            SetNav(cont, right, back, null, null);

            SetNav(nameField, null, null, null, useDefaultButton);
            SetNav(useDefaultButton, nameField, null, null, nameConfirmButton);
            SetNav(nameBackButton, useDefaultButton, null, nameConfirmButton, null);
            SetNav(nameConfirmButton, useDefaultButton, nameBackButton, null, null);
        }

        static void SetNav(Selectable s, Selectable up, Selectable left, Selectable right, Selectable down)
        {
            s.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = up,
                selectOnLeft = left,
                selectOnRight = right,
                selectOnDown = down,
            };
        }

        void SnapVisuals()
        {
            var sel = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            foreach (var card in cards) card.Snap(sel == card.gameObject, _hasChoice && card.character == _chosen);
            foreach (var fx in _fx) fx.Snap(sel == fx.gameObject);
        }

        /// <summary>Programmatic focus (panel changes): no navigate sound.</summary>
        void Select(GameObject go)
        {
            _lastSelected = go;
            if (go != _focusForSound) _silentFocusChange = true;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(go);
        }

        static bool CancelPressed()
        {
            // Backspace is left alone: it edits the name.
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) return true;
            var gp = Gamepad.current;
            return gp != null && gp.buttonEast.wasPressedThisFrame;
        }

        // ---------------------------------------------------------------- misc

        void ShowStatus(string msg)
        {
            if (statusLabel == null) return;
            statusLabel.text = msg;
            _statusTimer = 6f;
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
    }
}
