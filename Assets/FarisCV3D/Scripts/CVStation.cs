using System.Collections.Generic;
using UnityEngine;

namespace FarisCV3D
{
    /// <summary>
    /// A tree or rock that holds one CV section. It glows, carries a floating marker,
    /// a ground ring, a coloured light and a pixel label, and lights up more when
    /// the mouse is over it or the goat is standing next to it.
    /// </summary>
    public class CVStation : MonoBehaviour
    {
        public static readonly List<CVStation> All = new List<CVStation>();

        [Header("Set by the scene builder")]
        public StationKind kind;
        [Tooltip("Index into CVData.sections.")]
        public int sectionIndex;
        [Tooltip("How far from the centre the goat stops to read.")]
        public float approachDistance = 2.6f;
        [Tooltip("The goat cannot walk closer than this.")]
        public float blockRadius = 1.4f;
        public float markerHeight = 7f;
        public Renderer[] modelRenderers;

        public string Label { get; private set; } = "";
        public Color Accent { get; private set; } = Color.yellow;
        public bool Hovered { get; set; }
        public bool Nearby { get; set; }
        public bool Visited { get; set; }

        Transform m_Marker, m_Ring, m_LabelRoot;
        Material m_RingMat, m_MarkerMat;
        Light m_Light;
        PixelText m_LabelText;
        MaterialPropertyBlock m_Block;
        float m_Glow, m_Phase;
        static readonly int k_Emission = Shader.PropertyToID("_EmissionColor");
        static readonly int k_BaseColor = Shader.PropertyToID("_BaseColor");

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public Vector3 Position => transform.position;

        /// <summary>Point on the ring around the station closest to <paramref name="from"/>.</summary>
        public Vector3 ApproachPoint(Vector3 from)
        {
            Vector3 d = from - transform.position;
            d.y = 0;
            if (d.sqrMagnitude < 0.01f) d = -transform.position;
            if (d.sqrMagnitude < 0.01f) d = Vector3.back;
            return transform.position + d.normalized * approachDistance;
        }

        public void Init(CVSection section, int number, Material ringMaterial, Material markerMaterial)
        {
            Label = section.pixelLabel;
            Accent = section.accent;
            m_Phase = number * 0.9f;
            m_Block = new MaterialPropertyBlock();

            // Ground ring.
            var ring = new GameObject("Highlight Ring");
            ring.transform.SetParent(transform, false);
            ring.transform.localPosition = new Vector3(0, 0.04f, 0);
            ring.AddComponent<MeshFilter>().sharedMesh = BuildRing(approachDistance - 0.35f, approachDistance + 0.05f, 64);
            var rr = ring.AddComponent<MeshRenderer>();
            rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            m_RingMat = new Material(ringMaterial);
            rr.sharedMaterial = m_RingMat;
            m_Ring = ring.transform;

            // Floating diamond marker.
            var marker = new GameObject("Marker");
            marker.transform.SetParent(transform, false);
            marker.transform.localPosition = new Vector3(0, markerHeight, 0);
            marker.transform.localScale = new Vector3(0.55f, 0.85f, 0.55f);
            marker.AddComponent<MeshFilter>().sharedMesh = BuildDiamond();
            var mr = marker.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            m_MarkerMat = new Material(markerMaterial);
            m_MarkerMat.SetColor(k_BaseColor, Accent);
            m_MarkerMat.SetColor(k_Emission, Accent * 1.6f);
            mr.sharedMaterial = m_MarkerMat;
            m_Marker = marker.transform;

            // Coloured glow light.
            var lightGo = new GameObject("Glow Light");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0, 1.6f, 0);
            m_Light = lightGo.AddComponent<Light>();
            m_Light.type = LightType.Point;
            m_Light.color = Accent;
            m_Light.range = approachDistance * 2.6f;
            m_Light.intensity = 1.5f;
            m_Light.shadows = LightShadows.None;

