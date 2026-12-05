using System.Collections.Generic;
using UnityEngine;

namespace RioTubarao
{
    public enum TextStyle { Plain, Shadow, Outline }
    public enum Align { Left, Center, Right }

    /// <summary>
    /// Texto com fonte bitmap, desenhado no grid de pixels (aparece tambem no editor).
    /// O transform marca o topo das maiusculas.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class PixelText : MonoBehaviour
    {
        [SerializeField, TextArea] string text = "TEXTO";
        public PixelFont font;
        public Color color = Color.white;
        public Color shadowColor = new Color(0.03f, 0.067f, 0.106f, 1f);
        public TextStyle style = TextStyle.Shadow;
        public Align align = Align.Left;
        public int sortingOrder = 1000;

        Mesh mesh;
        float alpha = 1f;
        bool dirty = true;
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<Color> cols = new List<Color>();
        readonly List<int> tris = new List<int>();

        public string Text => text;
        public int Width { get; private set; }

        static readonly Vector2Int[] OutlineDirs =
        {
            new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
            new Vector2Int(1, 1), new Vector2Int(-1, 1), new Vector2Int(1, -1), new Vector2Int(-1, -1)
        };

        public void Set(string s)
        {
            s = (s ?? "").ToUpperInvariant();
            if (s == text && !dirty) return;
            text = s;
            Rebuild();
        }

        public void SetColor(Color c)
        {
            if (c == color) return;
            color = c;
            Rebuild();
        }

        public void SetAlpha(float a)
        {
            if (Mathf.Approximately(a, alpha)) return;
            alpha = a;
            Rebuild();
        }

        void OnEnable() => Rebuild();
        void OnValidate() => dirty = true;

        void Update()
        {
            if (dirty) Rebuild();
        }

        void OnDestroy()
        {
            if (mesh == null) return;
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
        }

        public void Rebuild()
        {
            dirty = false;
            var mf = GetComponent<MeshFilter>();
            var mr = GetComponent<MeshRenderer>();
            if (mesh == null)
            {
                mesh = new Mesh { name = "PixelText", hideFlags = HideFlags.HideAndDontSave };
                mesh.MarkDynamic();
            }
            mf.hideFlags = HideFlags.HideInInspector;
            mf.sharedMesh = mesh;
            mr.sortingOrder = sortingOrder;
            mesh.Clear();
            if (font == null) return;
            if (mr.sharedMaterial != font.material) mr.sharedMaterial = font.material;

            string t = (text ?? "").ToUpperInvariant();
            Width = font.Measure(t);
            int x0 = align == Align.Left ? 0 : align == Align.Center ? -Mathf.FloorToInt(Width / 2f) : -Width;
            verts.Clear(); uvs.Clear(); cols.Clear(); tris.Clear();

            var sc = shadowColor; sc.a *= alpha;
            var mc = color; mc.a *= alpha;
            if (style == TextStyle.Shadow) Pass(t, x0, 0, 1, sc);
            else if (style == TextStyle.Outline)
                foreach (var d in OutlineDirs) Pass(t, x0, d.x, d.y, sc);
            Pass(t, x0, 0, 0, mc);

            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
        }

        void Pass(string t, int x0, int dx, int dy, Color c)
        {
            int cx = x0;
            foreach (var ch in t)
            {
                if (font.TryGet(ch, out var g))
                {
                    // y da tela cresce para baixo: o quad comeca accentSpace px acima do topo das maiusculas
                    float l = (cx + dx) / Px.PPU, r = (cx + dx + g.width) / Px.PPU;
                    float top = (font.accentSpace - dy) / Px.PPU, bottom = top - g.height / Px.PPU;
                    int i = verts.Count;
                    verts.Add(new Vector3(l, bottom)); verts.Add(new Vector3(l, top));
                    verts.Add(new Vector3(r, top)); verts.Add(new Vector3(r, bottom));
                    uvs.Add(new Vector2(g.uv.xMin, g.uv.yMin)); uvs.Add(new Vector2(g.uv.xMin, g.uv.yMax));
                    uvs.Add(new Vector2(g.uv.xMax, g.uv.yMax)); uvs.Add(new Vector2(g.uv.xMax, g.uv.yMin));
                    for (int k = 0; k < 4; k++) cols.Add(c);
                    tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                    tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
                }
                cx += font.Advance(ch);
            }
        }
    }
}
