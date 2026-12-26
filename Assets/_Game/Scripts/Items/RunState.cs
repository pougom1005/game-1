using System.Collections.Generic;

/// 한 번의 도전에서만 유지되는 모든 것. Run이 끝나면 통째로 버린다.
/// 영구 기록은 Profile에만 둔다.
public class RunState
{
    public string Skin = "warrior";
    public int Region, Stage, Gold, Kills;
    public bool QuestDone;
    public readonly Dictionary<string, int> Items = new();
    public readonly List<Equipment> Bag = new();
    public readonly Dictionary<string, Equipment> Worn = new();

    public Equipment Weapon => Worn["weapon"];
    public RegionData RegionData => GameData.Regions[Region];

    public RunState(string skin, string weapon)
    {
        Skin = skin;
        Worn["weapon"] = Equipment.Basic(weapon);
        Items["potion"] = 2;
    }

    public int Count(string id) => Items.TryGetValue(id, out int n) ? n : 0;

    public void Add(string id, int count)
    {
        Items[id] = Count(id) + count;
        Profile.Current.FindItem(GameData.IsRune(id) ? id.Split(':')[1] : id);
    }

    public bool Spend(string id, int count)
    {
        if (Count(id) < count) return false;
        Items[id] -= count;
        if (Items[id] == 0) Items.Remove(id);
        return true;
    }

    public void Wear(Equipment e)
    {
        Bag.Remove(e);
        if (Worn.TryGetValue(e.Slot, out var old)) Bag.Add(old);
        Worn[e.Slot] = e;
    }

    public bool CanCraft(Recipe r)
    {
        if (Gold < r.Gold) return false;
        foreach (var c in r.Costs) if (Count(c.id) < c.count) return false;
        return true;
    }

    /// 15% 확률로 한 등급 높게 만들어진다.
    public Equipment Craft(Recipe r)
    {
        if (!CanCraft(r)) return null;
        Gold -= r.Gold;
        foreach (var c in r.Costs) Spend(c.id, c.count);
        var e = Equipment.Craft(r, r.Grade < 5 && UnityEngine.Random.value < .15f ? r.Grade + 1 : r.Grade);
        Bag.Add(e);
        return e;
    }

    public Equipment CombineRune(Equipment weapon, string key)
    {
        var (rune, grade) = GameData.ParseRune(key);
        if (weapon.RuneProblem(rune.id, grade) != null || !Spend(key, 1)) return null;
        var made = weapon.WithRune(rune.id, grade);
        if (Worn.TryGetValue("weapon", out var worn) && worn == weapon) Worn["weapon"] = made;
        else Bag[Bag.IndexOf(weapon)] = made;
        Profile.Current.RuneCrafted();
        return made;
    }

    public const int MaxPlus = 5;
    public (int gold, string ore, int ores, int hearts) UpgradeCost(Equipment e) =>
        (30 * (e.Grade + 1) * (e.Plus + 1), GameData.Regions[System.Math.Max(0, e.Region)].ore, 4 + e.Plus * 2, e.Plus >= 3 ? 1 : 0);

    public bool CanUpgrade(Equipment e)
    {
        var c = UpgradeCost(e);
        return e.Plus < MaxPlus && Gold >= c.gold && Count(c.ore) >= c.ores && Count("demon_heart") >= c.hearts;
    }

    public bool Upgrade(Equipment e)
    {
        if (!CanUpgrade(e)) return false;
        var c = UpgradeCost(e);
        Gold -= c.gold;
        Spend(c.ore, c.ores);
        if (c.hearts > 0) Spend("demon_heart", c.hearts);
        e.Plus++;
        return true;
    }

    public bool Enchant(Equipment e, EnchantData enchant)
    {
        if (e.Enchants.Count >= e.EnchantSlots || !Spend("dust", e.EnchantCost(enchant))) return false;
        e.Enchants.Add(new StatValue { stat = enchant.stat, value = enchant.value * (1 + e.Grade * .35f) });
        return true;
    }

    public void Sell(string id, int count)
    {
        if (Spend(id, count)) Gold += GameData.PriceOf(id) * count;
    }

    public void Dismantle(string id, int count)
    {
        if (Spend(id, count)) Add("dust", GameData.Item(id).dust * count);
    }

    public void Sell(Equipment e)
    {
        if (Bag.Remove(e)) Gold += e.Price;
    }
}
