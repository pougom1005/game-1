using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// 마을 시설과 가방 창.
public class TownPanels
{
    static readonly Rect Frame = new(0, 60, 1040, 600);
    int tab, slot;
    Vector2 scrollA, scrollB;
    Equipment gear;
    string rune, item;
    Recipe recipe;
    EnchantData enchant;
    GameManager game;
    Rect box;

    RunState Run => game.Run;

    public void Opened(Panel panel)
    {
        tab = slot = 0;
        ClearChoice();
    }

    void ClearChoice()
    {
        gear = null;
        rune = item = null;
        recipe = null;
        enchant = null;
        scrollA = scrollB = Vector2.zero;
    }

    public void Draw(Panel panel, GameManager manager)
    {
        game = manager;
        box = new Rect((Ui.Width - Frame.width) / 2, Frame.y, Frame.width, Frame.height);
        Ui.Panel(box);
        string title = panel switch
        {
            Panel.Skins => "영혼의 거울", Panel.Rack => "무기 거치대", Panel.Codex => "기록 보관소", Panel.Elder => "대화", Panel.Smith => "대장간",
            Panel.Shop => "상점", Panel.Enchant => "인챈트 제단", Panel.Bag => "가방과 장비", _ => "일시 정지",
        };
        Ui.Label(At(28, 16, 400, 36), title, 26, Ui.Gold);
        if (panel is Panel.Smith or Panel.Shop or Panel.Enchant)
        {
            Ui.Label(At(560, 18, 400, 32), $"골드 {Run.Gold}    마석 가루 {Run.Count("dust")}", 16, Ui.Ink, TextAnchor.MiddleRight);
        }
        if (Ui.Button(At(976, 16, 40, 36), "X")) { GameHud.Instance.Close(); return; }
        switch (panel)
        {
            case Panel.Skins: Skins(); break;
            case Panel.Rack: Rack(); break;
            case Panel.Codex: Codex(); break;
            case Panel.Elder: Elder(); break;
            case Panel.Smith: Smith(); break;
            case Panel.Shop: Shop(); break;
            case Panel.Enchant: Enchanting(); break;
            case Panel.Bag: Bag(); break;
            default: Pause(); break;
        }
    }

    // ───────── 공통 조각 ─────────

    Rect At(float x, float y, float w, float h) => new(box.x + x, box.y + y, w, h);

    void Tabs(params string[] names)
    {
        for (int i = 0; i < names.Length; i++)
            if (Ui.Button(At(28 + i * 134, 60, 126, 34), names[i], true, tab == i)) { tab = i; ClearChoice(); }
    }

    static void List<T>(Rect area, ref Vector2 scroll, IReadOnlyList<T> items, float height, Action<Rect, T> draw)
    {
        var content = new Rect(0, 0, area.width - 18, items.Count * height);
        scroll = GUI.BeginScrollView(area, scroll, content);
        for (int i = 0; i < items.Count; i++)
        {
            var r = new Rect(0, i * height, content.width, height - 4);
            if (r.yMax < scroll.y || r.y > scroll.y + area.height) continue;
            draw(r, items[i]);
        }
        GUI.EndScrollView();
    }

    IEnumerable<Equipment> AllGear => GameData.Slots.Where(s => Run.Worn.ContainsKey(s)).Select(s => Run.Worn[s]).Concat(Run.Bag);
    bool IsWorn(Equipment e) => Run.Worn.Values.Contains(e);

    void GearRow(Rect r, Equipment e)
    {
        string sub = $"{GameData.GradeNames[e.Grade]}  {(e.RuneSlots > 0 ? $"룬 {e.Runes.Count}/{e.RuneSlots}  " : "")}인챈트 {e.Enchants.Count}/{e.EnchantSlots}{(IsWorn(e) ? "  장착 중" : "")}";
        if (Ui.Row(r, e.Icon, e.Name, sub, e.Color, gear == e)) { gear = e; enchant = null; }
    }

