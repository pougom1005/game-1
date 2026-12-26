using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// 몬스터 공격 동작의 종류. 그림은 monster_이름_동작.png 에 있다.
public enum Act { Slash, Upper, Smash, Shoot, Throw, Cast, Charge, Leap, Dive, Breath, Roar }

/// 어떤 몬스터가 어떤 동작을 쓰는지, 지금 몇 번째 장면인지 정한다.
public static class Moves
{
    // 준비 0~3, 타격 4~6, 거두기 7~8
    public const int Held = 3, Hit = 4, Settle = 7, FrameCount = 9;

    public static Act[] For(MonsterData m) => m.brain switch
    {
        "leaper" => new[] { Act.Leap },
        "archer" => new[] { Act.Shoot },
        "diver" => new[] { Act.Dive },
        "roller" => new[] { Act.Charge },
        "brute" => new[] { Act.Slash, Act.Upper, Act.Smash },
        "bomber" => new[] { Act.Throw },
        "caster" or "floater" => new[] { Act.Cast },
        "boss" => m.patterns.Select(OfPattern).Append(Act.Roar).Distinct().ToArray(),
        _ => new[] { Act.Slash },
    };

    public static Act OfPattern(string pattern) => pattern switch
    {
        "charge" => Act.Charge, "slam" => Act.Leap, "boulders" => Act.Throw, "breath" => Act.Breath, "summon" => Act.Roar, _ => Act.Cast,
    };

    public static string Sheet(string monster, Act act) => $"monster_{monster}_{act.ToString().ToLower()}";

    public static Dictionary<Act, Sprite[]> Load(MonsterData m) => For(m).ToDictionary(a => a, a => Art.Sheet(Sheet(m.id, a), FrameCount));

    /// 예고하는 동안의 장면. 끝자락에서는 힘을 모은 채 멈춘다.
    public static int Windup(float u) => u < .18f ? 0 : u < .36f ? 1 : u < .58f ? 2 : Held;

    /// 때린 뒤 t초가 지났을 때의 장면
    public static int Strike(Act act, float t) => t < 0 ? Held : act switch
    {
        Act.Charge or Act.Dive or Act.Breath => Hit + (int)(t * 12) % 3,
        Act.Cast or Act.Roar when t > .13f => Hit + 1 + (int)(t * 7) % 2,
        _ => t < .07f ? Hit : t < .15f ? Hit + 1 : Hit + 2,
    };
}
