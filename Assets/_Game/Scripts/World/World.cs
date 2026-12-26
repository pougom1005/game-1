using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// 지금 있는 장소 하나. 지형을 쌓는 기본 도구를 제공하고, 무엇을 놓을지는 각 Builder가 정한다.
public class World
{
    public readonly RegionData Region;
    public readonly Transform Root;
    public readonly List<Enemy> Enemies = new();
    public readonly float Bottom;
    public float Width;
    public float Lowest = -3, Highest = 40; // 카메라가 비출 수 있는 높이
    public readonly List<Room> Rooms = new(); // 지도에 그리는 방

    public class Room { public string Kind; public Rect Area; public bool Seen; }

    public int KillsNeeded;
    public int Kills;
    public Vector2 Start = new(2.5f, 1);
    public bool Sealed => Kills < KillsNeeded;

    float groundFrom, groundTo, groundTop;
    bool hasGround;
    readonly List<(float x0, float x1, float y)> voids = new();

    public World(string name, RegionData region, float bottom = -8)
    {
        Bottom = bottom;
        Region = region;
        Root = new GameObject(name).transform;
    }

    // ───────── 지형 ─────────

    /// 오른쪽으로 이어 붙인다. 높이가 같으면 하나의 바닥으로 합쳐 이음매에 걸리지 않게 한다.
    public void Ground(float length, float top)
    {
        if (hasGround && !Mathf.Approximately(top, groundTop)) FlushGround();
        if (!hasGround) { groundFrom = Width; groundTop = top; hasGround = true; }
        Width += length;
        groundTo = Width;
    }

    void FlushGround()
    {
        if (!hasGround) return;
        Block(groundFrom, groundTo, Bottom, groundTop, true);
        hasGround = false;
    }

    public void Finish()
    {
        FlushGround();
        Block(-3, 0, Bottom, 60, false);
        Block(Width, Width + 3, Bottom, 60, false);
        Backdrop.Create(this);
        Ambience.Create(this);
    }

    /// 바닥이 없는 낭떠러지. y 아래로 내려가면 떨어진 것으로 본다.
    public void Void(float x0, float x1, float y) => voids.Add((x0, x1, y));

    public bool InVoid(Vector2 at)
    {
        if (at.y < Bottom - 2) return true;
        foreach (var v in voids) if (at.x > v.x0 && at.x < v.x1 && at.y < v.y) return true;
        return false;
    }

    /// 동굴과 통로 안쪽의 어두운 뒷벽
    public void Backing(float x0, float x1, float y0, float y1) =>
        Art.Tile("tile_" + Region.id, Root, new Vector2((x0 + x1) / 2, (y0 + y1) / 2), new Vector2(x1 - x0, y1 - y0), -10).color = new Color(.6f, .6f, .68f);

    /// 부수기 전까지 속이 보이지 않는 공간. wall은 금이 간 벽이나 바닥이다.
    public void Hidden(Rect room, string message, Rect wall, Action opened = null)
    {
        // 바닥의 풀까지 가려야 밖에서 자리가 드러나지 않는다.
        var cover = Art.Tile("tile_" + Region.id, Root, room.center + Vector2.down * .5f, room.size + Vector2.up, 16);
        SecretWall(wall, () =>
        {
            UnityEngine.Object.Destroy(cover.gameObject);
            GameHud.Toast(message, new Color(1, .9f, .5f));
            opened?.Invoke();
        });
    }

    public void Ladder(float x, float bottom, float top)
    {
        var view = Art.Tile("ladder", Root, new Vector2(x, (bottom + top) / 2), new Vector2(1, top - bottom), -3);
        var l = view.gameObject.AddComponent<Ladder>();
        (l.X, l.Bottom, l.Top) = (x, bottom, top);
    }

    public void Stair(float x, float top) => Platform(x, top, 1).AddComponent<Stair>();

    public void Grass(float x0, float x1, float top) =>
        Art.Tile("top_" + Region.id, Root, new Vector2((x0 + x1) / 2, top - .25f), new Vector2(x1 - x0, 1), -1);

    public GameObject Block(float x0, float x1, float y0, float y1, bool grass)
    {
        var size = new Vector2(x1 - x0, y1 - y0);
        var r = Art.Tile("tile_" + Region.id, Root, new Vector2((x0 + x1) / 2, (y0 + y1) / 2), size, -2);
        r.gameObject.AddComponent<BoxCollider2D>().size = size;
        if (grass) Grass(x0, x1, y1);
        return r.gameObject;
    }

    public GameObject Platform(float x, float top, float width)
    {
        const float thick = .5f;
        var r = Art.Tile("platform_" + Region.id, Root, new Vector2(x, top - thick / 2), new Vector2(width, thick), -1);
        var box = r.gameObject.AddComponent<BoxCollider2D>();
        box.size = new Vector2(width, thick);
        box.usedByEffector = true;
        var effector = r.gameObject.AddComponent<PlatformEffector2D>();
        effector.useOneWay = true;
        effector.surfaceArc = 160;
        return r.gameObject;
    }