    void Detail(float x, float y, float w, Equipment e, float h = 330)
    {
        if (e == null) { Ui.Label(At(x, y, w, 40), "장비를 선택하세요", 16, Ui.Dim); return; }
        Ui.Slot(At(x, y, 64, 64), e.Color);
        Ui.Icon(At(x + 8, y + 8, 48, 48), e.Icon);
        bool slots = e.RuneSlots > 0;
        Ui.Label(At(x + 76, y, w - 76, slots ? 36 : 64), e.Name, 20, e.Color);
        for (int i = 0; i < e.RuneSlots; i++)
        {
            Ui.Slot(At(x + 76 + i * 30, y + 38, 27, 27), i < e.Runes.Count ? GameData.GradeColor(e.Runes[i].grade) : Color.white);
            if (i < e.Runes.Count) Ui.Icon(At(x + 79 + i * 30, y + 41, 21, 21), "icon_rune_" + e.Runes[i].data.id);
        }
        Ui.Label(At(x, y + 74, w, h - 74), e.Describe(), 15, Ui.Ink, TextAnchor.UpperLeft);
    }

    string Cost(string id, int need) => $"{GameData.NameOf(id)} {Run.Count(id)}/{need}";

    // ───────── 시작 마을 ─────────

    void Skins()
    {
        Ui.Label(At(28, 56, 900, 26), "이번 도전에 쓸 스킨을 고르세요. 능력치와 패시브는 도전 내내 적용됩니다.", 15, Ui.Dim);
        for (int i = 0; i < GameData.Skins.Length; i++)
        {
            var s = GameData.Skins[i];
            bool owned = Profile.Current.HasSkin(s.id);
            var card = At(28 + i * 248, 92, 236, 480);
            Ui.Slot(card, Run.Skin == s.id ? new Color(1.3f, 1.1f, .7f) : Color.white);
            var sheet = Art.Texture("hero_" + s.id);
            GUI.color = owned ? Color.white : new Color(.08f, .08f, .1f);
            GUI.DrawTextureWithTexCoords(new Rect(card.x + 54, card.y + 12, 128, 128f * sheet.height / (sheet.width / Art.FrameCount)), sheet, new Rect(0, 0, 1f / Art.FrameCount, 1));
            GUI.color = Color.white;
            Ui.Label(new Rect(card.x, card.y + 164, card.width, 32), s.name, 23, owned ? Ui.Gold : Ui.Dim, TextAnchor.MiddleCenter);
            string text = string.Join("\n", s.stats.Select(v => GameData.Describe(v.stat, v.value)));
            Ui.Label(new Rect(card.x + 16, card.y + 200, card.width - 32, 210), $"{s.desc}\n\n{text}\n\n[{s.passiveName}] {s.passiveDesc}", 14, Ui.Ink, TextAnchor.UpperLeft);
            var b = new Rect(card.x + 24, card.yMax - 52, card.width - 48, 38);
            if (!owned) Ui.Label(new Rect(card.x + 8, card.yMax - 60, card.width - 16, 50), $"{s.unlockText}\n{Profile.Current.Progress(s)} / {s.unlockValue}", 14, Ui.Bad, TextAnchor.MiddleCenter);
            else if (Ui.Button(b, Run.Skin == s.id ? "선택됨" : "선택", Run.Skin != s.id)) game.Prepare(s.id, Run.Weapon.Base);
        }
    }

    void Rack()
    {
        Ui.Label(At(28, 56, 900, 26), "처음 들고 갈 기본 무기를 고르세요. 다른 무기는 도전 중에 만들거나 살 수 있습니다.", 15, Ui.Dim);
        for (int i = 0; i < GameData.Weapons.Length; i++)
        {
            var w = GameData.Weapons[i];
            var card = At(28 + i % 4 * 248, 92 + i / 4 * 246, 236, 236);
            Ui.Slot(card, Run.Weapon.Base == w.id ? new Color(1.3f, 1.1f, .7f) : Color.white);
            Ui.Icon(new Rect(card.x + 12, card.y + 12, 64, 64), "weapon_" + w.id);
            Ui.Label(new Rect(card.x + 84, card.y + 14, 146, 28), w.name, 21, Ui.Gold);
            Ui.Label(new Rect(card.x + 84, card.y + 42, 146, 36), $"피해 {w.damage}\n간격 {w.interval:0.##}초", 13, Ui.Ink);
            Ui.Label(new Rect(card.x + 14, card.y + 84, card.width - 28, 100), $"{w.desc}\n\n{w.skillName}: {w.skillDesc}", 14, Ui.Ink, TextAnchor.UpperLeft);
            if (Ui.Button(new Rect(card.x + 24, card.yMax - 46, card.width - 48, 34), Run.Weapon.Base == w.id ? "선택됨" : "선택", Run.Weapon.Base != w.id)) game.Prepare(Run.Skin, w.id);
        }
    }

