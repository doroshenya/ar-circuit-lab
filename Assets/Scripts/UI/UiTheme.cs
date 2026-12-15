using System.Collections.Generic;
using UnityEngine;

namespace ArCircuitLab.UI
{
    /// <summary>Цвета интерфейса: тёмная «лабораторная» тема с бирюзовым акцентом.</summary>
    public static class Theme
    {
        public static readonly Color BgTop = new Color32(8, 14, 30, 255);
        public static readonly Color BgBottom = new Color32(14, 46, 78, 255);
        public static readonly Color Card = new Color32(18, 28, 50, 238);
        public static readonly Color CardLight = new Color32(32, 47, 78, 255);
        public static readonly Color Field = new Color32(26, 38, 66, 255);
        public static readonly Color Glass = new Color32(8, 13, 26, 214);
        public static readonly Color Overlay = new Color32(0, 0, 0, 150);
        public static readonly Color Ink = new Color32(241, 245, 249, 255);
        public static readonly Color InkDim = new Color32(148, 163, 184, 255);
        public static readonly Color Accent = new Color32(20, 184, 166, 255);
        public static readonly Color Green = new Color32(22, 163, 74, 255);
        public static readonly Color Red = new Color32(239, 68, 68, 255);
        public static readonly Color Amber = new Color32(245, 158, 11, 255);
        public static readonly Color Idle = new Color(1f, 1f, 1f, 0.07f);
    }

    /// <summary>Плавное появление экрана.</summary>
    public sealed class UiFade : MonoBehaviour
    {
        private CanvasGroup group;
        private float t = 1f;
        private void OnEnable() { group = GetComponent<CanvasGroup>(); t = 0f; if (group != null) group.alpha = 0f; }
        private void Update()
        {
            if (group == null || t >= 1f) return;
            t += Time.unscaledDeltaTime / 0.2f;
            group.alpha = Mathf.Clamp01(t);
        }
    }

    /// <summary>Рисует спрайты в коде: скруглённые прямоугольники, градиент, сетку и значки схемных символов.</summary>
    public static class Gfx
    {
        private static readonly Dictionary<int, Sprite> rounded = new Dictionary<int, Sprite>();
        private static readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();
        private static Texture2D grid;

