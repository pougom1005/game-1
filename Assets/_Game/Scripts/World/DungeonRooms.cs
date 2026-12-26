using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Cell = DungeonBuilder.Cell;

/// 방의 종류와 내용물. 층마다 나오는 방, 몬스터, 보상이 다르다.
/// 방의 양 끝 8칸은 층 사이 통로가 쓰므로 지형은 가운데 12칸에만 만든다.
public class DungeonRooms
{
    const float Low = 2.4f, High = 4.8f; // 한 번의 점프로 한 단씩 오를 수 있는 높이

    public int GroundMonsters { get; private set; }

    readonly World w;
    readonly TerrainGrid grid;
    readonly DungeonBuilder plan;
    readonly RunState run;
    RegionData Region => w.Region;

    public DungeonRooms(World world, TerrainGrid terrain, DungeonBuilder builder, RunState state) =>
        (w, grid, plan, run) = (world, terrain, builder, state);

    // ───────── 방 고르기 ─────────

    static readonly Dictionary<int, string[]> Kinds = new()
    {
        [DungeonBuilder.Upper] = new[] { "sky", "roost", "snipers", "drop", "treasure" },
        [DungeonBuilder.Middle] = new[] { "elite", "event", "roost", "corridor", "treasure", "drop", "hill", "arena" },
        [DungeonBuilder.Ground] = new[] { "arena", "corridor", "ambush", "hill", "trap", "mine", "event", "pit", "roost", "arena", "treasure" },
        [DungeonBuilder.Under] = new[] { "mine", "arena", "corridor", "pit", "ambush", "trap" },
        [DungeonBuilder.Deep] = new[] { "guard", "mine", "arena", "trap" },
    };

    /// 계단이 가로질러도 되는, 가운데가 트인 방인지
    public static bool Open(string room) => room is "arena" or "ambush" or "trap" or "event" or "elite" or "guard";

    public static void Assign(List<Cell> row, DungeonBuilder plan, int stage)
    {
        var pool = new List<string>();
        int elites = 0;
        foreach (var c in row.OrderBy(_ => Random.value))
        {
            var kinds = Kinds[c.Row];
            // 목록 앞쪽의 방부터 하나씩 꼭 나오게 하고, 다 쓰면 섞어서 다시 채운다.
            if (pool.Count == 0) pool.AddRange(pool.Capacity == 0 ? kinds : kinds.OrderBy(_ => Random.value));
            c.Room = pool[0];
            pool.RemoveAt(0);
            if (c.Room == "elite" && ++elites > (stage == 4 ? 2 : 1)) c.Room = "arena";
        }
        // 아래가 비어 있는 자리만 낭떠러지나 비밀 수직굴로 바꿀 수 있다.
        if (row.Count == 0) return;
        if (row[0].Row == DungeonBuilder.Ground)
            foreach (var c in row.Where(c => c.Link == null && !c.LinkedBelow && plan.At(c.Column, -1) == null).Take(2)) c.Room = "chasm";
        if (row[0].Row == DungeonBuilder.Under)
            foreach (var c in row.Where(c => !c.LinkedBelow && plan.At(c.Column, -2) == null).Take(1)) c.Room = "shaft";
    }

    // ───────── 지형 파기 ─────────

    public void Carve(Cell c)
    {
        int x = c.X, y = c.Y;
        switch (c.Room)
        {
            case "hill":
                grid.Fill(x + 8, x + 20, y, y + 2);
                grid.Fill(x + 11, x + 17, y + 2, y + 4);
                break;
            case "corridor":
                grid.Fill(x + 8, x + 20, y + 4, y + 6);
                break;
            case "pit":
                grid.Dig(x + 11, x + 17, y - 2, y);
                break;
            case "drop": // 아래층으로 떨어지는 구멍
                grid.Dig(x + 12, x + 16, y - 2, y);
                break;
            case "sky":
                grid.Fill(x + 12, x + 19, y + 6, y + 7);
                break;
            case "chasm":
                grid.Dig(x + 7, x + 21, -60, 0);
                break;
            case "shaft":
                grid.Dig(x + 12, x + 15, y - DungeonBuilder.CellHeight, y);
                grid.Dig(x + 8, x + 19, y - DungeonBuilder.CellHeight, y - DungeonBuilder.CellHeight + 5);
                break;
        }
        if (c.Row >= 0) return;
        if (VaultLeft(c)) grid.Dig(x - 6, x, y + VaultHeight(c), y + VaultHeight(c) + 4);
        if (VaultRight(c)) grid.Dig(x + 28, x + 34, y, y + 4);
    }

