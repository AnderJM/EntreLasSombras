using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EntreLasSombras.CharacterCreation
{
    /// <summary>
    /// Focus look for the text buttons, the name field and the "default name" link:
    /// the label brightens, a cream brush stroke fades in under it and the frame/underline lights up.
    /// The controller tells it each frame whether it has the focus.
    /// </summary>
    [RequireComponent(typeof(Selectable))]
    public class FocusFx : MonoBehaviour
    {
        public TMP_Text label;
        [Tooltip("Brush stroke shown while focused (optional).")]
        public Graphic brush;
        [Tooltip("Frame or underline that lights up while focused (optional).")]
        public Graphic frame;

        public Color normalColor = new Color(0.93f, 0.89f, 0.81f, 0.78f);
        public Color focusColor = new Color(0.98f, 0.95f, 0.88f, 1f);
        public Color disabledColor = new Color(0.62f, 0.60f, 0.56f, 0.38f);
        [Range(0, 1)] public float frameNormalAlpha = 0.35f;
        [Range(0, 1)] public float frameFocusAlpha = 1f;
        [Range(0, 1)] public float frameDisabledAlpha = 0.15f;
        [Range(0, 1)] public float brushAlpha = 0.9f;
        public float speed = 16f;

        Selectable _sel;
        float _brushBaseWidth = -1f;

        public Selectable Selectable => _sel != null ? _sel : (_sel = GetComponent<Selectable>());

        /// <summary>Instant refresh (used when a panel opens so nothing animates in from a stale state).</summary>
        public void Snap(bool focused) => Apply(focused, 1f);

        public void Tick(bool focused, float dt) => Apply(focused, 1f - Mathf.Exp(-speed * dt));

        void Apply(bool focused, float k)
        {
            bool on = Selectable.IsInteractable();
            if (label != null)
                label.color = Color.Lerp(label.color, !on ? disabledColor : focused ? focusColor : normalColor, k);
            if (frame != null)
            {
                var c = frame.color;
                c.a = Mathf.Lerp(c.a, !on ? frameDisabledAlpha : focused ? frameFocusAlpha : frameNormalAlpha, k);
                frame.color = c;
            }
            if (brush != null)
            {
                var c = brush.color;
                c.a = Mathf.Lerp(c.a, on && focused ? brushAlpha : 0f, k);
                brush.color = c;
                // the stroke "draws" from the left as it appears
                var rt = brush.rectTransform;
                if (_brushBaseWidth < 0f) _brushBaseWidth = rt.sizeDelta.x;
                rt.sizeDelta = new Vector2(_brushBaseWidth * Mathf.Lerp(0.55f, 1f, c.a / Mathf.Max(brushAlpha, 0.01f)), rt.sizeDelta.y);
            }
        }
    }
}
