using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// 모든 데이터 표를 읽고 찾아 준다. 콘텐츠를 더하려면 Resources/Data 의 JSON만 고치면 된다.
public static class GameData
{
    [Serializable] class Table<T> { public T[] list; }

    public static WeaponData[] Weapons { get; private set; }
    public static ArmorData[] Armors { get; private set; }
    public static RuneData[] Runes { get; private set; }
    public static ItemData[] Items { get; private set; }
    public static MonsterData[] Monsters { get; private set; }
    public static RegionData[] Regions { get; private set; }
    public static EnchantData[] Enchants { get; private set; }
    public static SkinData[] Skins { get; private set; }
    public static RecipeTier[] Tiers { get; private set; }
    public static List<Recipe> Recipes { get; private set; }
    public static RuneDropData RuneDrops { get; private set; }

    public static readonly string[] Slots = { "weapon", "armor", "helmet", "gloves", "boots", "trinket" };
    public static readonly string[] SlotNames = { "무기", "방어구", "투구", "장갑", "신발", "특수" };
    public static readonly string[] GradeNames = { "일반", "고급", "희귀", "영웅", "전설", "신화" };
    public static readonly float[] GradePower = { 1, 1.35f, 1.8f, 2.4f, 3.2f, 4.2f };
    static readonly string[] GradeHex = { "C8C8C8", "70D070", "60A0FF", "C070FF", "FFB040", "FF5060" };

    static readonly Dictionary<string, string> StatNames = new()
    {
        ["hp"] = "최대 체력", ["def"] = "방어력", ["atk"] = "공격력", ["aspd"] = "공격 속도", ["crit"] = "치명타 확률",
        ["critdmg"] = "치명타 피해", ["leech"] = "흡혈", ["move"] = "이동 속도", ["dodge"] = "대시 재사용 감소",
        ["mana"] = "최대 마나", ["manaregen"] = "초당 마나 회복", ["melee"] = "근접 공격력", ["ranged"] = "원거리 공격력",
        ["magic"] = "마법 공격력", ["fire"] = "화염 피해", ["ice"] = "빙결 피해", ["lightning"] = "번개 피해",
        ["poison"] = "독 피해", ["dark"] = "암흑 피해",
    };
    static readonly HashSet<string> FlatStats = new() { "hp", "def", "mana", "manaregen" };

    public static void Load()
    {
        Weapons = Read<WeaponData>("weapons");
        Armors = Read<ArmorData>("armors");
        Runes = Read<RuneData>("runes");
        Items = Read<ItemData>("items");
        Monsters = Read<MonsterData>("monsters");
        Regions = Read<RegionData>("regions");
        Enchants = Read<EnchantData>("enchants");
        Skins = Read<SkinData>("skins");
        RuneDrops = JsonUtility.FromJson<RuneDropData>(Text("runedrops"));
        BuildRecipes(JsonUtility.FromJson<RecipeFile>(Text("recipes")));
    }

    static string Text(string file) => Resources.Load<TextAsset>("Data/" + file).text;
    static T[] Read<T>(string file) => JsonUtility.FromJson<Table<T>>(Text(file)).list;

    static void BuildRecipes(RecipeFile file)
    {
        Tiers = file.tiers;
        Recipes = new List<Recipe>();
        foreach (var tier in file.tiers)
        {
            var region = Regions[tier.region];
            foreach (var shape in file.shapes)
            {
                string material = Monster(region.monsters[shape.material]).drop;
                var bases = shape.slot == "weapon" ? Weapons.Select(w => w.id)
                    : Armors.Where(a => a.slot == shape.slot).Select(a => a.id);
                foreach (var id in bases)
                    Recipes.Add(new Recipe
                    {
                        Id = $"{id}@{tier.region}", Base = id, Slot = shape.slot, Grade = tier.grade, Region = tier.region, Gold = tier.gold,
                        Costs = new[] { new ItemCost { id = region.ore, count = shape.ore }, new ItemCost { id = material, count = shape.count } },
                    });
            }
        }
        foreach (var s in file.specials)
            Recipes.Add(new Recipe { Id = s.id, Base = s.id, Slot = Armor(s.id).slot, Grade = s.grade, Region = s.region, Gold = s.gold, Costs = s.costs });
    }

    public static WeaponData Weapon(string id) => Array.Find(Weapons, x => x.id == id);
    public static ArmorData Armor(string id) => Array.Find(Armors, x => x.id == id);
    public static RuneData Rune(string id) => Array.Find(Runes, x => x.id == id);
    public static ItemData Item(string id) => Array.Find(Items, x => x.id == id);
    public static MonsterData Monster(string id) => Array.Find(Monsters, x => x.id == id);
    public static SkinData Skin(string id) => Array.Find(Skins, x => x.id == id);

    public static Color Hex(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out var c) ? c : Color.magenta;
    public static Color GradeColor(int grade) => Hex(GradeHex[Mathf.Clamp(grade, 0, 5)]);

    public static string StatName(string stat) => StatNames[stat];

    public static string Describe(string stat, float value)
    {
        string number = FlatStats.Contains(stat) ? value.ToString("0.#") : (value * 100).ToString("0.#") + "%";
        return $"{StatNames[stat]} +{number}";
    }

    // 룬은 가방에서 "rune:종류:등급" 이름으로 쌓인다.
    public static string RuneKey(string rune, int grade) => $"rune:{rune}:{grade}";
    public static bool IsRune(string key) => key.StartsWith("rune:");
    public static (RuneData rune, int grade) ParseRune(string key)
    {
        var p = key.Split(':');
        return (Rune(p[1]), int.Parse(p[2]));
    }

    public static string NameOf(string key)
    {
        if (!IsRune(key)) return Item(key).name;
        var (rune, grade) = ParseRune(key);
        return $"{GradeNames[grade]} {rune.name}";
    }

    public static Color ColorOf(string key) => GradeColor(IsRune(key) ? ParseRune(key).grade : Item(key).grade);
    public static string IconOf(string key) => IsRune(key) ? "icon_rune_" + ParseRune(key).rune.id : "icon_" + key;
    public static int PriceOf(string key) => IsRune(key) ? 25 * (1 << ParseRune(key).grade) : Item(key).gold;
}
