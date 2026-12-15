using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EntreLasSombras.MainMenu
{
    /// <summary>Drops that cling to the glass and now and then slide down. Lives inside the glass mask.</summary>
    [RequireComponent(typeof(RectTransform))]
    public class GlassDroplets : MonoBehaviour
    {
        public Sprite dropletSprite;
        public int count = 14;
        public Vector2 sizeRange = new Vector2(5f, 12f);
        public Vector2 stickTime = new Vector2(1.5f, 7f);
        public Vector2 slideSpeed = new Vector2(18f, 55f);
        [Range(0, 1)] public float opacity = 0.75f;

        class Drop
        {
            public RectTransform rt;
            public Image img;
            public float wait, slideLeft, speed, fade;
        }

        readonly List<Drop> _drops = new List<Drop>();
        RectTransform _area;

        void Start()
        {
            _area = (RectTransform)transform;
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Drop", typeof(RectTransform), typeof(Image));
                go.hideFlags = HideFlags.DontSave;
                go.transform.SetParent(transform, false);
                var d = new Drop { rt = (RectTransform)go.transform, img = go.GetComponent<Image>() };
                d.img.sprite = dropletSprite;
                d.img.raycastTarget = false;
                Respawn(d, true);
                _drops.Add(d);
            }
        }

        void Respawn(Drop d, bool anywhere)
        {
            Rect r = _area.rect;
            float s = Random.Range(sizeRange.x, sizeRange.y);
            d.rt.sizeDelta = new Vector2(s, s * 1.15f);
            d.rt.anchorMin = d.rt.anchorMax = new Vector2(0.5f, 0.5f);
            float y = anywhere ? Random.Range(r.yMin, r.yMax) : Random.Range(r.center.y, r.yMax);
            d.rt.anchoredPosition = new Vector2(Random.Range(r.xMin, r.xMax), y);
            d.wait = Random.Range(stickTime.x, stickTime.y);
            d.slideLeft = 0f;
            d.fade = anywhere ? 1f : 0f;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            Rect r = _area.rect;
            foreach (var d in _drops)
            {
                d.fade = Mathf.MoveTowards(d.fade, 1f, dt * 0.8f);
                d.img.color = new Color(1, 1, 1, opacity * d.fade);

                if (d.slideLeft > 0f)
                {
                    float step = d.speed * dt;
                    d.slideLeft -= step;
                    var p = d.rt.anchoredPosition;
                    p.y -= step;
                    p.x += Mathf.Sin(Time.unscaledTime * 3f + p.y * 0.1f) * 0.15f;
                    d.rt.anchoredPosition = p;
                    if (p.y < r.yMin - 10f) Respawn(d, false);
                }
                else if ((d.wait -= dt) <= 0f)
                {
                    d.speed = Random.Range(slideSpeed.x, slideSpeed.y);
                    d.slideLeft = Random.Range(20f, 140f);
                    d.wait = Random.Range(stickTime.x, stickTime.y);
                }
            }
        }
    }
}
