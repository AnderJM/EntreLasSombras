using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EntreLasSombras.CharacterCreation
{
    /// <summary>
    /// One selectable portrait card. Chosen: ivory frame and a brush stroke beside the name.
    /// Focused (keyboard or hover) but not chosen: the dim frame brightens and the card lifts a little.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class CharacterCard : MonoBehaviour
    {
        public PlayableCharacter character;
        public Image portrait;
        [Tooltip("Thin frame always visible, dim.")]
        public Image frameDim;
        [Tooltip("Ivory frame shown when this card is the chosen one.")]
        public Image frameChosen;
        public TMP_Text nameLabel;
        [Tooltip("Brush stroke beside the name, shown when chosen.")]
        public Image nameBrush;

        public Color nameNormal = new Color(0.93f, 0.89f, 0.81f, 0.72f);
        public Color nameChosen = new Color(0.98f, 0.95f, 0.88f, 1f);
        public Color portraitNormal = new Color(0.78f, 0.78f, 0.80f, 1f);
        public Color portraitFocus = new Color(0.92f, 0.92f, 0.93f, 1f);
        public Color portraitChosen = Color.white;
        [Range(0, 1)] public float dimAlpha = 0.35f;
        [Range(0, 1)] public float dimFocusAlpha = 0.8f;
        public float focusScale = 1.025f;
        public float speed = 14f;

        Button _button;
        public Button Button => _button != null ? _button : (_button = GetComponent<Button>());
        public Sprite PortraitSprite => portrait != null ? portrait.sprite : null;

        public void Snap(bool focused, bool chosen) => Apply(focused, chosen, 1f);

        public void Tick(bool focused, bool chosen, float dt) => Apply(focused, chosen, 1f - Mathf.Exp(-speed * dt));

        void Apply(bool focused, bool chosen, float k)
        {
            if (frameDim != null)
                frameDim.color = Fade(frameDim.color, chosen ? 0f : focused ? dimFocusAlpha : dimAlpha, k);
            if (frameChosen != null)
                frameChosen.color = Fade(frameChosen.color, chosen ? 1f : 0f, k);
            if (nameBrush != null)
                nameBrush.color = Fade(nameBrush.color, chosen ? 0.92f : 0f, k);
            if (nameLabel != null)
                nameLabel.color = Color.Lerp(nameLabel.color, chosen || focused ? nameChosen : nameNormal, k);
            if (portrait != null)
                portrait.color = Color.Lerp(portrait.color, chosen ? portraitChosen : focused ? portraitFocus : portraitNormal, k);
            float s = Mathf.Lerp(transform.localScale.x, focused ? focusScale : 1f, k);
            transform.localScale = new Vector3(s, s, 1f);
        }

        static Color Fade(Color c, float a, float k)
        {
            c.a = Mathf.Lerp(c.a, a, k);
            return c;
        }
    }
}