    void Codex()
    {
        Tabs("몬스터", "수집품", "제작법", "기록");
        var p = Profile.Current;
        var area = At(28, 106, 984, 470);
        switch (tab)
        {
            case 0:
                List(area, ref scrollA, GameData.Monsters, 54, (r, m) =>
                {
                    int kills = p.KillsOf(m.id);
                    string rank = m.IsBoss ? "보스" : m.IsElite ? "정예" : "일반";
                    string drop = string.IsNullOrEmpty(m.drop) ? "" : $"   전리품: {GameData.NameOf(m.drop)}";
                    Ui.Line(r, kills > 0 ? "icon_skull" : "icon_unknown", kills > 0 ? m.name : "???", kills > 0 ? $"{rank}   처치 {kills}{drop}" : "아직 만나지 못했습니다", kills > 0 ? Ui.Ink : Ui.Dim);
                });
                break;
            case 1:
                var all = GameData.Items.Select(i => (i.id, icon: "icon_" + i.id, i.name, i.desc, color: GameData.GradeColor(i.grade)))
                    .Concat(GameData.Runes.Select(x => (x.id, icon: "icon_rune_" + x.id, x.name, x.desc, color: GameData.Hex(x.color)))).ToList();
                List(area, ref scrollA, all, 54, (r, i) =>
                {
                    bool found = p.items.Contains(i.id);
                    Ui.Line(r, found ? i.icon : "icon_unknown", found ? i.name : "???", found ? i.desc : "아직 얻지 못했습니다", found ? i.color : Ui.Dim);
                });
                break;
            case 2:
                List(area, ref scrollA, GameData.Recipes, 54, (r, x) =>
                {
                    bool found = p.recipes.Contains(x.Id);
                    var sample = new Equipment { Base = x.Base, Slot = x.Slot, Grade = x.Grade, Region = x.Region };
                    Ui.Line(r, found ? sample.Icon : "icon_unknown", found ? sample.Name : "???", found ? string.Join("   ", x.Costs.Select(c => $"{GameData.NameOf(c.id)} x{c.count}")) : "재료를 얻으면 발견합니다", found ? sample.Color : Ui.Dim);
                });
                break;
            default:
                Ui.Label(area, $"도전 횟수: {p.runs}\n클리어: {p.clears}\n가장 멀리 간 지역: {GameData.Regions[p.bestRegion].name}\n처치한 몬스터: {p.kills}\n처치한 보스: {p.bosses}\n제작한 룬 무기: {p.runecrafts}\n해금한 스킨: {p.skins.Count} / {GameData.Skins.Length}\n발견한 제작법: {p.recipes.Count} / {GameData.Recipes.Count}",
                    19, Ui.Ink, TextAnchor.UpperLeft);
                break;
        }
    }

