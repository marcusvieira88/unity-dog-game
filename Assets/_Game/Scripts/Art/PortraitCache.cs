using System.Collections.Generic;
using PawfectPark.Data;
using UnityEngine;

namespace PawfectPark.Art
{
    /// <summary>
    /// Renders each breed once into a texture so the UI (collection, popups) can show it.
    /// Uses a hidden camera far away from the park.
    /// </summary>
    public sealed class PortraitCache : MonoBehaviour
    {
        const int Size = 256;
        static readonly Vector3 StudioPos = new Vector3(1000f, 1000f, 0f);
        readonly Dictionary<int, Sprite> sprites = new Dictionary<int, Sprite>();
        Camera studioCam;
        RenderTexture rt;

        public Sprite Get(int breedIndex)
        {
            if (sprites.TryGetValue(breedIndex, out var s)) return s;
            s = Render(BreedCatalog.Get(breedIndex));
            sprites[breedIndex] = s;
            return s;
        }

        public void RenderAll()
        {
            foreach (var b in BreedCatalog.All) Get(b.Index);
        }

        Sprite Render(BreedDefinition breed)
        {
            EnsureStudio();
            var holder = new GameObject("PortraitSubject");
            holder.transform.position = StudioPos;
            var rig = DogArtBuilder.Build(holder.transform, breed.Visual, breed.Index);
            rig.Tongue.gameObject.SetActive(true);
            rig.Shadow.gameObject.SetActive(false);

            // frame the dog (canonical units, no scale applied so every portrait fills the frame)
            var b = rig.LocalBounds;
            float half = Mathf.Max(b.height, b.width) * 0.56f;
            studioCam.orthographicSize = half;
            studioCam.transform.position = StudioPos + new Vector3(b.center.x, b.center.y, -10f);

            studioCam.targetTexture = rt;
            studioCam.Render();

            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { name = "Portrait_" + breed.Name };
            tex.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            tex.Apply(false, true);
            RenderTexture.active = prev;

            holder.SetActive(false);
            Destroy(holder);
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
        }

        void EnsureStudio()
        {
            if (studioCam != null) return;
            rt = new RenderTexture(Size, Size, 16, RenderTextureFormat.ARGB32) { name = "PortraitRT", antiAliasing = 4 };
            var go = new GameObject("PortraitCamera");
            go.transform.SetParent(transform, false);
            studioCam = go.AddComponent<Camera>();
            studioCam.orthographic = true;
            studioCam.clearFlags = CameraClearFlags.SolidColor;
            studioCam.backgroundColor = new Color(0, 0, 0, 0);
            studioCam.enabled = false;
            studioCam.nearClipPlane = 0.1f;
            studioCam.farClipPlane = 50f;
        }

        void OnDestroy()
        {
            if (rt != null) rt.Release();
        }
    }
}
