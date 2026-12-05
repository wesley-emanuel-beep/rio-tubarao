using System.Collections.Generic;
using UnityEngine;

namespace RioTubarao
{
    /// <summary>Fonte bitmap: posicao e avanco de cada glifo no atlas. Os glifos sao brancos; a cor vem do texto.</summary>
    [CreateAssetMenu(menuName = "Rio Tubarão/Fonte em pixels", fileName = "Fonte")]
    public class PixelFont : ScriptableObject
    {
        public TextAsset data;
        public Material material;
        [Tooltip("Pixels acima do topo das maiusculas reservados para acentos.")]
        public int accentSpace = 3;
        public int fallbackAdvance = 4;

        public struct Glyph
        {
            public Rect uv;
            public int width, height, advance;
        }

        [System.Serializable] class GlyphJ { public int id, x, y, width, height, xadvance; }
        [System.Serializable] class FontJ { public GlyphJ[] chars; }

        Dictionary<int, Glyph> map;

        void OnValidate() => map = null;

        void Load()
        {
            map = new Dictionary<int, Glyph>();
            if (data == null || material == null || material.mainTexture == null) return;
            float tw = material.mainTexture.width, th = material.mainTexture.height;
            foreach (var g in JsonUtility.FromJson<FontJ>(data.text).chars)
            {
                map[g.id] = new Glyph
                {
                    uv = new Rect(g.x / tw, 1f - (g.y + g.height) / th, g.width / tw, g.height / th),
                    width = g.width,
                    height = g.height,
                    advance = g.xadvance,
                };
            }
        }

        public bool TryGet(char c, out Glyph g)
        {
            if (map == null) Load();
            return map.TryGetValue(c, out g);
        }

        public int Advance(char c) => TryGet(c, out var g) ? g.advance : fallbackAdvance;

        /// <summary>Largura em px (sem o espaco depois da ultima letra).</summary>
        public int Measure(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            int w = 0;
            foreach (var ch in s) w += Advance(ch);
            return w - 1;
        }
    }
}