    void Elder()
    {
        if (game.Phase == Phase.Home)
        {
            Ui.Label(At(60, 90, 900, 300),
                "또 왔군. 저주는 여섯 땅에 뿌리내렸네.\n\n한 지역에서 다섯 길을 뚫으면 마을이 나올 걸세. 거기서 장비를 벼리고 그 땅의 주인에게 도전하게.\n\n마석은 팔아도 되고, 가루로 빻아 인챈트에 써도 되네. 룬은 무기의 싸우는 방식 자체를 바꾸지. 금이 간 벽을 보거든 한번 쳐 보게나.\n\n쓰러지면 가진 것은 모두 잃네. 하지만 자네가 알아낸 것은 남을 걸세.",
                18, Ui.Ink, TextAnchor.UpperLeft);
            return;
        }
        var region = Run.RegionData;
        var boss = GameData.Monster(region.boss);
        Ui.Label(At(60, 90, 900, 130), $"{region.story}\n\n문 너머에는 {boss.name}이(가) 기다리고 있네. 몸이 번쩍이면 곧 공격이 온다는 뜻이야.", 18, Ui.Ink, TextAnchor.UpperLeft);

        const int need = 4;
        string want = GameData.Monster(region.monsters[Run.Region % 3]).drop;
        Ui.Slot(At(60, 250, 900, 190), Color.white);
        Ui.Label(At(84, 264, 850, 30), "부탁: 마을을 지킬 부적", 20, Ui.Gold);
        if (Run.QuestDone) { Ui.Label(At(84, 304, 850, 60), "고맙네. 그 룬이 자네를 지켜 주길.", 17, Ui.Good); return; }
        Ui.Icon(At(84, 306, 48, 48), GameData.IconOf(want));
        Ui.Label(At(144, 304, 780, 52), $"{Cost(want, need)}\n보상: 이 지역의 룬 하나와 치유 물약", 16, Ui.Ink);
        if (Ui.Button(At(84, 378, 200, 42), "건네준다", Run.Count(want) >= need) && Run.Spend(want, need))
        {
            Run.QuestDone = true;
            Loot.Give(Drops.Rune(1, true), 1);
            Loot.Give("potion", 1);
        }
    }

    // ───────── 대장간 ─────────

    void Smith()
    {
        Tabs("장비 제작", "룬 조합", "강화");
        if (tab == 0) Crafting();
        else if (tab == 1) Combining();
        else Upgrading();
    }

    void Crafting()
    {
        for (int i = 0; i < GameData.Slots.Length; i++)
            if (Ui.Button(At(28 + i * 84, 104, 78, 30), GameData.SlotNames[i], true, slot == i, 14)) { slot = i; recipe = null; scrollA = Vector2.zero; }
        var known = GameData.Recipes.Where(r => r.Slot == GameData.Slots[slot] && Profile.Current.recipes.Contains(r.Id)).OrderByDescending(r => r.Region).ToList();
        if (known.Count == 0) Ui.Label(At(28, 150, 480, 60), "아직 발견한 제작법이 없습니다. 재료를 얻으면 제작법이 열립니다.", 15, Ui.Dim);
        List(At(28, 142, 500, 436), ref scrollA, known, 54, (r, x) =>
        {
            var e = new Equipment { Base = x.Base, Slot = x.Slot, Grade = x.Grade, Region = x.Region };
            if (Ui.Row(r, e.Icon, e.Name, $"{GameData.GradeNames[x.Grade]}{(Run.CanCraft(x) ? "   제작 가능" : "")}", e.Color, recipe == x)) recipe = x;
        });
        if (recipe == null) { Ui.Label(At(556, 110, 450, 40), "제작할 장비를 선택하세요", 16, Ui.Dim); return; }
        var preview = new Equipment { Base = recipe.Base, Slot = recipe.Slot, Grade = recipe.Grade, Region = recipe.Region };
        Detail(556, 108, 456, preview, 250);
        if (recipe.Grade > 0) Ui.Label(At(556, 340, 456, 24), $"무작위 추가 옵션 {recipe.Grade}개   15% 확률로 등급 상승", 14, Ui.Dim);
        float y = 372;
        foreach (var c in recipe.Costs)
        {
            Ui.Icon(At(556, y, 28, 28), GameData.IconOf(c.id));
            Ui.Label(At(592, y, 400, 28), Cost(c.id, c.count), 16, Run.Count(c.id) >= c.count ? Ui.Good : Ui.Bad);
            y += 32;
        }
        Ui.Icon(At(556, y, 28, 28), "icon_gold");
        Ui.Label(At(592, y, 400, 28), $"골드 {Run.Gold}/{recipe.Gold}", 16, Run.Gold >= recipe.Gold ? Ui.Good : Ui.Bad);
        if (Ui.Button(At(556, 520, 456, 48), "제작", Run.CanCraft(recipe)))
        {
            var made = Run.Craft(recipe);
            Sound.Play("forge");
            GameHud.Toast($"{GameData.GradeNames[made.Grade]} {made.Name} 제작 완료. 가방에 넣었습니다", made.Color);
        }
    }

