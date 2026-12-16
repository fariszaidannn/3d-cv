using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace FarisCV3D
{
    /// <summary>
    /// Crisp pixel-art text for the HUD. Draws a built-in 5x7 bitmap font as solid quads,
    /// so it needs no font file and stays sharp at any size. Text is shown in capitals.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class PixelText : MaskableGraphic, ILayoutElement
    {
        [TextArea(1, 4)][SerializeField] string m_Text = "";
        [Min(1)] public int pixelSize = 3;
        public int letterSpacing = 1;
        public int lineSpacing = 3;
        public TextAnchor alignment = TextAnchor.MiddleLeft;
        public bool dropShadow = true;
        public Color shadowColor = new Color(0f, 0f, 0f, 0.35f);

        public string text
        {
            get => m_Text;
            set
            {
                value ??= "";
                if (m_Text == value) return;
                m_Text = value;
                SetVerticesDirty();
                SetLayoutDirty();
            }
        }

        const int GW = 5, GH = 7;
        static Dictionary<char, byte[]> s_Glyphs;

        // ---------------------------------------------------------------- mesh

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (string.IsNullOrEmpty(m_Text)) return;

            string[] lines = m_Text.Split('\n');
            int adv = GW + letterSpacing;
            int lineH = GH + lineSpacing;
            float p = pixelSize;
            Rect r = GetPixelAdjustedRect();

            float totalH = (lines.Length * lineH - lineSpacing) * p;
            float top;
            switch (alignment)
            {
                case TextAnchor.UpperLeft: case TextAnchor.UpperCenter: case TextAnchor.UpperRight:
                    top = r.yMax; break;
                case TextAnchor.LowerLeft: case TextAnchor.LowerCenter: case TextAnchor.LowerRight:
                    top = r.yMin + totalH; break;
                default:
                    top = r.center.y + totalH * 0.5f; break;
            }
            top = Mathf.Round(top);

            for (int li = 0; li < lines.Length; li++)
            {
                string line = lines[li];
                float w = Mathf.Max(0, line.Length * adv - letterSpacing) * p;
                float x0;
                switch (alignment)
                {
                    case TextAnchor.UpperLeft: case TextAnchor.MiddleLeft: case TextAnchor.LowerLeft:
                        x0 = r.xMin; break;
                    case TextAnchor.UpperRight: case TextAnchor.MiddleRight: case TextAnchor.LowerRight:
                        x0 = r.xMax - w; break;
                    default:
                        x0 = r.center.x - w * 0.5f; break;
                }
                x0 = Mathf.Round(x0);
                float lineTop = top - li * lineH * p;

                if (dropShadow)
                {
                    Color sc = shadowColor;
                    sc.a *= color.a;
                    DrawLine(vh, line, x0 + p, lineTop - p, p, adv, sc);
                }
                DrawLine(vh, line, x0, lineTop, p, adv, color);
            }
        }

        static void DrawLine(VertexHelper vh, string line, float x0, float top, float p, int adv, Color32 c)
        {
            for (int i = 0; i < line.Length; i++)
            {
                byte[] g = Glyph(line[i]);
                float gx = x0 + i * adv * p;
                for (int row = 0; row < GH; row++)
                {
                    byte bits = g[row];
                    int col = 0;
                    while (col < GW)
                    {
                        if ((bits & (1 << (GW - 1 - col))) == 0) { col++; continue; }
                        int start = col;
                        while (col < GW && (bits & (1 << (GW - 1 - col))) != 0) col++;
                        AddQuad(vh, gx + start * p, top - (row + 1) * p, gx + col * p, top - row * p, c);
                    }
                }
            }
        }

        static void AddQuad(VertexHelper vh, float x0, float y0, float x1, float y1, Color32 c)
        {
            int i = vh.currentVertCount;
            vh.AddVert(new Vector3(x0, y0), c, Vector2.zero);
            vh.AddVert(new Vector3(x0, y1), c, Vector2.zero);
            vh.AddVert(new Vector3(x1, y1), c, Vector2.zero);
            vh.AddVert(new Vector3(x1, y0), c, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i + 2, i + 3, i);
        }

        // -------------------------------------------------------------- layout

        public void CalculateLayoutInputHorizontal() { }
        public void CalculateLayoutInputVertical() { }
        public float minWidth => preferredWidth;
        public float minHeight => preferredHeight;
        public float flexibleWidth => -1;
        public float flexibleHeight => -1;
        public int layoutPriority => 0;
        public float maxWidth => -1;
        public float maxHeight => -1;

        public float preferredWidth
        {
            get
            {
                if (string.IsNullOrEmpty(m_Text)) return 0;
                int max = 0;
                foreach (var l in m_Text.Split('\n')) max = Mathf.Max(max, l.Length);
                return (max * (GW + letterSpacing) - letterSpacing + (dropShadow ? 1 : 0)) * pixelSize;
            }
        }

        public float preferredHeight
        {
            get
            {
                if (string.IsNullOrEmpty(m_Text)) return 0;
                int n = m_Text.Split('\n').Length;
                return (n * (GH + lineSpacing) - lineSpacing + (dropShadow ? 1 : 0)) * pixelSize;
            }
        }

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            SetLayoutDirty();
        }