        // ---------- скруглённый прямоугольник (9-slice) ----------
        public static Sprite Rounded(int radius)
        {
            Sprite s;
            if (rounded.TryGetValue(radius, out s) && s != null) return s;
            int size = radius * 2 + 4;
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear;
            Color32[] px = new Color32[size * size];
            float half = size * 0.5f, inner = half - radius;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - half) - inner;
                    float dy = Mathf.Abs(y + 0.5f - half) - inner;
                    float ox = Mathf.Max(dx, 0f), oy = Mathf.Max(dy, 0f);
                    float d = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(dx, dy), 0f) - radius;
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(0.5f - d) * 255f);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            t.SetPixels32(px); t.Apply();
            float b = radius + 1;
            s = Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            rounded[radius] = s;
            return s;
        }

        // ---------- вертикальный градиент ----------
        public static Sprite Gradient(Color top, Color bottom)
        {
            const int h = 64;
            Texture2D t = new Texture2D(2, h, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear;
            Color[] px = new Color[2 * h];
            for (int y = 0; y < h; y++)
            {
                Color c = Color.Lerp(bottom, top, y / (float)(h - 1));
                px[y * 2] = c; px[y * 2 + 1] = c;
            }
            t.SetPixels(px); t.Apply();
            return Sprite.Create(t, new Rect(0, 0, 2, h), new Vector2(0.5f, 0.5f), 100f);
        }

        // ---------- сетка для виртуального стола ----------
        public static Texture2D Grid()
        {
            if (grid != null) return grid;
            const int n = 64;
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, true);
            t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Bilinear;
            Color baseC = new Color32(34, 50, 74, 255), line = new Color32(58, 82, 116, 255);
            Color[] px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    px[y * n + x] = (x < 2 || y < 2) ? line : baseC;
            t.SetPixels(px); t.Apply(true);
            grid = t;
            return t;
        }

        // ---------- значки ----------
        private const float Half = 5f;      // половина толщины линии (в клетках сетки 128×128)

        private sealed class Ib
        {
            public readonly List<float[]> P = new List<float[]>();
            public Ib S(float ax, float ay, float bx, float by) { P.Add(new float[] { 0f, ax, ay, bx, by }); return this; }
            public Ib R(float cx, float cy, float r) { P.Add(new float[] { 1f, cx, cy, r, 0f }); return this; }
            public Ib D(float cx, float cy, float r) { P.Add(new float[] { 2f, cx, cy, r, 0f }); return this; }
            public Ib Box(float x0, float y0, float x1, float y1) { return S(x0, y0, x1, y0).S(x1, y0, x1, y1).S(x1, y1, x0, y1).S(x0, y1, x0, y0); }
            public Ib Arc(float cx, float cy, float r, float a0, float a1, int n)
            {
                float px = cx + r * Mathf.Cos(a0 * Mathf.Deg2Rad), py = cy + r * Mathf.Sin(a0 * Mathf.Deg2Rad);
                for (int i = 1; i <= n; i++)
                {
                    float a = (a0 + (a1 - a0) * i / n) * Mathf.Deg2Rad;
                    float x = cx + r * Mathf.Cos(a), y = cy + r * Mathf.Sin(a);
                    S(px, py, x, y); px = x; py = y;
                }
                return this;
            }
        }

        public static Sprite Icon(string name)
        {
            Sprite s;
            if (icons.TryGetValue(name, out s) && s != null) return s;
            s = Render(Build(name));
            icons[name] = s;
            return s;
        }

        private static Ib Build(string name)
        {
            Ib b = new Ib();
            switch (name)
            {
                case "resistor": b.S(8, 64, 34, 64).S(94, 64, 120, 64).Box(34, 48, 94, 80); break;
                case "source": b.S(8, 64, 52, 64).S(80, 64, 120, 64).S(52, 30, 52, 98).S(80, 44, 80, 84); break;
                case "ammeter": b.R(64, 64, 38).S(4, 64, 26, 64).S(102, 64, 124, 64).S(64, 88, 48, 42).S(64, 88, 80, 42).S(53, 60, 75, 60); break;
                case "voltmeter": b.R(64, 64, 38).S(4, 64, 26, 64).S(102, 64, 124, 64).S(46, 88, 64, 40).S(82, 88, 64, 40); break;
                case "switch": b.S(8, 64, 34, 64).S(94, 64, 120, 64).D(34, 64, 6).D(94, 64, 6).S(34, 64, 84, 100); break;
                case "connect": b.D(26, 42, 6).D(102, 86, 6).S(26, 42, 64, 42).S(64, 42, 64, 86).S(64, 86, 102, 86); break;
                case "delete": b.S(36, 36, 92, 92).S(36, 92, 92, 36); break;
                case "edit": b.S(22, 46, 106, 46).D(46, 46, 6).S(22, 82, 106, 82).D(84, 82, 6); break;
                case "reset": b.Arc(64, 64, 34, 40, 320, 22).S(90, 42, 88, 20).S(90, 42, 69, 36); break;
                case "save": b.S(64, 100, 64, 52).S(64, 52, 46, 70).S(64, 52, 82, 70).S(28, 34, 100, 34).S(28, 34, 28, 54).S(100, 34, 100, 54); break;
                case "check": b.S(26, 66, 54, 38).S(54, 38, 102, 94); break;
                case "warn": b.S(64, 100, 64, 56).D(64, 34, 3); break;
                case "left": b.S(82, 22, 40, 64).S(40, 64, 82, 106); break;
                case "right": b.S(46, 22, 88, 64).S(88, 64, 46, 106); break;
                case "menu": b.S(26, 38, 102, 38).S(26, 64, 102, 64).S(26, 90, 102, 90); break;
                case "camera": b.Box(18, 34, 110, 86).R(64, 60, 18).S(44, 86, 52, 100).S(52, 100, 76, 100).S(76, 100, 84, 86); break;
                case "cube": b.Box(22, 22, 78, 78).Box(50, 50, 106, 106).S(22, 22, 50, 50).S(78, 22, 106, 50).S(22, 78, 50, 106).S(78, 78, 106, 106); break;
                case "history": b.R(64, 64, 44).S(64, 64, 64, 92).S(64, 64, 88, 64); break;
                default: b.R(64, 64, 30); break;
            }
            return b;
        }

        private static float SegDist(float px, float py, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay;
            float l = dx * dx + dy * dy;
            float t = l < 1e-6f ? 0f : Mathf.Clamp01(((px - ax) * dx + (py - ay) * dy) / l);
            float qx = ax + t * dx - px, qy = ay + t * dy - py;
            return Mathf.Sqrt(qx * qx + qy * qy);
        }

        private static Sprite Render(Ib b)
        {
            const int N = 96;
            const float scale = 128f / N;
            Color32[] px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float fx = (x + 0.5f) * scale, fy = (y + 0.5f) * scale;
                    float d = 1e9f;
                    for (int i = 0; i < b.P.Count; i++)
                    {
                        float[] q = b.P[i];
                        float v;
                        if (q[0] < 0.5f) v = SegDist(fx, fy, q[1], q[2], q[3], q[4]);
                        else
                        {
                            float cx = fx - q[1], cy = fy - q[2];
                            float dist = Mathf.Sqrt(cx * cx + cy * cy);
                            v = q[0] < 1.5f ? Mathf.Abs(dist - q[3]) : Mathf.Max(0f, dist - q[3]);
                        }
                        if (v < d) d = v;
                    }
                    float a = Mathf.Clamp01((Half - d) / scale + 0.5f);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            Texture2D t = new Texture2D(N, N, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear;
            t.SetPixels32(px); t.Apply();
            return Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
