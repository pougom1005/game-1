using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// 룬마다 달라지는 공격 방식. 무기에 새긴 룬이 모두 함께 발동한다. 등급이 오르면 개수, 범위, 지속 시간이 늘어난다.
public static class RuneEffects
{
    /// 공격을 휘두르거나 쏠 때. 원거리와 마법 무기는 매번 마지막 일격으로 친다.
    public static void OnSwing(PlayerCombat c, Vector2 at, Vector2 forward, bool last)
    {
        bool melee = c.Data.kind == "melee";
        // 원거리 무기는 공격마다 발동하지 않고 일부만 발동한다.
        bool finisher = last && (melee || Random.value < .3f);
        foreach (var (rune, g) in c.Weapon.Runes) Swing(c, rune.id, g, GameData.Hex(rune.color), at, forward, last, melee, finisher);
    }

    static void Swing(PlayerCombat c, string rune, int g, Color tint, Vector2 at, Vector2 forward, bool last, bool melee, bool finisher)
    {
        switch (rune)
        {
            case "fire" when finisher && melee:
                var foot = new Vector2(at.x, Hits.FloorBelow(at) + .5f);
                Zone.Create("fx_flame", foot, new Vector2(2 + g * .5f, 1), tint, Team.Player, 2 + g * .3f, .4f, h => c.Deal(h, .3f, false));
                break;
            case "ice" when finisher:
                int shards = 2 + g / 2;
                for (int i = 0; i < shards; i++)
                {
                    var dir = Quaternion.Euler(0, 0, (i - (shards - 1) / 2f) * 12) * forward;
                    Projectile.Fire("fx_shard", at, dir * 15, new Vector2(.7f, .3f), tint, Team.Player, h => c.Deal(h, .4f)).Life = .7f;
                }
                break;
            case "dark" when finisher:
                for (int i = 0; i <= g / 2; i++)
                {
                    var orb = Projectile.Fire("fx_orb", at + Vector2.up * i * .5f, (Vector2)(Quaternion.Euler(0, 0, 40 - i * 40) * forward) * 8,
                        Vector2.one * .55f, tint, Team.Player, h => c.Deal(h, .6f));
                    orb.Homing = 260;
                    orb.Ghost = true;
                    orb.Life = 1.6f;
                }
                break;
            case "pierce" when melee:
                var wave = Projectile.Fire("fx_stab", at, forward * 22, new Vector2(2, .7f), tint, Team.Player, h => c.Deal(h, last ? .7f : .4f, false));
                wave.Pierce = 99;
                wave.Life = .22f + g * .04f;
                break;
        }
    }

    public static void OnHit(PlayerCombat c, Enemy e, float damage, bool crit)
    {
        foreach (var (rune, g) in c.Weapon.Runes) Strike(c, rune.id, g, GameData.Hex(rune.color), e, damage, crit);
    }

    static void Strike(PlayerCombat c, string rune, int g, Color tint, Enemy e, float damage, bool crit)
    {
        Vector2 at = e.transform.position;
        switch (rune)
        {
            case "fire":
                e.Ignite(damage * (.25f + .06f * g), 3);
                break;
            case "ice":
                e.Chill(.35f + .05f * g, 2 + g * .2f);
                break;
            case "poison":
                e.Poison(damage * (.1f + .02f * g), 4 + g, 4);
                break;
            case "lightning":
                Chain(tint, e, damage * (.4f + .05f * g), 1 + (g + 1) / 2);
                break;
            case "dark":
                if (!e.Mark(4)) break;
                Fx.Explode(at, 2 + g * .2f, tint);
                Splash(at, 2 + g * .2f, damage * 1.3f, tint);
                break;
            case "explode":
                if (!c.ReadyToExplode()) break;
                float radius = 1.5f + g * .18f;
                Fx.Explode(at, radius, tint);
                Splash(at, radius, damage * (.5f + .06f * g), tint);
                break;
            case "crit" when crit:
                Art.Flash("fx_slash", at, Vector2.one * 2.4f, tint, .2f, 1.2f, Random.Range(0, 360));
                e.Health.Take(damage * .5f, at, true, false, tint);
                break;
        }
    }

    static void Splash(Vector2 at, float radius, float damage, Color color)
    {
        foreach (var h in Hits.InCircle(at, radius, Team.Player)) h.Take(damage, at, false, false, color);
    }

    static void Chain(Color tint, Enemy first, float damage, int jumps)
    {
        var struck = new HashSet<Enemy> { first };
        Vector2 from = first.transform.position;
        for (int i = 0; i < jumps; i++)
        {
            var next = GameManager.Instance.World.Enemies
                .Where(e => !struck.Contains(e) && Vector2.Distance(e.transform.position, from) < 5.5f)
                .OrderBy(e => Vector2.Distance(e.transform.position, from)).FirstOrDefault();
            if (next == null) break;
            struck.Add(next);
            Vector2 to = next.transform.position;
            Fx.Hit(to, to - from, tint, false);
            Fx.Blink((from + to) / 2, 4, tint, .15f);
            Art.Flash("fx_lightning", (from + to) / 2, new Vector2(Vector2.Distance(from, to), .9f), tint, .18f, 1, Vector2.SignedAngle(Vector2.right, to - from));
            next.Health.Take(damage, from, false, false, tint);
            from = to;
        }
    }
}