    void Combining()
    {
        Ui.Label(At(28, 102, 300, 26), "1. 기본 무기", 16, Ui.Gold);
        List(At(28, 130, 330, 448), ref scrollA, AllGear.Where(e => e.Slot == "weapon").ToList(), 54, GearRow);
        Ui.Label(At(372, 102, 300, 26), "2. 룬", 16, Ui.Gold);
        var runes = Run.Items.Keys.Where(GameData.IsRune).OrderByDescending(k => GameData.ParseRune(k).grade).ToList();
        if (runes.Count == 0) Ui.Label(At(372, 134, 300, 50), "가진 룬이 없습니다", 15, Ui.Dim);
        List(At(372, 130, 300, 448), ref scrollB, runes, 54, (r, k) =>
        {
            var (kind, level) = GameData.ParseRune(k);
            string problem = gear?.RuneProblem(kind.id, level);
            if (Ui.Row(r, GameData.IconOf(k), $"{GameData.NameOf(k)} x{Run.Count(k)}", gear == null ? "" : problem == null ? gear.RuneGrade(kind.id) >= 0 ? "높은 등급으로 교체" : "조합 가능" : "조합 불가", GameData.ColorOf(k), rune == k)) rune = k;
        });
        Ui.Label(At(690, 102, 300, 26), "3. 결과 미리보기", 16, Ui.Gold);
        if (gear == null || rune == null || Run.Count(rune) == 0) { Ui.Label(At(690, 134, 320, 50), "무기와 룬을 고르면 결과를 볼 수 있습니다", 15, Ui.Dim); return; }
        var (data, grade) = GameData.ParseRune(rune);
        string why = gear.RuneProblem(data.id, grade);
        if (why != null) { Ui.Label(At(690, 134, 320, 90), why, 16, Ui.Bad); return; }
        Detail(690, 134, 322, gear.WithRune(data.id, grade), 370);
        if (Ui.Button(At(690, 520, 322, 48), "룬을 소비하고 제작"))
        {
            gear = Run.CombineRune(gear, rune);
            Sound.Play("enchant");
            rune = null;
            game.Player.Refresh();
            GameHud.Toast($"{gear.Name} 완성", GameData.Hex(data.color));
        }
    }

    void Upgrading()
    {
        List(At(28, 106, 500, 472), ref scrollA, AllGear.ToList(), 54, GearRow);
        Detail(556, 108, 456, gear);
        if (gear == null) return;
        if (gear.Plus >= RunState.MaxPlus) { Ui.Label(At(556, 480, 456, 40), "더 강화할 수 없습니다", 16, Ui.Dim); return; }
        var c = Run.UpgradeCost(gear);
        string hearts = c.hearts > 0 ? "   " + Cost("demon_heart", c.hearts) : "";
        Ui.Label(At(556, 462, 456, 50), $"기본 능력치 +8%\n골드 {Run.Gold}/{c.gold}   {Cost(c.ore, c.ores)}{hearts}", 15, Run.CanUpgrade(gear) ? Ui.Good : Ui.Bad);
        if (Ui.Button(At(556, 520, 456, 48), $"+{gear.Plus + 1} 강화", Run.CanUpgrade(gear)) && Run.Upgrade(gear))
        {
            Sound.Play("forge", null, 1, 1.1f);
            game.Player.Refresh();
        }
    }

    // ───────── 상점 ─────────

    void Shop()
    {
        Tabs("구매", "판매", "마석");
        switch (tab)
        {
            case 0: Buying(); break;
            case 1:
                var goods = Run.Items.Keys.Where(k => k != "dust" && !k.StartsWith("stone")).ToList();
                Selling(goods, false);
                List(At(530, 106, 482, 472), ref scrollB, Run.Bag, 54, (r, e) =>
                {
                    Ui.Line(new Rect(r.x, r.y, r.width - 120, r.height), e.Icon, e.Name, GameData.GradeNames[e.Grade], e.Color);
                    if (Ui.Button(new Rect(r.xMax - 114, r.y + 6, 110, r.height - 12), $"{e.Price} 판매", true, false, 14)) pending = () => Sell(() => Run.Sell(e));
                });
                Flush();
                break;
            default: Stones(true); break;
        }
    }

    // 목록을 그리는 도중에 목록이 바뀌지 않도록 행동을 뒤로 미룬다.
    Action pending;

    static void Sell(Action sell)
    {
        Sound.Play("coin");
        sell();
    }