    public SpriteRenderer Prop(string sprite, float x, float floor, int order = -3)
    {
        var view = Art.Draw(sprite, Root, new Vector2(x, floor), order, 0);
        var accent = GameData.Hex(Region.accent);
        if (Glow(sprite, accent) is var (height, radius, color) && radius > 0) Fx.Light(view.transform, Vector2.up * height, radius, color, .3f, .18f);
        return view;
    }

    // 스스로 빛을 내는 소품의 빛 높이, 반지름, 색
    static (float height, float radius, Color color) Glow(string sprite, Color accent)
    {
        Color fire = new(1, .55f, .22f), magic = new(.62f, .4f, 1);
        if (sprite.StartsWith("ore_")) return (.5f, 2.2f, accent);
        return sprite switch
        {
            "lamp" => (2.5f, 5, fire),
            "forge" => (.9f, 5, fire),
            "altar" => (1.4f, 4.5f, new Color(1, .25f, .2f)),
            "spring" => (1.4f, 5, new Color(.35f, 1, .85f)),
            "enchanter" => (2.2f, 5, magic),
            "skin_altar" => (2.3f, 5, new Color(.45f, .7f, 1)),
            "portal" => (1.6f, 5.5f, accent),
            "chest_gold" => (.6f, 2.6f, new Color(1, .8f, .4f)),
            "deco_castle_1" => (1.9f, 6.5f, fire),
            "deco_mine_0" => (2.8f, 5.5f, fire),
            "deco_abyss_1" or "deco_abyss_2" or "deco_forest_2" => (.8f, 3.5f, accent),
            _ => default,
        };
    }

    // ───────── 놓는 물건 ─────────

    public void Portal(float x, float floor, Func<string> prompt, Action use)
    {
        var view = Prop("portal", x, floor);
        view.gameObject.AddComponent<PortalView>().Setup(this, view, GameData.Hex(Region.accent));
        Interactable.Add(view.gameObject, prompt, use);
    }

    public void Chest(float x, float floor, bool hidden)
    {
        var view = Prop(hidden ? "chest_gold" : "chest", x, floor);
        Interactable use = null;
        use = Interactable.Add(view.gameObject, () => "상자 열기", () =>
        {
            view.sprite = Art.Sprite(hidden ? "chest_gold_open" : "chest_open", 0);
            Sound.Play("chest");
            Drops.FromChest((Vector2)view.transform.position + Vector2.up * .5f, hidden);
            UnityEngine.Object.Destroy(use);
        });
    }

    /// 여러 번 쳐서 캐는 광맥과 약초
    public void Node(string item, string sprite, float x, float floor, int hits, int amount)
    {
        var view = Prop(sprite, x, floor);
        var h = Breakable(view.gameObject, new Vector2(1.2f, 1.2f), new Vector2(0, .6f), hits);
        h.Soft = item == "herb";
        var color = GameData.Hex(GameData.Item(item).color);
        h.Damaged += (_, _, _) => Art.Burst(view.transform.position + Vector3.up * .6f, color, 6, 5);
        h.Died += () =>
        {
            Sound.Play(h.Soft ? "pickup" : "shatter", view.transform.position);
            for (int i = 0; i < amount; i++) Loot.Drop(item, 1, (Vector2)view.transform.position + Vector2.up * .6f);
            UnityEngine.Object.Destroy(view.gameObject);
        };
    }

    /// 금이 간 벽. 부수면 숨겨진 통로가 드러난다.
    void SecretWall(Rect area, Action opened)
    {
        var wall = Block(area.xMin, area.xMax, area.yMin, area.yMax, false);
        var size = area.size;
        var crack = Art.Draw("crack", wall.transform, Vector2.zero, 17);
        if (size.x > size.y) crack.transform.localRotation = Quaternion.Euler(0, 0, 90);
        var part = new GameObject("Hit Area");
        part.transform.SetParent(wall.transform, false);
        var h = Breakable(part, size + Vector2.one * .8f, Vector2.zero, 3);
        h.Damaged += (_, _, _) => { Art.Burst(wall.transform.position, Color.gray, 8, 5); GameManager.Instance.View.Shake(.12f); };
        h.Died += () => { Sound.Play("break", wall.transform.position); UnityEngine.Object.Destroy(wall); opened(); };
    }

    static Health Breakable(GameObject go, Vector2 size, Vector2 offset, int hits)
    {
        go.layer = Hits.ActorLayer;
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = size;
        box.offset = offset;
        var h = go.AddComponent<Health>();
        h.Setup(Team.Object, hits);
        return h;
    }

    public Enemy Spawn(MonsterData data, Vector2 at, bool effect = false, float power = 1)
    {
        var e = Enemy.Create(data, at, Region, this, power);
        Enemies.Add(e);
        if (effect)
        {
            Art.Flash("fx_circle", at, Vector2.one * 3, GameData.Hex(data.color), .5f, 1.3f);
            Fx.Smoke(at, 5, .6f);
            Fx.Blink(at, 4, GameData.Hex(data.color), .5f);
            Art.Burst(at, GameData.Hex(data.color), 12, 5);
        }
        return e;
    }
}
