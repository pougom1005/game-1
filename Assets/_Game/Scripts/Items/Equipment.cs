using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// 한 Run 동안 존재하는 장비 하나.
public class Equipment
{
    public string Base, Slot;
    public int Grade, Plus;
    public int Region = -1; // 어느 지역 재료로 만들었는지. -1은 기본 장비
    public readonly List<StatValue> Options = new();
    public readonly List<StatValue> Enchants = new();
    public readonly List<(RuneData data, int grade)> Runes = new(); // 새긴 순서대로

    static readonly StatValue[] OptionPool =
    {
        new() { stat = "hp", value = 6 }, new() { stat = "def", value = .6f }, new() { stat = "atk", value = .03f },
        new() { stat = "aspd", value = .025f }, new() { stat = "crit", value = .02f }, new() { stat = "critdmg", value = .06f },
        new() { stat = "mana", value = 8 }, new() { stat = "manaregen", value = .5f },
    };

    public WeaponData Weapon => Slot == "weapon" ? GameData.Weapon(Base) : null;
    /// 무기 등급이 한 단계 오를 때마다 룬 자리도 하나씩 늘어난다. 일반 1개, 신화 6개
    public int RuneSlots => Slot == "weapon" ? 1 + Grade : 0;

    /// 새겨진 룬의 등급. 없으면 -1
    public int RuneGrade(string rune)
    {
        foreach (var r in Runes) if (r.data.id == rune) return r.grade;
        return -1;
    }

    float Scale => GameData.GradePower[Grade] * (1 + Plus * .08f) * (Region == 5 ? 1.2f : 1);
    public float Power => Weapon.damage * Scale;
    public int EnchantSlots => 1 + Grade / 2;
    public int EnchantCost(EnchantData e) => Mathf.RoundToInt(e.dust * (1 + Grade * .5f) * (1 + Enchants.Count * .5f));
    public int Price => Mathf.RoundToInt(20 * GameData.GradePower[Grade] * GameData.GradePower[Grade] * (1 + Plus * .2f));
    public Color Color => GameData.GradeColor(Grade);
    public string Icon => Slot == "weapon" ? "weapon_" + Base : "icon_" + GameData.Armor(Base).icon;

    static readonly string[] Many = { "삼중", "사중", "오중", "육중" };

    public string Name
    {
        get
        {
            string name = Weapon?.name ?? GameData.Armor(Base).name;
            if (Runes.Count == 1)
                name = Runes[0].data.names.FirstOrDefault(n => n.weapon == Base)?.name ?? $"{Runes[0].data.prefix} {name}";
            else if (Runes.Count == 2) name = $"{Runes[0].data.prefix}·{Runes[1].data.prefix} {name}";
            else if (Runes.Count > 2) name = $"{Many[Runes.Count - 3]} 룬 {name}";
            if (Region >= 0 && Slot != "trinket") name = $"{GameData.Tiers[Region].prefix} {name}";
            return Plus > 0 ? $"{name} +{Plus}" : name;
        }
    }

    public static Equipment Basic(string weapon) => new() { Base = weapon, Slot = "weapon" };

    public static Equipment Craft(Recipe r, int grade)
    {
        var e = new Equipment { Base = r.Base, Slot = r.Slot, Grade = grade, Region = r.Region };
        foreach (var o in OptionPool.OrderBy(_ => Random.value).Take(grade))
            e.Options.Add(new StatValue { stat = o.stat, value = o.value * (1 + grade * .3f) * Random.Range(.8f, 1.2f) });
        return e;
    }

    /// 룬을 하나 더 새긴 무기. 같은 룬이 있으면 더 높은 등급으로 바꾼다.
    public Equipment WithRune(string rune, int grade)
    {
        var e = new Equipment { Base = Base, Slot = Slot, Grade = Grade, Plus = Plus, Region = Region };
        e.Options.AddRange(Options);
        e.Enchants.AddRange(Enchants);
        e.Runes.AddRange(Runes);
        int same = e.Runes.FindIndex(r => r.data.id == rune);
        if (same >= 0) e.Runes[same] = (e.Runes[same].data, grade);
        else e.Runes.Add((GameData.Rune(rune), grade));
        return e;
    }

    /// 조합할 수 없는 이유. 가능하면 null.
    public string RuneProblem(string rune, int grade)
    {
        if (Slot != "weapon") return "무기에만 룬을 새길 수 있습니다";
        if (!Weapon.runes.Contains(rune)) return $"{Weapon.name}에는 새길 수 없는 룬입니다";
        int worn = RuneGrade(rune);
        if (worn >= grade) return "같은 룬이 이미 새겨져 있습니다. 더 높은 등급이면 바꿀 수 있습니다";
        if (worn < 0 && Runes.Count >= RuneSlots) return $"룬 자리가 가득 찼습니다 ({Runes.Count}/{RuneSlots}). 등급이 높은 무기일수록 자리가 많습니다";
        return null;
    }

    public IEnumerable<StatValue> Stats()
    {
        if (Slot != "weapon")
            foreach (var s in GameData.Armor(Base).stats) yield return new StatValue { stat = s.stat, value = s.value * Scale };
        foreach (var s in Options) yield return s;
        foreach (var s in Enchants) yield return s;
        int crit = RuneGrade("crit");
        if (crit >= 0)
        {
            yield return new StatValue { stat = "crit", value = .1f + .04f * crit };
            yield return new StatValue { stat = "critdmg", value = .2f + .1f * crit };
        }
    }

    public string Describe()
    {
        var lines = new List<string> { GameData.GradeNames[Grade] };
        if (Weapon != null)
        {
            lines.Add($"피해 {Power:0.#}   공격 간격 {Weapon.interval:0.##}초");
            if (Weapon.charge > 0) lines.Add($"{Weapon.charge:0.##}초 동안 힘을 모으면 피해 {Weapon.chargePower:0.#}배, 적을 꿰뚫음");
            lines.Add($"고유 능력: {Weapon.skillName} - {Weapon.skillDesc}");
        }
        if (Slot == "weapon") lines.Add($"룬 {Runes.Count}/{RuneSlots}");
        // 룬이 많으면 설명을 줄여 한 줄씩만 보여 준다.
        foreach (var (data, grade) in Runes) lines.Add($"[{GameData.GradeNames[grade]}] {data.name}" + (Runes.Count > 2 ? "" : ": " + data.desc));
        lines.AddRange(Stats().Where(s => !Enchants.Contains(s)).Select(s => GameData.Describe(s.stat, s.value)));
        lines.AddRange(Enchants.Select(s => "인챈트: " + GameData.Describe(s.stat, s.value)));
        return string.Join("\n", lines);
    }
}