    void Crush(string stone, int count)
    {
        Sound.Play("shatter");
        Run.Dismantle(stone, count);
    }

    void Flush()
    {
        pending?.Invoke();
        pending = null;
    }

    void Buying()
    {
        float y = 106;
        int potion = 25 + Run.Region * 15;
        Offer(ref y, "icon_potion", "치유 물약", "최대 체력의 40% 회복", potion, () => Loot.Give("potion", 1));
        var r = At(28, y, 984, 50);
        Ui.Line(r, "icon_herb", "치유 물약 조제", $"{Cost("herb", 3)}  (골드 없이 조제)", Ui.Ink);
        if (Ui.Button(new Rect(r.xMax - 150, r.y + 6, 140, 38), "조제", Run.Count("herb") >= 3) && Run.Spend("herb", 3)) Loot.Give("potion", 1);
        y += 54;
        Offer(ref y, "icon_rune_fire", "봉인된 룬", "이 지역에서 나오는 룬 하나를 무작위로 얻는다", 120 + Run.Region * 90, () => Loot.Give(Drops.Rune(0), 1));
        string ore = Run.RegionData.ore;
        Offer(ref y, "icon_" + ore, GameData.NameOf(ore) + " x3", "이 지역 장비의 제작 재료", GameData.PriceOf(ore) * 9, () => Loot.Give(ore, 3));
        Ui.Label(At(28, y + 4, 600, 26), "기본 무기", 16, Ui.Gold);
        y += 34;
        for (int i = 0; i < GameData.Weapons.Length; i++)
        {
            var w = GameData.Weapons[i];
            var card = At(28 + i % 4 * 247, y + i / 4 * 96, 240, 90);
            Ui.Line(new Rect(card.x, card.y, card.width, 48), "weapon_" + w.id, w.name, w.desc, Ui.Ink);
            if (Ui.Button(new Rect(card.x, card.y + 50, card.width, 34), "40 골드", Run.Gold >= 40, false, 14))
            {
                Sound.Play("coin");
                Run.Gold -= 40;
                Run.Bag.Add(Equipment.Basic(w.id));
                GameHud.Toast($"{w.name} 구매", Ui.Gold);
            }
        }
    }

    void Offer(ref float y, string icon, string name, string desc, int price, Action give)
    {
        var r = At(28, y, 984, 50);
        Ui.Line(r, icon, name, desc, Ui.Ink);
        if (Ui.Button(new Rect(r.xMax - 150, r.y + 6, 140, 38), $"{price} 골드", Run.Gold >= price)) { Sound.Play("coin"); Run.Gold -= price; give(); }
        y += 54;
    }

    void Selling(List<string> goods, bool wide)
    {
        if (goods.Count == 0) Ui.Label(At(28, 110, 400, 40), "팔 물건이 없습니다", 15, Ui.Dim);
        List(At(28, 106, wide ? 984 : 490, 472), ref scrollA, goods, 54, (r, k) =>
        {
            int n = Run.Count(k), price = GameData.PriceOf(k);
            Ui.Line(new Rect(r.x, r.y, r.width - 170, r.height), GameData.IconOf(k), $"{GameData.NameOf(k)} x{n}", $"개당 {price} 골드", GameData.ColorOf(k));
            if (Ui.Button(new Rect(r.xMax - 164, r.y + 6, 78, r.height - 12), "1개", true, false, 14)) pending = () => Sell(() => Run.Sell(k, 1));
            if (Ui.Button(new Rect(r.xMax - 82, r.y + 6, 78, r.height - 12), "모두", true, false, 14)) pending = () => Sell(() => Run.Sell(k, n));
        });
    }