            // Pixel label above the marker.
            var canvasGo = new GameObject("Label", typeof(RectTransform), typeof(Canvas));
            canvasGo.transform.SetParent(transform, false);
            canvasGo.transform.localPosition = new Vector3(0, markerHeight + 1.25f, 0);
            canvasGo.transform.localScale = Vector3.one * 0.02f;
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvasGo.transform).sizeDelta = new Vector2(600, 80);
            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(canvasGo.transform, false);
            var trt = (RectTransform)textGo.transform;
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = trt.offsetMax = Vector2.zero;
            m_LabelText = textGo.AddComponent<PixelText>();
            m_LabelText.alignment = TextAnchor.MiddleCenter;
            m_LabelText.pixelSize = 6;
            m_LabelText.shadowColor = new Color(0, 0, 0, 0.6f);
            m_LabelText.text = number + " " + Label;
            m_LabelText.raycastTarget = false;
            m_LabelRoot = canvasGo.transform;
        }

        void Update()
        {
            if (m_Block == null) return; // not initialised yet (or scripts were recompiled during Play)
            float t = Time.time + m_Phase;
            bool focus = Hovered || Nearby;
            float targetGlow = focus ? 0.55f + 0.2f * Mathf.Sin(t * 6f) : 0.16f + 0.08f * Mathf.Sin(t * 2.2f);
            m_Glow = Mathf.Lerp(m_Glow, targetGlow, 1f - Mathf.Exp(-10f * Time.deltaTime));

            if (modelRenderers != null)
            {
                foreach (var r in modelRenderers)
                {
                    if (!r) continue;
                    r.GetPropertyBlock(m_Block);
                    m_Block.SetColor(k_Emission, Accent * m_Glow);
                    r.SetPropertyBlock(m_Block);
                }
            }

            if (m_Ring)
            {
                Color c = Accent;
                c.a = focus ? 0.85f : 0.35f + 0.15f * Mathf.Sin(t * 2.2f);
                m_RingMat.color = c;
                float s = focus ? 1f + 0.06f * Mathf.Sin(t * 6f) : 1f;
                m_Ring.localScale = new Vector3(s, 1, s);
            }

            if (m_Marker)
            {
                m_Marker.localPosition = new Vector3(0, markerHeight + 0.3f * Mathf.Sin(t * 2f), 0);
                m_Marker.Rotate(0, (focus ? 180f : 70f) * Time.deltaTime, 0, Space.World);
                float s = focus ? 1.25f : 1f;
                m_Marker.localScale = Vector3.Lerp(m_Marker.localScale, new Vector3(0.55f, 0.85f, 0.55f) * s, 0.2f);
                Color mc = Visited ? new Color(1f, 0.82f, 0.3f) : Accent;
                m_MarkerMat.SetColor(k_BaseColor, mc);
                m_MarkerMat.SetColor(k_Emission, mc * (focus ? 3f : 1.4f));
            }

            if (m_Light) m_Light.intensity = focus ? 4f : 1.4f;

            if (m_LabelRoot)
            {
                var cam = Camera.main;
                float scale = 0.02f;
                if (cam)
                {
                    m_LabelRoot.rotation = cam.transform.rotation;
                    // Keep the label about the same size on screen, so it never fills the view up close.
                    float dist = Vector3.Distance(cam.transform.position, m_LabelRoot.position);
                    scale = Mathf.Clamp(dist * 0.0011f, 0.004f, 0.03f);
                }
                m_LabelText.color = focus ? Color.white : new Color(1f, 1f, 1f, 0.85f);
                m_LabelRoot.localScale = Vector3.one * (focus ? scale * 1.15f : scale);
            }
        }

        // ---------------------------------------------------------------- meshes

        static Mesh BuildRing(float inner, float outer, int segments)
        {
            var m = new Mesh { name = "CV Ring" };
            var v = new Vector3[segments * 2];
            var tris = new int[segments * 6];
            for (int i = 0; i < segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                v[i * 2] = dir * inner;
                v[i * 2 + 1] = dir * outer;
                int n = (i + 1) % segments;
                int k = i * 6;
                tris[k] = i * 2; tris[k + 1] = n * 2; tris[k + 2] = i * 2 + 1;
                tris[k + 3] = i * 2 + 1; tris[k + 4] = n * 2; tris[k + 5] = n * 2 + 1;
            }
            m.vertices = v;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        static Mesh BuildDiamond()
        {
            Vector3 top = Vector3.up, bottom = Vector3.down;
            Vector3[] mid = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = mid[i], b = mid[(i + 1) % 4];
                int k = verts.Count;
                verts.Add(top); verts.Add(a); verts.Add(b);
                tris.Add(k); tris.Add(k + 1); tris.Add(k + 2);
                k = verts.Count;
                verts.Add(bottom); verts.Add(b); verts.Add(a);
                tris.Add(k); tris.Add(k + 1); tris.Add(k + 2);
            }
            var m = new Mesh { name = "CV Diamond" };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
