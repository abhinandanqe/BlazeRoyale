using System.Collections.Generic;
using UnityEngine;

namespace BlazeRoyale
{
    public static class BRMaterials
    {
        private static Shader _neonShader;
        private static Shader _particleShader;
        private static readonly Dictionary<string, Material> _cache = new Dictionary<string, Material>();

        public static Shader GetLitShader()
        {
            if (_neonShader != null) return _neonShader;
            _neonShader = Shader.Find("AGY/NeonLit");
            if (_neonShader == null)
                _neonShader = Resources.Load<Shader>("NeonLit");
            if (_neonShader == null)
                _neonShader = Shader.Find("Standard");
            return _neonShader;
        }

        public static Shader GetTransparentShader()
        {
            if (_particleShader != null) return _particleShader;
            _particleShader = Shader.Find("Sprites/Default");
            if (_particleShader == null)
                _particleShader = Shader.Find("Unlit/Transparent");
            if (_particleShader == null)
                _particleShader = GetLitShader();
            return _particleShader;
        }

        public static Material MakeLit(string key, Color baseColor, Color emissionColor, float gridIntensity = 0f)
        {
            if (_cache.TryGetValue(key, out Material cached) && cached != null)
                return cached;

            Material mat = new Material(GetLitShader());
            mat.SetColor("_BaseColor", baseColor);
            mat.SetColor("_Color", baseColor);
            mat.SetColor("_EmissionColor", emissionColor);
            mat.SetFloat("_GridIntensity", gridIntensity);
            _cache[key] = mat;
            return mat;
        }

        public static Material MakeTransparent(string key, Color tint)
        {
            if (_cache.TryGetValue(key, out Material cached) && cached != null)
                return cached;

            Material mat = new Material(GetTransparentShader());
            mat.color = tint;
            _cache[key] = mat;
            return mat;
        }

        public static void ApplyRendererColor(Renderer r, Color baseColor, Color emissionColor, float grid = 0f, string cacheKey = null)
        {
            if (r == null) return;
            if (!string.IsNullOrEmpty(cacheKey))
            {
                r.sharedMaterial = MakeLit(cacheKey, baseColor, emissionColor, grid);
                return;
            }
            Material mat = new Material(GetLitShader());
            mat.SetColor("_BaseColor", baseColor);
            mat.SetColor("_Color", baseColor);
            mat.SetColor("_EmissionColor", emissionColor);
            mat.SetFloat("_GridIntensity", grid);
            r.material = mat;
        }

        public static Sprite CreateCircleSprite(int size = 64)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float half = (size - 1) * 0.5f;
            float rSq = half * half;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float distSq = dx * dx + dy * dy;
                    float alpha = Mathf.Clamp01((half - Mathf.Sqrt(distSq)) * 1.5f);
                    tex.SetPixel(x, y, distSq <= rSq ? new Color(1f, 1f, 1f, alpha) : Color.clear);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        public static Sprite CreateRingSprite(int size = 96, float thickness = 0.08f)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float edge = Mathf.Abs(d - (1f - thickness));
                    float a = Mathf.Clamp01(1f - edge / thickness);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }
    }
}