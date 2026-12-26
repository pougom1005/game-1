using UnityEngine;

/// 진행 상태에 맞는 장소를 만든다.
public static class StageBuilder
{
    public static World Stage(RunState run) => DungeonBuilder.Build(run);

    public static World Boss(RunState run)
    {
        var region = run.RegionData;
        var w = new World(region.name + " 보스", region);
        w.Ground(34, 0);
        w.Platform(8, 2.4f, 5);
        w.Platform(26, 2.4f, 5);
        w.Platform(17, 4.8f, 5);
        for (int i = 0; i < 4; i++) w.Prop($"deco_{region.id}_{Random.Range(0, 3)}", 4 + i * 8.5f, 0, -4);
        w.Finish();
        var boss = GameData.Monster(region.boss);
        w.Spawn(boss, new Vector2(27, boss.flying ? 5 : boss.h / 2 + .1f));
        w.KillsNeeded = 999; // 문은 보스를 쓰러뜨리면 생긴다.
        return w;
    }
}
