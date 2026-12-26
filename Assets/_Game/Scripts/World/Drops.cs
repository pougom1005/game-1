using System.Linq;
using UnityEngine;

/// 전리품 확률. luck은 깊은 층일수록 커지지만, 일반 몬스터의 룬 확률은 runedrops.json 값 그대로다.
public static class Drops
{
    static RunState Run => GameManager.Instance.Run;
    static RegionData Region => Run.RegionData;

    public static void FromMonster(MonsterData m, Vector2 at, float luck)
    {
        if (!m.IsElite && !m.IsBoss && Random.value < GameData.RuneDrops.normalChance)
        {
            Loot.Drop(TableRune(), 1, at); // 룬이 나오면 다른 전리품은 없다.
            return;
        }
        if (!string.IsNullOrEmpty(m.drop) && (m.IsElite || m.IsBoss || Random.value < .3f * luck)) Loot.Drop(m.drop, 1, at);
        if (m.IsBoss)
        {
            for (int i = 0; i < 4; i++) Loot.Drop(Stone(1), 1, at);
            for (int i = 0; i < 6; i++) Loot.Drop("gold", 15 + Region.loot * 20, at);
            Loot.Drop(Rune(2, true), 1, at); // 지역 고유 룬 확정
            Loot.Drop("potion", 2, at);
            return;
        }
        if (m.IsElite)
        {
            Loot.Drop(Stone(1), 2, at);
            Loot.Drop("gold", 20 + Region.loot * 12, at);
            if (Random.value < .7f) Loot.Drop(Rune(1), 1, at);
            return;
        }
        if (Random.value < .28f * luck) Loot.Drop(Stone(luck > 1.5f ? 1 : 0), 1, at);
        if (Random.value < .3f) Loot.Drop("gold", 4 + Region.loot * 4, at);
    }

    public static void FromChest(Vector2 at, bool hidden)
    {
        Loot.Drop("gold", (hidden ? 25 : 10) + Region.loot * 10, at);
        Loot.Drop(Stone(hidden ? 1 : 0), 1, at);
        if (hidden) Loot.Drop(Region.ore, 3, at);
        if (Random.value < (hidden ? .3f : .12f)) Loot.Drop(Rune(hidden ? 1 : 0), 1, at);
        if (Random.value < .2f) Loot.Drop("potion", 1, at);
    }

    public static string Stone(int bonus)
    {
        int tier = Region.loot + bonus + (Random.value < .2f ? 1 : 0);
        return "stone" + (Mathf.Clamp(tier, 0, 4) + 1);
    }

    /// 일반 몬스터의 룬. 종류와 등급을 표에서 따로 뽑는다.
    public static string TableRune()
    {
        var table = GameData.RuneDrops;
        var kinds = table.kinds.Where(k => GameData.Rune(k.rune).regions is var r && (r.Length == 0 || r.Contains(Run.Region))).ToArray();
        var grades = table.grades.Last(g => g.loot <= Region.loot).weights;
        return GameData.RuneKey(kinds[Pick(kinds.Select(k => k.weight).ToArray())].rune, Pick(grades));
    }

    static int Pick(float[] weights)
    {
        float roll = Random.value * weights.Sum();
        for (int i = 0; i < weights.Length; i++) if (weights[i] > 0 && (roll -= weights[i]) <= 0) return i;
        return System.Array.FindLastIndex(weights, w => w > 0);
    }

    /// bonus만큼 등급이 오른다. unique면 지역 고유 룬만 나온다.
    public static string Rune(int bonus, bool unique = false)
    {
        var pool = GameData.Runes.Where(r => r.regions.Length == 0 || r.regions.Contains(Run.Region)).ToArray();
        var special = pool.Where(r => r.regions.Length > 0).ToArray();
        if (special.Length > 0 && (unique || Random.value < .3f)) pool = special;
        int grade = Region.loot / 2 + bonus + (Random.value < .2f ? 1 : 0);
        return GameData.RuneKey(pool[Random.Range(0, pool.Length)].id, Mathf.Clamp(grade, 0, 5));
    }
}
