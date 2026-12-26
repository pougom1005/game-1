using UnityEngine;

/// 1칸 단위로 땅을 채우고 파낸 뒤, 큰 직사각형 바닥들로 합쳐 실제 지형으로 만든다.
public class TerrainGrid
{
    readonly bool[,] solid;
    readonly int width, height, bottom;

    public TerrainGrid(int width, int bottom, int top)
    {
        this.width = width;
        this.bottom = bottom;
        height = top - bottom;
        solid = new bool[width, height];
    }

    public void Fill(int x0, int x1, int y0, int y1) => Set(x0, x1, y0, y1, true);
    public void Dig(int x0, int x1, int y0, int y1) => Set(x0, x1, y0, y1, false);

    void Set(int x0, int x1, int y0, int y1, bool value)
    {
        for (int x = Mathf.Max(0, x0); x < Mathf.Min(width, x1); x++)
            for (int y = Mathf.Max(0, y0 - bottom); y < Mathf.Min(height, y1 - bottom); y++) solid[x, y] = value;
    }

    public bool Solid(int x, int y) => x < 0 || x >= width || y < bottom || y - bottom < height && solid[x, y - bottom];

    /// near 근처에서 설 수 있는 바닥 높이. 위아래 5칸 안에 없으면 null
    public int? Floor(float x, int near)
    {
        int col = Mathf.FloorToInt(x), y = near;
        while (Solid(col, y) && y < near + 5) y++;
        while (!Solid(col, y - 1) && y > near - 5) y--;
        return Solid(col, y - 1) && !Solid(col, y) ? y : null;
    }

    public void Build(World w)
    {
        // 가로로 가장 긴 줄부터 묶으므로 걷는 면에 이음매가 생기지 않는다.
        var used = new bool[width, height];
        for (int y = height - 1; y >= 0; y--)
            for (int x = 0; x < width; x++)
            {
                if (!solid[x, y] || used[x, y]) continue;
                int x1 = x;
                while (x1 < width && solid[x1, y] && !used[x1, y]) x1++;
                int y0 = y;
                while (y0 > 0 && SameRun(used, x, x1, y0 - 1)) y0--;
                for (int i = x; i < x1; i++) for (int j = y0; j <= y; j++) used[i, j] = true;
                w.Block(x, x1, y0 + bottom, y + 1 + bottom, false);
            }
        for (int y = 0; y < height - 1; y++)
            for (int x = 0; x < width; x++)
            {
                if (!solid[x, y] || solid[x, y + 1]) continue;
                int x1 = x;
                while (x1 < width && solid[x1, y] && !solid[x1, y + 1]) x1++;
                w.Grass(x, x1, y + 1 + bottom);
                x = x1;
            }
    }

    bool SameRun(bool[,] used, int x0, int x1, int y)
    {
        for (int x = x0; x < x1; x++) if (!solid[x, y] || used[x, y]) return false;
        bool left = x0 == 0 || !solid[x0 - 1, y] || used[x0 - 1, y];
        bool right = x1 == width || !solid[x1, y] || used[x1, y];
        return left && right;
    }
}
