using System.Collections.Generic;
using UnityEngine;

/// Resources/Art 의 PNG를 스프라이트로 꺼내 쓴다. 16픽셀 = 1칸.
public static class Art
{
    public const int PixelsPerUnit = 16;
    // 캐릭터 그림은 이 순서로 가로로 늘어놓은 13장이다.
    public const int Idle = 0, Run = 2, Windup = 8, Attack = 9, Jump = 10, Fall = 11, Hurt = 12, FrameCount = 13;
    // 주인공만 가진 공격 그림
    public const int Coil = 13, Step = 14, Follow = 15, Recover = 16, ReachUp = 17, Crouch = 18, AirWindup = 19, AirStrike = 20, HeroFrameCount = 21;

    static readonly Dictionary<string, Sprite> sprites = new();
    static readonly Dictionary<string, Sprite[]> sheets = new();

    public static Texture2D Texture(string name)
    {
        var t = Resources.Load<Texture2D>("Art/" + name);
        if (t == null) Debug.LogError($"그림이 없습니다: Resources/Art/{name}.png");
        return t != null ? t : Texture2D.whiteTexture;
    }

    public static Sprite Sprite(string name, float pivotY = .5f)
    {
        string key = $"{name}|{pivotY}";
        if (sprites.TryGetValue(key, out var s) && s != null) return s;
        var t = Texture(name);
        return sprites[key] = Cut(t, new Rect(0, 0, t.width, t.height), pivotY);
    }

    public static Sprite[] Sheet(string name, int count = FrameCount)
    {
        if (sheets.TryGetValue(name, out var list) && list[0] != null) return list;
        var t = Texture(name);
        int w = t.width / count;
        list = new Sprite[count];
        for (int i = 0; i < count; i++) list[i] = Cut(t, new Rect(i * w, 0, w, t.height), 0);
        return sheets[name] = list;
    }

    static Sprite Cut(Texture2D t, Rect r, float pivotY) =>
        UnityEngine.Sprite.Create(t, r, new Vector2(.5f, pivotY), PixelsPerUnit, 0, SpriteMeshType.FullRect);

    public static SpriteRenderer Draw(string sprite, Transform parent, Vector2 at, int order, float pivotY = .5f)
    {
        var go = new GameObject(sprite);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = at;
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = Sprite(sprite, pivotY);
        r.sortingOrder = order;
        if (Glows(sprite)) r.sharedMaterial = Fx.Glow;
        return r;
    }

    static bool Glows(string sprite) => sprite.StartsWith("fx_") && sprite is not ("fx_pixel" or "fx_bomb" or "fx_smoke" or "fx_mist") || sprite.StartsWith("weapon_") && sprite.EndsWith("_glow");

    /// 그림을 바둑판처럼 반복해 넓은 면을 채운다.
    public static SpriteRenderer Tile(string sprite, Transform parent, Vector2 center, Vector2 size, int order)
    {
        var r = Draw(sprite, parent, center, order);
        r.drawMode = SpriteDrawMode.Tiled;
        r.size = size;
        return r;
    }

    /// 잠깐 나타났다가 사라지는 효과. size는 칸 단위.
    public static FadeOut Flash(string sprite, Vector2 at, Vector2 size, Color color, float time = .15f, float grow = 1.15f, float angle = 0)
    {
        var r = Draw(sprite, GameManager.Instance.World.Root, at, 20);
        var unit = r.sprite.bounds.size;
        r.transform.localScale = new Vector3(size.x / unit.x, size.y / unit.y, 1);
        r.transform.localRotation = Quaternion.Euler(0, 0, angle);
        r.color = color;
        return r.gameObject.AddComponent<FadeOut>().Begin(r, time, grow);
    }

    public static void Burst(Vector2 at, Color color, int count = 8, float speed = 5) => Fx.Sparks(at, Vector2.up, color, count, speed * 1.4f);
}

