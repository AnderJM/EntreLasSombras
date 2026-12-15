using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EntreLasSombras.MainMenu
{
    /// <summary>
    /// Gentle cloth sway for a cut-out layer: the quad is split into rows that shift sideways,
    /// pinned at the top and moving most at the bottom.
    /// </summary>
    [RequireComponent(typeof(Graphic))]
    public class MeshSway : BaseMeshEffect
    {
        [Min(1)] public int rows = 16;
        [Tooltip("Max sideways shift at the bottom, in layer pixels.")]
        public float amplitude = 2f;
        public float cyclesPerSecond = 0.18f;
        public float wavePhase = 2.4f;
        public float pinPower = 1.6f;
        public float timeOffset;

        static readonly List<UIVertex> s_Verts = new List<UIVertex>();
        float _t;

        void Update()
        {
            if (!Application.isPlaying || graphic == null) return;
            _t += Time.unscaledDeltaTime;
            graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive()) return;
            s_Verts.Clear();
            vh.GetUIVertexStream(s_Verts);
            if (s_Verts.Count != 6) return;

            Vector3 min = s_Verts[0].position, max = min;
            Vector4 uvMin = s_Verts[0].uv0, uvMax = uvMin;
            foreach (var v in s_Verts)
            {
                min = Vector3.Min(min, v.position);
                max = Vector3.Max(max, v.position);
                uvMin = Vector4.Min(uvMin, v.uv0);
                uvMax = Vector4.Max(uvMax, v.uv0);
            }
            Color32 col = s_Verts[0].color;

            vh.Clear();
            float time = _t + timeOffset;
            for (int r = 0; r <= rows; r++)
            {
                float k = r / (float)rows; // 0 bottom .. 1 top
                float weight = Mathf.Pow(1f - k, pinPower);
                float w = Mathf.Sin((time * cyclesPerSecond * 2f * Mathf.PI) + k * wavePhase) * 0.75f
                        + Mathf.Sin((time * cyclesPerSecond * 1.63f * 2f * Mathf.PI) + 1.3f + k * wavePhase * 0.6f) * 0.25f;
                float dx = amplitude * weight * w;
                float y = Mathf.Lerp(min.y, max.y, k);
                float vv = Mathf.Lerp(uvMin.y, uvMax.y, k);
                vh.AddVert(new Vector3(min.x + dx, y), col, new Vector4(uvMin.x, vv));
                vh.AddVert(new Vector3(max.x + dx, y), col, new Vector4(uvMax.x, vv));
            }
            for (int r = 0; r < rows; r++)
            {
                int i = r * 2;
                vh.AddTriangle(i, i + 2, i + 3);
                vh.AddTriangle(i, i + 3, i + 1);
            }
        }
    }
}