    // 지하 층의 양 끝 벽 뒤에는 숨겨진 방이 있다.
    bool VaultLeft(Cell c) => c.Row < 0 && plan.At(c.Column - 1, c.Row) == null;
    bool VaultRight(Cell c) => c.Row < 0 && plan.At(c.Column + 1, c.Row) == null;

    // 지하층 왼쪽 방은 벽 위쪽에 있어 2단 점프로 올라가야 한다.
    static int VaultHeight(Cell c) => c.Row == DungeonBuilder.Under ? 5 : 0;

    // ───────── 배치 도구 ─────────

    // 깊을수록 강하고 보상도 좋다.
    static float Power(int row) => row switch { DungeonBuilder.Deep => 1.6f, DungeonBuilder.Under => 1.25f, _ => 1 };

    MonsterData Pick(int row)
    {
        var all = Region.monsters.Select(GameData.Monster).ToList();
        if (row == DungeonBuilder.Upper) all = all.Where(m => m.brain is "archer" or "caster" or "diver" or "floater").ToList();
        return all[Random.Range(0, all.Count)];
    }

    Enemy Monster(MonsterData m, float x, float floor, int row)
    {
        if (row == DungeonBuilder.Ground) GroundMonsters++;
        return w.Spawn(m, new Vector2(x, floor + m.h / 2 + (m.brain is "diver" or "floater" ? 2.2f : .1f)), false, Power(row));
    }

