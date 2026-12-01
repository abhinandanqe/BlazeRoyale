using System.Collections.Generic;
using UnityEngine;

namespace BlazeRoyale
{
    public static class BRMaterials
    {
        private static Shader _realisticShader;
        private static Shader _neonShader;
        private static Shader _particleShader;
        private static readonly Dictionary<string, Material> _cache = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Texture2D> _texCache = new Dictionary<string, Texture2D>();

        public static Shader GetRealisticShader()
        {
            if (_realisticShader != null) return _realisticShader;
            _realisticShader = Shader.Find("AGY/RealisticLit");
            if (_realisticShader == null)
                _realisticShader = Resources.Load<Shader>("RealisticLit");
            if (_realisticShader == null)
                _realisticShader = GetLitShader();
            return _realisticShader;
        }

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

        public static Texture2D GetProceduralTexture(string kind, Color a, Color b, float scale = 12f, int size = 128)
        {
            string key = $"{kind}_{ColorUtility.ToHtmlStringRGB(a)}_{ColorUtility.ToHtmlStringRGB(b)}";
            if (_texCache.TryGetValue(key, out Texture2D cached) && cached != null)
                return cached;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;
                    float n = Mathf.PerlinNoise(u * scale + 3.1f, v * scale + 7.4f);
                    float fine = Mathf.PerlinNoise(u * scale * 3.5f + 12f, v * scale * 3.5f + 5f);

                    float t = n * 0.65f + fine * 0.35f;
                    if (kind == "asphalt")
                    {
                        float stripe = (Mathf.Abs(u - 0.5f) < 0.045f && (v * 4f) % 1f < 0.55f) ? 1f : 0f;
                        Color roadCol = Color.Lerp(a, b, fine);
                        tex.SetPixel(x, y, Color.Lerp(roadCol, new Color(0.92f, 0.85f, 0.45f), stripe * 0.85f));
                    }
                    else if (kind == "brick")
                    {
                        float row = Mathf.Floor(v * 8f);
                        float bx = (u * 4f + (row % 2f) * 0.5f) % 1f;
                        float by = (v * 8f) % 1f;
                        bool mortar = bx < 0.06f || by < 0.1f;
                        tex.SetPixel(x, y, mortar ? b * 0.7f : Color.Lerp(a, b, t * 0.6f));
                    }
                    else if (kind == "wood")
                    {
                        float grain = Mathf.Sin((u * 18f + n * 2.5f) * Mathf.PI) * 0.5f + 0.5f;
                        bool border = u < 0.07f || u > 0.93f || v < 0.07f || v > 0.93f;
                        Color c = Color.Lerp(a, b, grain * 0.55f + fine * 0.25f);
                        if (border) c *= 0.72f;
                        tex.SetPixel(x, y, c);
                    }
                    else if (kind == "camo")
                    {
                        float blob = Mathf.PerlinNoise(u * 5.5f + 1f, v * 5.5f + 9f);
                        Color c = blob > 0.58f ? b : (blob < 0.36f ? a * 0.65f : a);
                        tex.SetPixel(x, y, Color.Lerp(c, c * 1.15f, fine * 0.3f));
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.Lerp(a, b, t));
                    }
                }
            }

            tex.Apply();
            _texCache[key] = tex;
            return tex;
        }

        public static Material MakeRealistic(string key, Color tint, Texture2D tex = null, float smoothness = 0.28f, float tileX = 1f, float tileY = 1f, float vertexColorMix = 0f, Color? emission = null)
        {
            if (_cache.TryGetValue(key, out Material cached) && cached != null)
                return cached;

            Material mat = new Material(GetRealisticShader());
            mat.SetColor("_Color", tint);
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_VertexColorMix", vertexColorMix);
            mat.SetColor("_EmissionColor", emission ?? Color.black);
            if (tex != null)
            {
                mat.SetTexture("_MainTex", tex);
                mat.mainTextureScale = new Vector2(tileX, tileY);
            }
            _cache[key] = mat;
            return mat;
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
                r.sharedMaterial = MakeRealistic(cacheKey, baseColor, null, 0.3f, 1f, 1f, 0f, emissionColor);
                return;
            }
            Material mat = new Material(GetRealisticShader());
            mat.SetColor("_Color", baseColor);
            mat.SetColor("_BaseColor", baseColor);
            mat.SetColor("_EmissionColor", emissionColor);
            mat.SetFloat("_Smoothness", 0.35f);
            r.material = mat;
        }

        public static void ApplyTextured(Renderer r, string cacheKey, Color tint, Texture2D tex, float smoothness = 0.25f, float tileX = 1f, float tileY = 1f)
        {
            if (r == null) return;
            r.sharedMaterial = MakeRealistic(cacheKey, tint, tex, smoothness, tileX, tileY);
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