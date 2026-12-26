using UnityEngine;

/// 빛이 왼쪽 위에서 비치는 단계별 명암으로 도형을 찍는 작은 도트 캔버스. 원점은 왼쪽 아래.
public class PixelCanvas
{
    public readonly int W, H;
    readonly Color[] px;
    int offset, clip, origin; // 여러 장을 가로로 늘어놓을 때 현재 장의 위치

    public PixelCanvas(int w, int h)
    {
        W = w; H = h; clip = w;
        px = new Color[w * h];
    }

    /// origin은 왼쪽에 더 비워 둘 너비. 음수 좌표도 그 안에 찍힌다.
    public void Frame(int index, int width, int origin = 0) { offset = index * width; clip = width; this.origin = origin; }

    public void Set(int x, int y, Color c)
    {
        x += origin;
        if (x < 0 || y < 0 || x >= clip || y >= H) return;
        px[y * W + x + offset] = c;
    }

    public Color Get(int x, int y) => (x += origin) < 0 || y < 0 || x >= clip || y >= H ? Color.clear : px[y * W + x + offset];

    /// 밝기 0~1을 다섯 단계로 끊고, 어두울수록 푸르게 밝을수록 따뜻하게 바꾼다.
    public static Color Shade(Color c, float light, int x = 0, int y = 0)
    {
        light += ((x + y) & 1) == 0 ? .035f : -.035f;
        int step = Mathf.Clamp(Mathf.FloorToInt(light * 5), 0, 4);
        Color r = step switch
        {
            0 => Color.Lerp(c * .26f, new Color(.05f, .035f, .12f), .5f),
            1 => Color.Lerp(c * .52f, new Color(.09f, .07f, .2f), .28f),
            2 => c * .8f,
            3 => c * 1.08f,
            _ => Color.Lerp(c * 1.2f, new Color(1, .96f, .82f), .3f),
        };
        r.a = c.a;
        return r;
    }

    public void Ball(float cx, float cy, float rx, float ry, Color c)
    {
        for (int y = Mathf.FloorToInt(cy - ry); y <= cy + ry; y++)
            for (int x = Mathf.FloorToInt(cx - rx); x <= cx + rx; x++)
            {
                float nx = (x + .5f - cx) / rx, ny = (y + .5f - cy) / ry, d = nx * nx + ny * ny;
                if (d <= 1) Set(x, y, Shade(c, .52f + ny * .36f - nx * .22f - d * .12f, x, y));
            }
    }

    public void Limb(Vector2 a, Vector2 b, float r0, float r1, Color c)
    {
        float r = Mathf.Max(r0, r1);
        Vector2 ab = b - a;
        for (int y = Mathf.FloorToInt(Mathf.Min(a.y, b.y) - r); y <= Mathf.Max(a.y, b.y) + r; y++)
            for (int x = Mathf.FloorToInt(Mathf.Min(a.x, b.x) - r); x <= Mathf.Max(a.x, b.x) + r; x++)
            {
                var p = new Vector2(x + .5f, y + .5f);
                float t = ab.sqrMagnitude < .001f ? 0 : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                Vector2 n = (p - (a + ab * t)) / Mathf.Lerp(r0, r1, t);
                if (n.sqrMagnitude <= 1) Set(x, y, Shade(c, .5f + n.y * .28f - n.x * .3f, x, y));
            }
    }

    public void Rect(int x, int y, int w, int h, Color c)
    {
        for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
                Set(x + i, y + j, Shade(c, i == 0 || j == h - 1 ? .85f : i == w - 1 || j == 0 ? .2f : .5f, x + i, y + j));
    }

    public void Flat(int x, int y, int w, int h, Color c)
    {
        for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) Set(x + i, y + j, c);
    }

    public void Poly(Color c, params Vector2[] p)
    {
        float lo = float.MaxValue, hi = float.MinValue, left = float.MaxValue, right = float.MinValue;
        foreach (var v in p) { lo = Mathf.Min(lo, v.y); hi = Mathf.Max(hi, v.y); left = Mathf.Min(left, v.x); right = Mathf.Max(right, v.x); }
        for (int y = Mathf.FloorToInt(lo); y <= hi; y++)
            for (int x = Mathf.FloorToInt(left); x <= right; x++)
            {
                bool inside = false;
                var q = new Vector2(x + .5f, y + .5f);
                for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
                    if (p[i].y > q.y != p[j].y > q.y && q.x < (p[j].x - p[i].x) * (q.y - p[i].y) / (p[j].y - p[i].y) + p[i].x) inside = !inside;
                if (inside) Set(x, y, Shade(c, .3f + .4f * Mathf.InverseLerp(lo, hi, y) + .2f * Mathf.InverseLerp(right, left, x), x, y));
            }
    }

    /// 몸의 뒤쪽과 위쪽 윤곽을 따라 드는 빛. 어두운 배경에서도 몸이 도드라진다.
    public void Rim(Color c)
    {
        var old = (Color[])px.Clone();
        bool Filled(int x, int y) => x >= 0 && y >= 0 && x < clip && y < H && old[y * W + x + offset].a > .5f;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < clip; x++)
            {
                if (!Filled(x, y)) continue;
                float light = !Filled(x - 1, y) && Filled(x + 1, y) ? .5f : !Filled(x, y + 1) && Filled(x, y - 1) ? .32f : 0;
                if (light > 0) Set(x - origin, y, Color.Lerp(old[y * W + x + offset], c, light));
            }
    }

    public void Outline(Color c)
    {
        var old = (Color[])px.Clone();
        bool Filled(int x, int y) => x >= 0 && y >= 0 && x < clip && y < H && old[y * W + x + offset].a > .5f;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < clip; x++)
                if (!Filled(x, y) && (Filled(x - 1, y) || Filled(x + 1, y) || Filled(x, y - 1) || Filled(x, y + 1))) Set(x - origin, y, c);
    }

    public byte[] Png()
    {
        var t = new Texture2D(W, H, TextureFormat.RGBA32, false);
        for (int i = 0; i < px.Length; i++) if (px[i].a > 0) px[i] = new Color(Mathf.Clamp01(px[i].r), Mathf.Clamp01(px[i].g), Mathf.Clamp01(px[i].b), px[i].a);
        t.SetPixels(px);
        var bytes = t.EncodeToPNG();
        Object.DestroyImmediate(t);
        return bytes;
    }
}