    // 마석은 팔아서 골드로 바꾸거나 분해해서 가루로 만든다. 둘 중 하나만 고를 수 있다.
    void Stones(bool canSell)
    {
        Ui.Label(At(28, 104, 900, 26), canSell ? "팔면 골드, 분해하면 인챈트에 쓰는 마석 가루를 얻습니다." : "마석을 분해해 인챈트에 쓸 가루를 얻습니다.", 15, Ui.Dim);
        var stones = GameData.Items.Where(i => i.kind == "stone" && Run.Count(i.id) > 0).ToList();
        if (stones.Count == 0) Ui.Label(At(28, 140, 400, 40), "가진 마석이 없습니다", 15, Ui.Dim);
        float y = 136;
        foreach (var s in stones)
        {
            int n = Run.Count(s.id);
            var r = At(28, y, 984, 58);
            Ui.Line(r, "icon_" + s.id, $"{s.name} x{n}", $"{s.gold} 골드  또는  가루 {s.dust}", GameData.GradeColor(s.grade));
            float x = r.xMax - 10;
            if (Ui.Button(new Rect(x - 130, r.y + 10, 130, 38), $"모두 분해 +{s.dust * n}", true, false, 14)) pending = () => Crush(s.id, n);
            if (Ui.Button(new Rect(x - 246, r.y + 10, 110, 38), $"분해 +{s.dust}", true, false, 14)) pending = () => Crush(s.id, 1);
            if (canSell)
            {
                if (Ui.Button(new Rect(x - 396, r.y + 10, 130, 38), $"모두 판매 +{s.gold * n}", true, false, 14)) pending = () => Sell(() => Run.Sell(s.id, n));
                if (Ui.Button(new Rect(x - 512, r.y + 10, 110, 38), $"판매 +{s.gold}", true, false, 14)) pending = () => Sell(() => Run.Sell(s.id, 1));
            }
            y += 64;
        }
        Flush();
    }

    // ───────── 인챈트 ─────────

    void Enchanting()
    {
        Tabs("장비 인챈트", "마석 분해");
        if (tab == 1) { Stones(false); return; }
        List(At(28, 106, 330, 472), ref scrollA, AllGear.ToList(), 54, GearRow);
        List(At(372, 106, 300, 472), ref scrollB, GameData.Enchants, 54, (r, e) =>
        {
            float value = e.value * (1 + (gear?.Grade ?? 0) * .35f);
            if (Ui.Row(r, "icon_dust", e.name, GameData.Describe(e.stat, value), Ui.Ink, enchant == e)) enchant = e;
        });
        Detail(690, 108, 322, gear, 380);
        if (gear == null || enchant == null) return;
        bool room = gear.Enchants.Count < gear.EnchantSlots;
        int cost = gear.EnchantCost(enchant);
        Ui.Label(At(690, 486, 322, 28), room ? $"마석 가루 {Run.Count("dust")}/{cost}" : "인챈트 칸이 가득 찼습니다", 15, room && Run.Count("dust") >= cost ? Ui.Good : Ui.Bad);
        if (Ui.Button(At(690, 520, 322, 48), "인챈트", room && Run.Count("dust") >= cost) && Run.Enchant(gear, enchant))
        {
            Sound.Play("enchant", null, 1, 1.12f);
            game.Player.Refresh();
            GameHud.Toast($"{gear.Name}: {enchant.name}", Ui.Gold);
        }
    }

    // ───────── 가방 ─────────

    void Bag()
    {
        Tabs("장비", "재료", "능력치");
        if (tab == 1)
        {
            var keys = Run.Items.Keys.OrderBy(k => GameData.IsRune(k) ? 0 : 1).ToList();
            List(At(28, 106, 500, 472), ref scrollA, keys, 54, (r, k) =>
            {
                if (Ui.Row(r, GameData.IconOf(k), $"{GameData.NameOf(k)} x{Run.Count(k)}", "", GameData.ColorOf(k), item == k)) item = k;
            });
            if (item == null || Run.Count(item) == 0) return;
            Ui.Icon(At(556, 108, 64, 64), GameData.IconOf(item));
            Ui.Label(At(632, 108, 380, 64), GameData.NameOf(item), 21, GameData.ColorOf(item));
            Ui.Label(At(556, 186, 456, 200), GameData.IsRune(item) ? GameData.ParseRune(item).rune.desc : GameData.Item(item).desc, 16, Ui.Ink, TextAnchor.UpperLeft);
            return;
        }
        if (tab == 2) { StatSheet(); return; }
        List(At(28, 106, 500, 472), ref scrollA, AllGear.ToList(), 54, GearRow);
        Detail(556, 108, 456, gear, 390);
        if (gear == null || IsWorn(gear)) return;
        if (Ui.Button(At(556, 520, 300, 48), "장착")) { Sound.Play("equip"); Run.Wear(gear); game.Player.Refresh(); }
        if (Ui.Button(At(868, 520, 144, 48), "버리기")) { Run.Bag.Remove(gear); gear = null; }
    }