    /// 방 안의 바닥에 흩어 놓는다. 구멍 위는 건너뛴다.
    void Pack(Cell c, float from, float to, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float x = c.X + Mathf.Lerp(from, to, (i + Random.Range(.2f, .8f)) / count);
            if (grid.Floor(x, c.Y) is int floor) Monster(Pick(c.Row), x, floor, c.Row);
        }
    }

    void Ore(Cell c, float x, int amount = 1)
    {
        if (grid.Floor(c.X + x, c.Y) is not int floor) return;
        // 깊은 지하의 광맥에서는 마석이 난다.
        if (c.Row == DungeonBuilder.Deep && Random.value < .5f) w.Node(Drops.Stone(1), "ore_" + Region.id, c.X + x, floor, 5, 1);
        else w.Node(Region.ore, "ore_" + Region.id, c.X + x, floor, 3, c.Row < 0 ? amount + 1 : amount);
    }

    void Deco(Cell c, float x)
    {
        if (grid.Floor(c.X + x, c.Y) is int floor) w.Prop($"deco_{Region.id}_{Random.Range(0, 3)}", c.X + x, floor, -4);
    }

    void Chest(Cell c, float x, float height, bool rare) => w.Chest(c.X + x, c.Y + height, rare || c.Row == DungeonBuilder.Deep && Random.value < .5f);

    /// 계단과 겹치는 발판은 놓지 않는다.
    bool Platform(Cell c, float x, float height, float width)
    {
        if (c.Link == "stairs")
        {
            float reach = height + 4, near = c.LinkOnLeft ? 14.5f - reach : 13.5f + height - 4, far = c.LinkOnLeft ? 14.5f - height + 4 : 13.5f + reach;
            if (x + width / 2 > near && x - width / 2 < far) return false;
        }
        w.Platform(c.X + x, c.Y + height, width);
        return true;
    }

    // ───────── 방 채우기 ─────────

    public void Furnish(Cell c)
    {
        switch (c.Room)
        {
            case "arena": Arena(c); break;
            case "elite": Elite(c); break;
            case "guard": Elite(c); Ore(c, 9, 2); Ore(c, 19, 2); break;
            case "ambush": Ambush(c); break;
            case "corridor": Corridor(c); break;
            case "hill": Pack(c, 8, 20, 2); Ore(c, 14); Deco(c, 21); break;
            case "pit": Pit(c); break;
            case "trap": Traps(c); break;
            case "mine": Mine(c); break;
            case "treasure": Treasure(c); break;
            case "event": StageEvents.Place(w, c.X + 14, c.Y); Deco(c, 9); Deco(c, 19); break;
            case "roost": Roost(c); break;
            case "sky": Sky(c); break;
            case "snipers": Snipers(c); break;
            case "drop": Pack(c, 7, 11, 1); Pack(c, 17, 21, 1); Deco(c, 9); if (Random.value < .5f) Ore(c, 18.5f); break;
            case "chasm": Chasm(c); break;
            case "shaft": Shaft(c); break;
        }
        if (VaultLeft(c)) Vault(c, c.X - 6, c.X - 1, c.X - 1, c.X - 4, VaultHeight(c));
        if (VaultRight(c)) Vault(c, c.X + 29, c.X + 34, c.X + 28, c.X + 32);
    }

    // 지역의 여러 몬스터가 함께 나오는 넓은 전투장
    void Arena(Cell c)
    {
        Platform(c, 9, Low, 4);
        Platform(c, 19, Low, 4);
        if (Platform(c, 14, High, 5) && Random.value < .5f) Monster(Pick(c.Row), c.X + 14, c.Y + High, c.Row);
        Pack(c, 7, 24, c.Row == DungeonBuilder.Deep ? 3 : 4);
        if (Random.value < .5f) Deco(c, 12); else w.Node("herb", "herb", c.X + 12, c.Y, 1, 1);
    }

    // 정예를 쓰러뜨리면 보물이 나온다.
    void Elite(Cell c)
    {
        Platform(c, 9, Low, 3.5f);
        Platform(c, 19, Low, 3.5f);
        var elite = Monster(GameData.Monster(Region.elite), c.X + 15, c.Y, c.Row);
        var at = new Vector2(c.X + 14, c.Y);
        elite.Killed += () =>
        {
            w.Chest(at.x, at.y, true);
            Art.Flash("fx_circle", at + Vector2.up, Vector2.one * 4, GameData.Hex(Region.accent), .6f);
            GameHud.Toast("정예가 지키던 보물이 나타났습니다", new Color(1, .85f, .5f));
        };
        Pack(c, 18, 23, 1);
    }

    // 상자에 다가가면 양쪽에서 튀어나온다.
    void Ambush(Cell c)
    {
        Chest(c, 14, 0, false);
        var group = new[] { 8.5f, 10.5f, 18f, 20f }.Where(x => grid.Floor(c.X + x, c.Y) == c.Y).Select(x => (Pick(c.Row), c.X + x)).ToArray();
        AmbushTrigger.Create(w, new Vector2(c.X + 14, c.Y), group, Power(c.Row));
    }

    // 천장이 낮은 통로. 천장 위로도 지나갈 수 있다.
    void Corridor(Cell c)
    {
        w.Backing(c.X + 8, c.X + 20, c.Y, c.Y + 4);
        foreach (float x in new[] { 6.9f, 21.1f })
        {
            Platform(c, x, Low, 2);
            Platform(c, x, High - .2f, 2);
        }
        Pack(c, 11, 20, 2);
        if (Region.trap is not ("rocks" or "orbs")) Trap.Create(Region, new Vector2(c.X + 10, c.Y), w);
        w.Node(Region.ore, "ore_" + Region.id, c.X + 11, c.Y + 6, 3, 2);
        if (Random.value < .6f) Chest(c, 16.5f, 6, false); else Monster(Pick(c.Row), c.X + 16.5f, c.Y + 6, c.Row);
    }

    void Pit(Cell c)
    {
        Trap.Spikes(c.X + 11, c.X + 17, c.Y - 2, Region, w);
        Platform(c, 14, .9f, 2.4f);
        Platform(c, 14, 3.3f, 2.4f);
        if (Random.value < .6f) Chest(c, 14, 3.3f, false);
        Pack(c, 18, 22, 1);
        Pack(c, 7, 10, 1);
    }

    void Traps(Cell c)
    {
        for (int i = 0; i < 3; i++) Trap.Create(Region, new Vector2(c.X + 9.5f + i * 4.5f, c.Y), w);
        Pack(c, 11, 18, 2);
        Ore(c, 20.5f, 2);
    }

    void Mine(Cell c)
    {
        for (int i = 0; i < 3; i++) Ore(c, 8.5f + i * 5 + Random.Range(-.8f, .8f), Random.Range(1, 3));
        Platform(c, 11, Low, 4);
        Platform(c, 17, High, 4);
        w.Node(Region.ore, "ore_" + Region.id, c.X + 17, c.Y + High, 3, 2);
        Pack(c, 9, 21, 2);
    }

    // 발판 탑 꼭대기의 상자
    void Treasure(Cell c)
    {
        Platform(c, 10, Low, 3.5f);
        Platform(c, 14.5f, High, 3.5f);
        Platform(c, 18, High + Low, 3.5f);
        Chest(c, 18, High + Low, Random.value < .35f);
        Pack(c, 9, 21, 2);
        Deco(c, 14);
    }

    // 디딤돌이 없어 2단 점프로만 오를 수 있는 높은 둥지
    void Roost(Cell c)
    {
        Platform(c, 10, 4.9f, 3);
        Platform(c, 17.5f, 9.1f, 3.5f);
        Chest(c, 17.5f, 9.1f, true);
        w.Node(Region.ore, "ore_" + Region.id, c.X + 10, c.Y + 4.9f, 3, 2);
        Pack(c, 9, 21, 3);
        Deco(c, 14);
    }

    // 상층 위로 한 번 더 올라가는 하늘 섬
    void Sky(Cell c)
    {
        Platform(c, 8.5f, Low, 3);
        Platform(c, 10, High, 3);
        Chest(c, 17, 7, true);
        Monster(Pick(c.Row), c.X + 14, c.Y + 7, c.Row);
        Pack(c, 10, 21, 2);
    }

    // 높낮이가 다른 발판에서 쏘아 대는 방
    void Snipers(Cell c)
    {
        Platform(c, 9, Low, 3);
        Platform(c, 14, High, 3.5f);
        Platform(c, 19, Low, 3);
        foreach (var (x, h) in new[] { (14f, High), (19f, Low) }) Monster(Pick(c.Row), c.X + x, c.Y + h, c.Row);
        Pack(c, 8, 20, 1);
        Chest(c, 20.5f, 0, false);
    }

    // 떨어지면 피해를 입고 되돌아오는 낭떠러지
    void Chasm(Cell c)
    {
        w.Void(c.X + 7, c.X + 21, -9);
        Platform(c, 10.9f, Random.Range(-.5f, .8f), 3);
        Platform(c, 17.1f, Random.Range(-.5f, .8f), 3);
        Platform(c, 14, Low + .4f, 2.5f);
        Chest(c, 14, Low + .4f, false);
        Pack(c, 22, 26, 1);
    }

    // 금이 간 바닥 아래로 내려가는 비밀 수직굴
    void Shaft(Cell c)
    {
        const int depth = DungeonBuilder.CellHeight;
        int x = c.X, y = c.Y;
        w.Hidden(new Rect(x + 8, y - depth, 11, 5), "수직 비밀 통로를 발견했습니다", new Rect(x + 12, y - 2, 3, 2),
            () => w.Platform(x + 13.5f, y, 3)); // 다시 올라왔을 때 설 자리
        w.Ladder(x + 13.5f, y - depth, y);
        w.Chest(x + 9.6f, y - depth, true);
        w.Chest(x + 17.4f, y - depth, true);
        w.Node(Drops.Stone(1), "ore_" + Region.id, x + 15.8f, y - depth, 5, 1);
        Pack(c, 7, 11, 1);
        Pack(c, 17, 21, 1);
        Ore(c, 20, 2);
    }

    void Vault(Cell c, int x0, int x1, int wall, float chest, int up = 0)
    {
        float y = c.Y + up;
        if (up > 0) w.Platform(c.X + 1.3f, y, 2.6f);
        w.Hidden(new Rect(x0, y, x1 - x0, 4), "숨겨진 방을 발견했습니다", new Rect(wall, y, 1, 4));
        w.Chest(chest, y, true);
        if (c.Row == DungeonBuilder.Deep) w.Node(Drops.Stone(2), "ore_" + Region.id, chest + (wall < x0 ? -1.8f : 1.6f), c.Y, 5, 1);
    }
}
