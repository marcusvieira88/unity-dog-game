using System.IO;
using PawfectPark.Art;
using PawfectPark.Data;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace PawfectPark.EditorTools
{
    /// <summary>
    /// Draws the app icon from the game's own dog art (a big and a small friend in the park) and sets it as the
    /// default player icon, so the built app shows it in the Dock and Finder.
    /// <c>Tools &gt; Pawfect Park &gt; Rebuild App Icon</c> regenerates it after an art change.
    /// </summary>
    public static class AppIconBuilder
    {
        public const string IconPath = "Assets/_Game/Art/AppIcon.png";
        const int Size = 1024;
        // macOS icon grid: an 824 px rounded square centred on a 1024 px canvas.
        const float Inset = 100f, CornerRadius = 185f;

        [MenuItem("Tools/Pawfect Park/Rebuild App Icon")]
        public static void Build()
        {
            var icon = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            var pixels = Background();
            // The big friend stands behind, the small one in front: the park mixes sizes.
            Stamp(pixels, "Golden Retriever", centerX: 470, groundY: 310, height: 450);
            Stamp(pixels, "Pembroke Welsh Corgi", centerX: 650, groundY: 222, height: 290);
            icon.SetPixels(pixels);
            icon.Apply();

            Directory.CreateDirectory(Path.GetDirectoryName(IconPath));
            File.WriteAllBytes(IconPath, icon.EncodeToPNG());
            Object.DestroyImmediate(icon);
            AssetDatabase.ImportAsset(IconPath, ImportAssetOptions.ForceUpdate);

            var importer = (TextureImporter)AssetImporter.GetAtPath(IconPath);
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = Size;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();

            var asset = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { asset }, IconKind.Any);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Pawfect Park] App icon written to {IconPath} and set as the default icon");
        }

        static Color[] Background()
        {
            var sky = Util.ColorUtil.Hex("#7CC8F2");
            var skyLow = Util.ColorUtil.Hex("#BFE6FA");
            var grass = Util.ColorUtil.Hex("#7ACB5C");
            var grassDark = Util.ColorUtil.Hex("#5DB247");
            var sun = Util.ColorUtil.Hex("#FFD45C");
            var px = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float coverage = RoundedSquareCoverage(x + 0.5f, y + 0.5f);
                if (coverage <= 0f) { px[y * Size + x] = Color.clear; continue; }

                float t = Mathf.InverseLerp(Size - Inset, Inset, y);
                var c = Color.Lerp(sky, skyLow, t);
                // sun with a soft halo, top right
                float ds = Vector2.Distance(new Vector2(x, y), new Vector2(760, 770));
                c = Color.Lerp(c, new Color(1f, 0.98f, 0.9f), Mathf.Clamp01(1f - (ds - 90f) / 70f) * 0.6f);
                c = Color.Lerp(c, sun, Mathf.Clamp01(91f - ds));
                // rolling hill
                float hill = 410f + 36f * Mathf.Sin(x * 0.0062f + 0.6f);
                if (y < hill)
                    c = Color.Lerp(grass, grassDark, Mathf.InverseLerp(hill, Inset, y));
                c.a = coverage;
                px[y * Size + x] = c;
            }
            return px;
        }

        static float RoundedSquareCoverage(float x, float y)
        {
            float half = (Size - 2 * Inset) / 2f, c = Size / 2f;
            float qx = Mathf.Abs(x - c) - (half - CornerRadius);
            float qy = Mathf.Abs(y - c) - (half - CornerRadius);
            float outside = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - CornerRadius;
            return Mathf.Clamp01(0.5f - outside);
        }

        /// <summary>Renders a breed with a transparent background and alpha-blends it onto the icon.</summary>
        static void Stamp(Color[] dst, string breedName, int centerX, int groundY, int height)
        {
            BreedDefinition breed = null;
            foreach (var b in BreedCatalog.All) if (b.Name == breedName) breed = b;
            if (breed == null) throw new System.ArgumentException("Unknown breed " + breedName);

            var holder = new GameObject("IconSubject");
            holder.transform.position = new Vector3(5000f, 5000f, 0f);
            var camGo = new GameObject("IconCamera");
            var rt = new RenderTexture(Size, Size, 16, RenderTextureFormat.ARGB32);
            try
            {
                var rig = DogArtBuilder.Build(holder.transform, breed.Visual, breed.Index);
                rig.Tongue.gameObject.SetActive(true);
                rig.Shadow.gameObject.SetActive(true);
                var bounds = rig.LocalBounds;

                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.clear;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 50f;
                cam.enabled = false;
                // The dog's height fills `height` pixels; its ground point lands on (centerX, groundY).
                float unitsPerPixel = bounds.height / height;
                cam.orthographicSize = Size * unitsPerPixel / 2f;
                var ground = holder.transform.position;
                cam.transform.position = ground + new Vector3(
                    bounds.center.x - (centerX - Size / 2f) * unitsPerPixel,
                    -(groundY - Size / 2f) * unitsPerPixel,
                    -10f);
                cam.targetTexture = rt;
                cam.Render();

                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
                tex.Apply();
                RenderTexture.active = prev;
                cam.targetTexture = null;

                var src = tex.GetPixels();
                for (int i = 0; i < dst.Length; i++)
                {
                    float a = src[i].a;
                    if (a <= 0f || dst[i].a <= 0f) continue;
                    var keep = dst[i].a;
                    dst[i] = Color.Lerp(dst[i], src[i], a);
                    dst[i].a = keep; // stay inside the rounded square
                }
                Object.DestroyImmediate(tex);
            }
            finally
            {
                rt.Release();
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(camGo);
                Object.DestroyImmediate(holder);
            }
        }
    }
}