#endif

        // --------------------------------------------------------------- glyphs

        static byte[] Glyph(char c)
        {
            if (s_Glyphs == null) BuildGlyphs();
            if (c == '\t') c = ' ';
            if (s_Glyphs.TryGetValue(c, out var g)) return g;
            char up = char.ToUpperInvariant(c);
            if (s_Glyphs.TryGetValue(up, out g)) return g;
            // Accented letters (ü, ğ, ş...) fall back to their base letter.
            string d = up.ToString().Normalize(NormalizationForm.FormD);
            if (d.Length > 0 && s_Glyphs.TryGetValue(d[0], out g)) return g;
            return s_Glyphs['?'];
        }

        static void BuildGlyphs()
        {
            s_Glyphs = new Dictionary<char, byte[]>();
            for (int i = 0; i < k_Font.Length; i += 2)
            {
                string[] rows = k_Font[i + 1].Split(' ');
                var bytes = new byte[GH];
                for (int r = 0; r < GH; r++)
                    for (int col = 0; col < GW; col++)
                        if (rows[r][col] == '#') bytes[r] |= (byte)(1 << (GW - 1 - col));
                foreach (char ch in k_Font[i]) s_Glyphs[ch] = bytes;
            }
        }

        // Each pair: the characters that share a glyph, then 7 rows of 5 pixels.
        static readonly string[] k_Font =
        {
            "A", ".###. #...# #...# ##### #...# #...# #...#",
            "B", "####. #...# #...# ####. #...# #...# ####.",
            "C", ".###. #...# #.... #.... #.... #...# .###.",
            "D", "####. #...# #...# #...# #...# #...# ####.",
            "E", "##### #.... #.... ####. #.... #.... #####",
            "F", "##### #.... #.... ####. #.... #.... #....",
            "G", ".###. #...# #.... #.### #...# #...# .####",
            "H", "#...# #...# #...# ##### #...# #...# #...#",
            "I", ".###. ..#.. ..#.. ..#.. ..#.. ..#.. .###.",
            "J", "..### ...#. ...#. ...#. ...#. #..#. .##..",
            "K", "#...# #..#. #.#.. ##... #.#.. #..#. #...#",
            "L", "#.... #.... #.... #.... #.... #.... #####",
            "M", "#...# ##.## #.#.# #.#.# #...# #...# #...#",
            "N", "#...# #...# ##..# #.#.# #..## #...# #...#",
            "O", ".###. #...# #...# #...# #...# #...# .###.",
            "P", "####. #...# #...# ####. #.... #.... #....",
            "Q", ".###. #...# #...# #...# #.#.# #..#. .##.#",
            "R", "####. #...# #...# ####. #.#.. #..#. #...#",
            "S", ".#### #.... #.... .###. ....# ....# ####.",
            "T", "##### ..#.. ..#.. ..#.. ..#.. ..#.. ..#..",
            "U", "#...# #...# #...# #...# #...# #...# .###.",
            "V", "#...# #...# #...# #...# #...# .#.#. ..#..",
            "W", "#...# #...# #...# #.#.# #.#.# #.#.# .#.#.",
            "X", "#...# #...# .#.#. ..#.. .#.#. #...# #...#",
            "Y", "#...# #...# .#.#. ..#.. ..#.. ..#.. ..#..",
            "Z", "##### ....# ...#. ..#.. .#... #.... #####",
            "0", ".###. #...# #..## #.#.# ##..# #...# .###.",
            "1", "..#.. .##.. ..#.. ..#.. ..#.. ..#.. .###.",
            "2", ".###. #...# ....# ...#. ..#.. .#... #####",
            "3", "####. ....# ....# .###. ....# ....# ####.",
            "4", "...#. ..##. .#.#. #..#. ##### ...#. ...#.",
            "5", "##### #.... ####. ....# ....# #...# .###.",
            "6", "..##. .#... #.... ####. #...# #...# .###.",
            "7", "##### ....# ...#. ..#.. .#... .#... .#...",
            "8", ".###. #...# #...# .###. #...# #...# .###.",
            "9", ".###. #...# #...# .#### ....# ...#. .##..",
            " ", "..... ..... ..... ..... ..... ..... .....",
            "!", "..#.. ..#.. ..#.. ..#.. ..#.. ..... ..#..",
            "?", ".###. #...# ....# ...#. ..#.. ..... ..#..",
            ".", "..... ..... ..... ..... ..... .##.. .##..",
            ",", "..... ..... ..... ..... .##.. ..#.. .#...",
            ":", "..... .##.. .##.. ..... .##.. .##.. .....",
            ";", "..... .##.. .##.. ..... .##.. ..#.. .#...",
            "-–—", "..... ..... ..... ##### ..... ..... .....",
            "_", "..... ..... ..... ..... ..... ..... #####",
            "+", "..... ..#.. ..#.. ##### ..#.. ..#.. .....",
            "=", "..... ..... ##### ..... ##### ..... .....",
            "/", "....# ....# ...#. ..#.. .#... #.... #....",
            "'’", "..#.. ..#.. .#... ..... ..... ..... .....",
            "\"", ".#.#. .#.#. ..... ..... ..... ..... .....",
            "(", "...#. ..#.. .#... .#... .#... ..#.. ...#.",
            ")", ".#... ..#.. ...#. ...#. ...#. ..#.. .#...",
            "[", ".###. .#... .#... .#... .#... .#... .###.",
            "]", ".###. ...#. ...#. ...#. ...#. ...#. .###.",
            "<", "...#. ..#.. .#... #.... .#... ..#.. ...#.",
            ">", ".#... ..#.. ...#. ....# ...#. ..#.. .#...",
            "&", ".##.. #..#. #.#.. .#... #.#.# #..#. .##.#",
            "@", ".###. #...# #.### #.#.# #.### #.... .###.",
            "#", ".#.#. .#.#. ##### .#.#. ##### .#.#. .#.#.",
            "%", "##..# ##..# ...#. ..#.. .#... #..## #..##",
            "*", "..... ..#.. #.#.# .###. #.#.# ..#.. .....",
            "|", "..#.. ..#.. ..#.. ..#.. ..#.. ..#.. ..#..",
            "·•", "..... ..... .##.. .##.. ..... ..... .....",
            "→", "..... ..#.. ...#. ##### ...#. ..#.. .....",
            "←", "..... ..#.. .#... ##### .#... ..#.. .....",
        };
    }
}
