using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// 다층 던전의 뼈대. 어느 칸에 방이 있고 층끼리 어디서 이어지는지를 먼저 정한 뒤 방을 채운다.
/// 지상층은 항상 처음부터 끝까지 이어지고, 다른 층은 구간마다 양 끝 두 곳에서 지상 쪽 층과 이어진다.
public class DungeonBuilder
{
    public const int CellWidth = 28, CellHeight = 13;
    public const int Deep = -2, Under = -1, Ground = 0, Middle = 1, Upper = 2;
    const int StartWidth = 12, EndWidth = 14, Bottom = -34, Top = 48;
    const float GroundKills = .5f; // 출구가 열리려면 지상층 몬스터 수의 절반만큼 처치해야 한다(어느 층이든 상관없다).

    public class Cell
    {
        public int Column, Row;
        public string Room;
        public string Link;      // 위층으로 가는 길: ladder, stairs, steps, leap(2단 점프가 필요한 상층 길)
        public bool LinkedBelow; // 아래층에서 올라오는 길이 바닥을 뚫고 있음
        public int X => StartWidth + Column * CellWidth;
        public int Y => Row * CellHeight;
        // 위아래 통로가 겹치지 않게 층마다 번갈아 왼쪽과 오른쪽에 둔다.
        public bool LinkOnLeft => Row % 2 == 0;
    }

    readonly Dictionary<(int, int), Cell> cells = new();
    readonly RunState run;
    int columns;

    DungeonBuilder(RunState run) => this.run = run;

    public static World Build(RunState run) => new DungeonBuilder(run).Build();

    public Cell At(int column, int row) => cells.TryGetValue((column, row), out var c) ? c : null;

    World Build()
    {
        columns = 9 + Random.Range(0, 2) + run.Stage / 2;
        Plan();

        int width = StartWidth + columns * CellWidth + EndWidth;
        var w = new World($"{run.RegionData.name} {run.Stage + 1}", run.RegionData, Bottom) { Width = width, Lowest = Deep * CellHeight - 4, Highest = Top };
        var grid = new TerrainGrid(width, Bottom, Top);
        grid.Fill(0, width, Bottom, 0);
        foreach (var c in cells.Values)
        {
            if (c.Row > 0) grid.Fill(c.X, c.X + CellWidth, c.Y - 2, c.Y);
            if (c.Row < 0) grid.Dig(c.X, c.X + CellWidth, c.Y, c.Y + CellHeight - 3);
        }
        w.Backing(0, width, Bottom, 0);

        var rooms = new DungeonRooms(w, grid, this, run);
        foreach (var c in cells.Values) rooms.Carve(c);
        foreach (var c in cells.Values) if (c.Link != null) DigLink(grid, c);
        grid.Build(w);
        foreach (var c in cells.Values) if (c.Link != null) BuildLink(w, c);
        foreach (var c in cells.Values)
        {
            rooms.Furnish(c);
            w.Rooms.Add(new World.Room { Kind = c.Room, Area = new Rect(c.X, c.Y, CellWidth, CellHeight) });
        }

        // 출발 지점과 도착 지점은 등불로 표시한다.
        w.Prop("lamp", 1.2f, 0);
        w.Prop("lamp", 6, 0);
        float end = width - EndWidth;
        w.Prop("lamp", end + 6, 0);
        w.Prop("lamp", end + 12, 0);
        w.Portal(end + 9, 0, () => w.Sealed ? $"봉인됨: 몬스터 {w.KillsNeeded - w.Kills}마리를 더 처치하세요" : "다음으로 이동",
            () => { if (!w.Sealed) GameManager.Instance.Advance(); });
        w.Finish();
        w.KillsNeeded = Mathf.CeilToInt(rooms.GroundMonsters * GroundKills);
        return w;
    }

    // ───────── 배치 계획 ─────────

    void Plan()
    {
        for (int c = 0; c < columns; c++) Add(c, Ground);
        foreach (int side in new[] { 1, -1 })
        {
            var near = Runs(side);
            bool any = false;
            for (int i = 0; i < near.Count; i++)
            {
                var (from, to) = near[i];
                if (Random.value > .75f && (any || i < near.Count - 1)) continue;
                any = true;
                // 더 먼 층은 가까운 층 안쪽에만 놓아 항상 이어지게 한다.
                int length = Random.Range(2, to - from + 2), start = Random.Range(from, to - length + 2);
                for (int c = start; c < start + length; c++) Add(c, side * 2);
                Connect(start, start + length - 1, side * 2);
            }
        }
        foreach (int row in new[] { Ground, Middle, Upper, Under, Deep }) DungeonRooms.Assign(cells.Values.Where(c => c.Row == row).ToList(), this, run.Stage);
        foreach (var c in cells.Values)
            if (c.Link != null) c.Link = c.Row > 0 && Random.value < .4f ? "leap" : DungeonRooms.Open(c.Room) && Random.value < .45f ? "stairs" : Random.value < .6f ? "ladder" : "steps";
    }

    List<(int from, int to)> Runs(int row)
    {
        var runs = new List<(int, int)>();
        int c = Random.Range(0, 2);
        while (c <= columns - 2)
        {
            int length = Mathf.Min(Random.Range(2, 5), columns - c);
            for (int i = c; i < c + length; i++) Add(i, row);
            Connect(c, c + length - 1, row);
            runs.Add((c, c + length - 1));
            c += length + Random.Range(1, 3);
        }
        return runs;
    }

    void Add(int column, int row) => cells[(column, row)] = new Cell { Column = column, Row = row };

    void Connect(int from, int to, int row)
    {
        foreach (int c in new[] { from, to })
        {
            int lower = row > 0 ? row - 1 : row;
            At(c, lower).Link = "ladder";
            At(c, lower + 1).LinkedBelow = true;
        }
    }

    // ───────── 층 사이 통로 ─────────

    static void DigLink(TerrainGrid grid, Cell c)
    {
        int x = c.LinkOnLeft ? c.X + 2 : c.X + CellWidth - 6, width = 4, y = c.Y + CellHeight;
        if (c.Link == "stairs")
        {
            width = 6;
            if (!c.LinkOnLeft) x -= 2;
        }
        grid.Dig(x, x + width, y - 3, y);
    }

    static void BuildLink(World w, Cell c)
    {
        float y = c.Y, top = c.Y + CellHeight;
        float x = c.LinkOnLeft ? c.X + 4 : c.X + CellWidth - 4;
        switch (c.Link)
        {
            case "stairs":
                int side = c.LinkOnLeft ? -1 : 1;
                float first = c.LinkOnLeft ? c.X + 14.5f : c.X + CellWidth - 14.5f;
                for (int i = 1; i < CellHeight; i++) w.Stair(first + side * i, y + i);
                w.Platform(c.LinkOnLeft ? c.X + 6.5f : c.X + CellWidth - 6.5f, top, 3);
                break;
            case "ladder":
                w.Platform(x, top, 4);
                w.Ladder(x, y, top);
                break;
            case "leap":
                w.Platform(x, top, 4);
                w.Platform(x - .8f, y + 4.4f, 2.4f);
                w.Platform(x + .8f, y + 8.8f, 2.4f);
                break;
            default:
                w.Platform(x, top, 4);
                int n = 0;
                for (float h = 2.4f; h < CellHeight - 1.5f; h += 2.4f) w.Platform(x + (n++ % 2 == 0 ? -1 : 1), y + h, 2.4f);
                break;
        }
    }
}
