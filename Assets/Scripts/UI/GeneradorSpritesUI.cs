using UnityEngine;

namespace Iris.UI
{
    /// <summary>
    /// Generador procedural de texturas sci-fi/neón 9-slice para menús y HUD profesionales.
    /// </summary>
    public static class GeneradorSpritesUI
    {
        public static Texture2D CrearTexturaPanelNeon(int size = 256, int chamfer = 22, int borde = 3)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = DistanciaOctagonal(x, y, size, size, chamfer);
                    if (d > 0f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float distBorde = -d;
                    if (distBorde <= borde)
                    {
                        float alpha = Mathf.Clamp01(1f - Mathf.Abs(distBorde - borde * 0.5f) / (borde * 0.65f));
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Max(0.75f, alpha)));
                    }
                    else
                    {
                        float gradY = (float)y / size;
                        float glow = Mathf.Exp(-distBorde * 0.08f) * 0.22f;
                        float baseAlpha = Mathf.Lerp(0.84f, 0.94f, gradY);
                        tex.SetPixel(x, y, new Color(0.18f + glow, 0.22f + glow, 0.34f + glow, baseAlpha));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        public static Texture2D CrearTexturaBotonNeon(int w = 256, int h = 96, int chamfer = 14, int borde = 3)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float d = DistanciaOctagonal(x, y, w, h, chamfer);
                    if (d > 0f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float distBorde = -d;
                    if (distBorde <= borde)
                    {
                        tex.SetPixel(x, y, Color.white);
                    }
                    else
                    {
                        float gradY = (float)y / h;
                        float glow = Mathf.Exp(-distBorde * 0.10f) * 0.35f;
                        float lum = Mathf.Lerp(0.24f, 0.42f, gradY) + glow;
                        tex.SetPixel(x, y, new Color(lum, lum, lum, 0.92f));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        public static Texture2D CrearTexturaInputNeon(int w = 256, int h = 64)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float d = DistanciaOctagonal(x, y, w, h, 8);
                    if (d > 0f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float distBorde = -d;
                    bool lineaInferior = y <= 3 && x > 6 && x < w - 6;
                    if (lineaInferior)
                        tex.SetPixel(x, y, new Color(0.95f, 0.98f, 1f, 0.95f));
                    else if (distBorde <= 2f)
                        tex.SetPixel(x, y, new Color(0.65f, 0.78f, 0.95f, 0.55f));
                    else
                        tex.SetPixel(x, y, new Color(0.12f, 0.14f, 0.24f, 0.92f));
                }
            }
            tex.Apply();
            return tex;
        }

        public static Texture2D CrearTexturaBarraNeon(int w = 128, int h = 32)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            float r = h * 0.5f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x - w * 0.5f) - (w * 0.5f - r));
                    float dy = y - h * 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) - r + 1f;
                    if (d > 0f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else
                    {
                        float brillo = Mathf.Lerp(0.75f, 1.0f, (float)y / h);
                        tex.SetPixel(x, y, new Color(brillo, brillo, brillo, 1f));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        public static Texture2D CrearTexturaLineaDivisora(int w = 256, int h = 8)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float fy = 1f - Mathf.Abs((y / (float)(h - 1)) * 2f - 1f);
                for (int x = 0; x < w; x++)
                {
                    float fx = 1f - Mathf.Abs((x / (float)(w - 1)) * 2f - 1f);
                    float alpha = Mathf.Pow(fx, 1.4f) * Mathf.Pow(fy, 1.2f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return tex;
        }

        private static float DistanciaOctagonal(float x, float y, float w, float h, float chamfer)
        {
            float cx = Mathf.Abs(x - (w - 1f) * 0.5f) - (w * 0.5f - 1f);
            float cy = Mathf.Abs(y - (h - 1f) * 0.5f) - (h * 0.5f - 1f);
            float box = Mathf.Max(cx, cy);
            float diag = (cx + cy + chamfer) * 0.70710678f;
            return Mathf.Max(box, diag);
        }
    }
}