    void StatSheet()
    {
        var p = game.Player;
        var c = p.Combat;
        static string Bonus(float v) => $"+{v * 100:0.#}%";

        float y = StatBlock(40, 108, "공격",
            ("공격력", $"{c.AttackPower:0.#}"), ("주는 피해", Bonus(c.DamageDealt - 1)),
            ("치명타 확률", $"{c.CritChance * 100:0.#}%"), ("치명타 피해", $"{c.CritDamage * 100:0.#}%"),
            ("공격 속도", Bonus(p.Stats["aspd"])), ("흡혈", $"{c.Leech * 100:0.#}%"));
        // 무기 종류와 룬 속성이 맞을 때만 '주는 피해'에 더해지는 보너스
        string[] kinds = { "melee", "ranged", "magic", "fire", "ice", "lightning", "poison", "dark" };
        var extra = kinds.Where(s => p.Stats[s] > 0).Select(s => (GameData.StatName(s), Bonus(p.Stats[s]))).ToArray();
        if (extra.Length > 0) StatBlock(40, y, "무기 종류와 룬 속성별 보너스", extra);

        y = StatBlock(540, 108, "방어",
            ("체력", $"{Mathf.CeilToInt(p.Health.Current)} / {Mathf.CeilToInt(p.Health.Max)}"), ("방어력", $"{p.Stats["def"]:0.#}"), ("받는 피해 감소", $"{p.Reduction * 100:0.#}%"));
        y = StatBlock(540, y, "기타",
            ("마나", $"{p.Mana:0} / {p.MaxMana:0}"), ("초당 마나 회복", $"{p.ManaRegen:0.#}"),
            ("이동 속도", Bonus(p.Stats["move"])), ("대시 재사용 감소", $"{p.DashSaving * 100:0.#}%"));
        Ui.Label(At(540, y, 460, 26), $"{p.SkinData.name} - {p.SkinData.passiveName}", 17, Ui.Gold);
        Ui.Label(At(540, y + 28, 460, 60), p.SkinData.passiveDesc, 15, Ui.Ink, TextAnchor.UpperLeft);
    }

    /// 제목 아래에 이름과 값을 한 줄씩 적고, 다음 묶음이 시작할 높이를 돌려준다.
    float StatBlock(float x, float y, string title, params (string name, string value)[] rows)
    {
        Ui.Label(At(x, y, 460, 26), title, 17, Ui.Gold);
        Ui.Fill(At(x, y + 27, 460, 1), new Color(1, .82f, .42f, .35f));
        y += 30;
        foreach (var (name, value) in rows)
        {
            Ui.Label(At(x, y, 300, 25), name, 16, Ui.Ink);
            Ui.Label(At(x + 200, y, 260, 25), value, 16, Color.white, TextAnchor.MiddleRight);
            y += 25;
        }
        return y + 12;
    }

    void Pause()
    {
        Ui.Label(At(60, 100, 920, 230), "A/D 이동   Space 점프(공중에서 한 번 더)   S+Space 발판 아래로   W/S 사다리 (계단은 W를 누른 채 걷기)   Shift 대시\n\nJ 또는 좌클릭 공격 (누르고 있으면 연속, 활은 힘을 모았다가 놓으면 발사)\n마우스 커서가 있는 쪽을 공격. 근접 무기는 위, 아래, 왼쪽, 오른쪽\n\nK 또는 우클릭 무기 스킬   Q 물약   F 상호작용   E 가방", 18, Ui.Ink, TextAnchor.UpperCenter);
        if (Ui.Button(At(400, 370, 240, 50), "계속하기")) GameHud.Instance.Close();
        if (game.Phase != Phase.Home && Ui.Button(At(400, 436, 240, 50), "도전 포기"))
        {
            GameHud.Instance.Close();
            game.PlayerDied();
        }
        Sound.Effects = Ui.Slider(At(300, 508, 440, 26), "효과음", Sound.Effects);
        Sound.Music = Ui.Slider(At(300, 542, 440, 26), "배경 음악", Sound.Music);
    }
}
