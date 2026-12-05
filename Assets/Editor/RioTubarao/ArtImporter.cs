using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace RioTubarao.EditorTools
{
    /// <summary>
    /// Import da arte a partir do manifest.json: PPU 16, Point, sem compressao, animacoes fatiadas,
    /// 9-slice e fontes por glifo.
    /// </summary>
    public static class ArtImporter
    {
        public const string Root = "Assets/Art/";

        [Serializable] class Entry { public string file; public string[] files; public string kind; public int width, height, frame_width, frame_height, frames; public float fps; public float[] pivot; public int[] border; }
        [Serializable] class Manifest { public Entry[] assets; }
        [Serializable] class Glyph { public int id, x, y, width, height, xadvance; }
        [Serializable] class FontJson { public int line_height; public Glyph[] chars; }

        public static string ConfigureAll()
        {
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(Root + "manifest.json"));
            var byFile = new Dictionary<string, Entry>();
            foreach (var e in manifest.assets)
            {
                if (!string.IsNullOrEmpty(e.file)) byFile[e.file] = e;
                if (e.files != null) foreach (var f in e.files) byFile[f] = e;
            }
            var pngs = Directory.GetFiles(Root, "*.png", SearchOption.AllDirectories)
                .Select(p => p.Replace('\\', '/')).ToList();
            int n = 0;
            foreach (var path in pngs)
            {
                var rel = path.Substring(Root.Length);
                byFile.TryGetValue(rel, out var entry);
                Configure(path, rel, entry);
                n++;
            }
            AssetDatabase.Refresh();
            return "arte configurada: " + n + " texturas";
        }

        static void Configure(string path, string rel, Entry e)
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp == null) return;
            imp.textureType = TextureImporterType.Sprite;
            imp.spritePixelsPerUnit = 16;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.alphaIsTransparency = true;
            imp.isReadable = false;
            imp.maxTextureSize = 2048;

            var st = new TextureImporterSettings();
            imp.ReadTextureSettings(st);
            st.spriteMeshType = SpriteMeshType.FullRect;
            st.spriteExtrude = 0;
            st.spriteGenerateFallbackPhysicsShape = false;

            int texW, texH;
            imp.GetSourceTextureWidthAndHeight(out texW, out texH);

            bool isFont = rel.StartsWith("fonts/");
            bool isAnim = e != null && e.kind == "animation";
            if (isFont || isAnim)
            {
                st.spriteMode = (int)SpriteImportMode.Multiple;
                imp.SetTextureSettings(st);
                imp.spriteImportMode = SpriteImportMode.Multiple;
                var rects = new List<SpriteRect>();
                string baseName = Path.GetFileNameWithoutExtension(path);
                if (isFont)
                {
                    var json = File.ReadAllText(Path.ChangeExtension(path, ".json"));
                    var font = JsonUtility.FromJson<FontJson>(json);
                    foreach (var g in font.chars)
                    {
                        if (g.width <= 0) continue;
                        rects.Add(new SpriteRect
                        {
                            name = "g" + g.id,
                            rect = new Rect(g.x, texH - g.y - g.height, g.width, g.height),
                            alignment = SpriteAlignment.TopLeft,
                            pivot = new Vector2(0, 1),
                        });
                    }
                }
                else
                {
                    var pv = e.pivot != null && e.pivot.Length == 2 ? new Vector2(e.pivot[0], e.pivot[1]) : new Vector2(0.5f, 0.5f);
                    for (int i = 0; i < e.frames; i++)
                        rects.Add(new SpriteRect
                        {
                            name = baseName + "_" + i,
                            rect = new Rect(i * e.frame_width, 0, e.frame_width, e.frame_height),
                            alignment = SpriteAlignment.Custom,
                            pivot = pv,
                        });
                }
                ApplyRects(imp, rects);
            }
            else
            {
                st.spriteMode = (int)SpriteImportMode.Single;
                if (e != null && e.pivot != null && e.pivot.Length == 2)
                {
                    st.spriteAlignment = (int)SpriteAlignment.Custom;
                    st.spritePivot = new Vector2(e.pivot[0], e.pivot[1]);
                }
                else
                {
                    st.spriteAlignment = (int)SpriteAlignment.Center;
                }
                if (e != null && e.border != null && e.border.Length == 4)
                    st.spriteBorder = new Vector4(e.border[0], e.border[1], e.border[2], e.border[3]);
                imp.SetTextureSettings(st);
                imp.spriteImportMode = SpriteImportMode.Single;
            }
            imp.SaveAndReimport();
        }

        static void ApplyRects(TextureImporter imp, List<SpriteRect> rects)
        {
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var dp = factory.GetSpriteEditorDataProviderFromObject(imp);
            dp.InitSpriteEditorDataProvider();
            // reaproveita os IDs existentes por nome, para nao quebrar referencias
            var old = dp.GetSpriteRects().ToDictionary(r => r.name, r => r.spriteID);
            foreach (var r in rects)
                r.spriteID = old.TryGetValue(r.name, out var id) ? id : GUID.Generate();
            dp.SetSpriteRects(rects.ToArray());
            var names = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (names != null)
                names.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList());
            dp.Apply();
        }
    }
}
