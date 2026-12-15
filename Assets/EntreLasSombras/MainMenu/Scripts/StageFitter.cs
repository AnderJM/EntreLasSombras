using UnityEngine;

namespace EntreLasSombras.MainMenu
{
    /// <summary>
    /// Keeps the illustration stage at its pixel size and scales it to cover the parent
    /// (like "envelope"), so every art layer can be placed in background pixel coordinates.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public class StageFitter : MonoBehaviour
    {
        public Vector2 artSize = new Vector2(1672, 941);

        void LateUpdate()
        {
            var rt = (RectTransform)transform;
            var parent = rt.parent as RectTransform;
            if (parent == null) return;

            var center = new Vector2(0.5f, 0.5f);
            if (rt.anchorMin != center) rt.anchorMin = center;
            if (rt.anchorMax != center) rt.anchorMax = center;
            if (rt.pivot != center) rt.pivot = center;
            if (rt.sizeDelta != artSize) rt.sizeDelta = artSize;
            if (rt.anchoredPosition != Vector2.zero) rt.anchoredPosition = Vector2.zero;

            Rect r = parent.rect;
            if (r.width <= 0 || r.height <= 0) return;
            float s = Mathf.Max(r.width / artSize.x, r.height / artSize.y);
            var scale = new Vector3(s, s, 1);
            if (rt.localScale != scale) rt.localScale = scale;
        }
    }
}
