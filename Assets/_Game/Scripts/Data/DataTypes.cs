using System;

// Resources/Data 의 JSON 파일과 이름이 1:1로 맞는 데이터 형식.
[Serializable] public class StatValue { public string stat; public float value; }
[Serializable] public class ItemCost { public string id; public int count; }

[Serializable]
public class WeaponData
{
    public string id, name, desc, motion, kind, color, skill, skillName, skillDesc;
    public float damage, interval, reach, height, grip, cooldown, mana;
    public float charge, chargePower; // 끝까지 힘을 모으는 시간과 그때의 피해 배수. charge가 0이면 모으지 않는 무기
    public int combo;
    public string[] runes; // 조합할 수 있는 룬
}

[Serializable] public class ArmorData { public string id, name, slot, icon; public StatValue[] stats; }

[Serializable] public class RuneName { public string weapon, name; }

[Serializable]
public class RuneData
{
    public string id, name, prefix, element, color, desc;
    public int[] regions; // 비어 있으면 모든 지역에서 나온다.
    public RuneName[] names;
}

/// 일반 몬스터의 룬 드롭 표. 무게가 클수록 자주 나온다.
[Serializable]
public class RuneDropData
{
    public float normalChance;
    public KindWeight[] kinds;    // 지역 전용 룬은 그 지역에서만 후보가 된다.
    public GradeWeights[] grades; // 지역의 loot 값마다 한 줄, 일반부터 신화까지

    [Serializable] public class KindWeight { public string rune; public float weight; }
    [Serializable] public class GradeWeights { public int loot; public float[] weights; }
}

[Serializable]
public class ItemData
{
    public string id, name, kind, icon, color, desc;
    public int grade, gold, dust;
}

[Serializable]
public class MonsterData
{
    public string id, name, brain, rank, color, drop, minion;
    public float hp, damage, speed, w, h;
    public bool flying;
    public string[] patterns; // 보스 전용
    public bool IsElite => rank == "elite";
    public bool IsBoss => rank == "boss";
}

[Serializable]
public class RegionData
{
    public string id, name, story, elite, boss, ore, trap, trapName, ground, top, sky, glow, accent;
    public string[] monsters;
    public float hpScale, damageScale;
    public int loot;
}

[Serializable] public class EnchantData { public string id, name, stat; public float value; public int dust; }

[Serializable]
public class SkinData
{
    public string id, name, desc, passive, passiveName, passiveDesc, unlock, unlockText;
    public int unlockValue;
    public StatValue[] stats;
}

[Serializable] public class RecipeTier { public int region, grade, gold; public string prefix; }
[Serializable] public class RecipeShape { public string slot; public int ore, material, count; }
[Serializable] public class SpecialRecipe { public string id; public int grade, region, gold; public ItemCost[] costs; }
[Serializable] public class RecipeFile { public RecipeTier[] tiers; public RecipeShape[] shapes; public SpecialRecipe[] specials; }

/// 제작대에 표시되는 완성된 제작법.
public class Recipe
{
    public string Id, Base, Slot;
    public int Grade, Region, Gold;
    public ItemCost[] Costs;
}
