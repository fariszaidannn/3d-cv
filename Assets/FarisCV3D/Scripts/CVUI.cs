using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FarisCV3D
{
    /// <summary>Small helpers for building uGUI from code.</summary>
    public static class CVUI
    {
        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Stretch(RectTransform rt, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static RectTransform Anchor(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image Image(Transform parent, string name, Sprite sprite, Color color, bool sliced = true)
        {
            var img = Rect(name, parent).gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.type = sliced && sprite && sprite.border != Vector4.zero ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            return img;
        }

        public static PixelText Pixel(Transform parent, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var t = Rect("Pixel " + text, parent).gameObject.AddComponent<PixelText>();
            t.pixelSize = size;
            t.color = color;
            t.alignment = align;
            t.text = text;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>
        /// The built-in UI font has no glyphs past Latin-1. On desktop Unity borrows missing ones from
        /// system fonts, but in the browser they simply vanish, so swap the few we use for safe ones.
        /// </summary>
        public static string Safe(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            return s.Replace('\u2013', '-').Replace("\u2014", " - ").Replace("\u2190", "\u00AB").Replace("\u2192", "\u00BB")
                    .Replace('\u2018', '\'').Replace('\u2019', '\'').Replace('\u201C', '"').Replace('\u201D', '"').Replace("\u2026", "...");
        }

        public static Text Text(Transform parent, string name, Font font, string text, int size, Color color,
            FontStyle style = FontStyle.Normal, TextAnchor align = TextAnchor.UpperLeft, float lineSpacing = 1.15f)
        {
            var t = Rect(name, parent).gameObject.AddComponent<Text>();
            t.font = font;
            t.text = Safe(text);
            t.fontSize = size;
            t.color = color;
            t.fontStyle = style;
            t.alignment = align;
            t.lineSpacing = lineSpacing;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            t.raycastTarget = false;
            return t;
        }

        public static T Layout<T>(GameObject go, int left, int right, int top, int bottom, float spacing,
            bool controlW = true, bool controlH = true, bool expandW = true, bool expandH = false)
            where T : HorizontalOrVerticalLayoutGroup
        {
            var g = go.AddComponent<T>();
            g.padding = new RectOffset(left, right, top, bottom);
            g.spacing = spacing;
            g.childControlWidth = controlW;
            g.childControlHeight = controlH;
            g.childForceExpandWidth = expandW;
            g.childForceExpandHeight = expandH;
            return g;
        }

        public static LayoutElement Size(Component c, float w = -1, float h = -1, float flexW = -1, float flexH = -1)
        {
            if (!c.TryGetComponent<LayoutElement>(out var le)) le = c.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = w;
            le.preferredHeight = h;
            le.flexibleWidth = flexW;
            le.flexibleHeight = flexH;
            if (w >= 0) le.minWidth = w;
            if (h >= 0) le.minHeight = h;
            return le;
        }

        public static void Fit(GameObject go, bool horizontal = true, bool vertical = true)
        {
            var f = go.AddComponent<ContentSizeFitter>();
            f.horizontalFit = horizontal ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
            f.verticalFit = vertical ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
        }

        // ------------------------------------------------------------- sprites

        static readonly Dictionary<(Sprite, Vector4), Sprite> s_Sliced = new Dictionary<(Sprite, Vector4), Sprite>();

        /// <summary>Copy of a pixel sprite with 9-slice borders, so it stretches without blurring its frame.</summary>
        public static Sprite Sliced(Sprite src, Vector4 border)
        {
            if (!src) return null;
            if (s_Sliced.TryGetValue((src, border), out var s) && s) return s;
            s = Sprite.Create(src.texture, src.rect, new Vector2(0.5f, 0.5f), src.pixelsPerUnit, 0,
                SpriteMeshType.FullRect, border);
            s.name = src.name + " (sliced)";
            s_Sliced[(src, border)] = s;
            return s;
        }

        static readonly Dictionary<int, Sprite> s_Rounded = new Dictionary<int, Sprite>();

        /// <summary>A smooth white rounded rectangle, generated once, for the CV pop-up.</summary>
        public static Sprite Rounded(int radius)
        {
            if (s_Rounded.TryGetValue(radius, out var cached) && cached) return cached;
            int size = radius * 2 + 4;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "Rounded " + radius,
            };
            var px = new Color32[size * size];
            float c = size * 0.5f;
            float inner = c - radius;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(Mathf.Abs(x + 0.5f - c) - inner, 0f);
                float dy = Mathf.Max(Mathf.Abs(y + 0.5f - c) - inner, 0f);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                byte a = (byte)(Mathf.Clamp01(radius - d + 0.5f) * 255f);
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            float b = radius + 1;
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            s_Rounded[radius] = sprite;
            return sprite;
        }
    }
}
