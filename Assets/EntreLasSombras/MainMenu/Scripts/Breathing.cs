using UnityEngine;

namespace EntreLasSombras.MainMenu
{
    /// <summary>Almost imperceptible breathing: tiny vertical swell pivoted at the feet.</summary>
    public class Breathing : MonoBehaviour
    {
        public float period = 5f;
        [Tooltip("Vertical scale gain at full breath (0.004 = 0.4%).")]
        public float amount = 0.004f;

        void Update()
        {
            float p = (1f - Mathf.Cos(Time.unscaledTime * 2f * Mathf.PI / period)) * 0.5f;
            p = p * p * (3f - 2f * p);
            transform.localScale = new Vector3(1f + amount * 0.25f * p, 1f + amount * p, 1f);
        }
    }
}
