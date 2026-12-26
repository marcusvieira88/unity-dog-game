using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;

namespace PawfectPark.EditorTools
{
    /// <summary>
    /// The default UI font has no ★ ☆ ✓ glyphs. This draws them in code into a small TextMesh Pro sprite asset and
    /// makes it the default sprite asset, so any text that contains them (skill stars, "Done ✓") renders them inline.
    /// <c>Tools &gt; Pawfect Park &gt; Rebuild Symbol Sprites</c> regenerates it.
    /// </summary>
    public static class SymbolSpriteBuilder
    {
        public const string Folder = "Assets/_Game/Art/Symbols";
        public const string TexturePath = Folder + "/Symbols.png";
        public const string AssetPath = Folder + "/Symbols.asset";
        const string SettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        const int Cell = 128;

        static readonly Color Gold = new Color(1f, 0.74f, 0.16f);
        static readonly Color Empty = new Color(0.86f, 0.8f, 0.72f);
        static readonly Color Check = new Color(0.3f, 0.75f, 0.42f);

        [MenuItem("Tools/Pawfect Park/Rebuild Symbol Sprites")]
        public static void Build()
        {
            var symbols = new (uint unicode, string name, System.Func<float, float, float> coverage, Color color)[]
            {
                (0x2605, "star", Star, Gold),            // ★
                (0x2606, "star_empty", Star, Empty),     // ☆ (drawn filled in a pale colour: reads better at small sizes)
                (0x2713, "check", CheckMark, Check),     // ✓
            };

            int width = Cell * symbols.Length;
            var tex = new Texture2D(width, Cell, TextureFormat.RGBA32, false);
            var px = new Color[width * Cell];
            for (int s = 0; s < symbols.Length; s++)
                for (int y = 0; y < Cell; y++)
                    for (int x = 0; x < Cell; x++)
                    {
                        // 4x4 supersampling for smooth edges
                        float cov = 0f;
                        for (int sy = 0; sy < 4; sy++)
                            for (int sx = 0; sx < 4; sx++)
                            {
                                float u = (x + (sx + 0.5f) / 4f) / Cell * 2f - 1f;
                                float v = (y + (sy + 0.5f) / 4f) / Cell * 2f - 1f;
                                cov += symbols[s].coverage(u, v);
                            }
                        var c = symbols[s].color;
                        c.a = cov / 16f;
                        px[y * width + s * Cell + x] = c;
                    }
            tex.SetPixels(px);
            tex.Apply();
            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(TexturePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(TexturePath, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(TexturePath);
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            var sheet = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);

            var asset = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(AssetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
                AssetDatabase.CreateAsset(asset, AssetPath);
            }
            asset.spriteSheet = sheet;
            if (asset.material == null)
            {
                asset.material = new Material(Shader.Find("TextMeshPro/Sprite")) { name = "Symbols Material" };
                AssetDatabase.AddObjectToAsset(asset.material, asset);
            }
            asset.material.SetTexture(ShaderUtilities.ID_MainTex, sheet);

            asset.spriteGlyphTable.Clear();
            asset.spriteCharacterTable.Clear();
            for (int s = 0; s < symbols.Length; s++)
            {
                var metrics = new GlyphMetrics(Cell, Cell, 4f, Cell * 0.84f, Cell + 8f);
                var glyph = new TMP_SpriteGlyph((uint)s, metrics, new GlyphRect(s * Cell, 0, Cell, Cell), 1f, 0);
                asset.spriteGlyphTable.Add(glyph);
                var character = new TMP_SpriteCharacter(symbols[s].unicode, glyph) { name = symbols[s].name, scale = 1f };
                asset.spriteCharacterTable.Add(character);
            }

            // keep the emoji set as a fallback so nothing that worked before stops working
            var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(SettingsPath);
            var so = new SerializedObject(settings);
            var defaultProp = so.FindProperty("m_defaultSpriteAsset");
            var previous = defaultProp.objectReferenceValue as TMP_SpriteAsset;
            asset.fallbackSpriteAssets ??= new List<TMP_SpriteAsset>();
            if (previous != null && previous != asset && !asset.fallbackSpriteAssets.Contains(previous))
                asset.fallbackSpriteAssets.Add(previous);
            asset.UpdateLookupTables();
            EditorUtility.SetDirty(asset);

            defaultProp.objectReferenceValue = asset;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SymbolSpriteBuilder] Wrote {AssetPath} and set it as the default sprite asset.");
        }

        /// <summary>Five-pointed star coverage at (u, v) in [-1, 1].</summary>
        static float Star(float u, float v)
        {
            v += 0.06f; // optical centre
            float r = Mathf.Sqrt(u * u + v * v);
            float a = Mathf.Atan2(u, v);                      // 0 at the top point
            float sector = Mathf.PI * 2f / 5f;
            float t = Mathf.Abs(Mathf.Repeat(a + sector / 2f, sector) - sector / 2f) / (sector / 2f); // 0 at a point, 1 between
            const float outer = 0.95f, inner = 0.42f;
            // straight edges between outer and inner points: the radius limit along this angle
            float ax = 0f, ay = outer;
            float half = sector / 2f;
            float bx = Mathf.Sin(half) * inner, by = Mathf.Cos(half) * inner;
            float ang = t * half;
            float dx = Mathf.Sin(ang), dy = Mathf.Cos(ang);
            // intersect ray (dx, dy) with segment a-b
            float ex = bx - ax, ey = by - ay;
            float denom = dx * ey - dy * ex;
            float limit = Mathf.Abs(denom) < 1e-5f ? outer : (ax * ey - ay * ex) / denom;
            return r <= limit ? 1f : 0f;
        }

        static float CheckMark(float u, float v)
        {
            float d1 = SegmentDistance(u, v, -0.7f, 0.05f, -0.22f, -0.5f);
            float d2 = SegmentDistance(u, v, -0.22f, -0.5f, 0.75f, 0.62f);
            return Mathf.Min(d1, d2) <= 0.15f ? 1f : 0f;
        }

        static float SegmentDistance(float px, float py, float ax, float ay, float bx, float by)
        {
            float abx = bx - ax, aby = by - ay;
            float t = Mathf.Clamp01(((px - ax) * abx + (py - ay) * aby) / (abx * abx + aby * aby));
            float cx = ax + abx * t - px, cy = ay + aby * t - py;
            return Mathf.Sqrt(cx * cx + cy * cy);
        }
    }
}
