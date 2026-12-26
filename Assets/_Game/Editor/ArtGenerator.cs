using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Look = CreatureArt.Look;
using Random = System.Random;

/// 게임에 쓰는 도트 그림을 모두 그려 Resources/Art 에 PNG로 저장한다.
/// 직접 그린 그림으로 바꿀 때는 같은 이름의 PNG를 덮어쓰면 된다. 이 메뉴를 다시 실행하면 그 그림도 덮어쓴다.
public static class ArtGenerator
{
    const string Folder = "Assets/_Game/Resources/Art/";
    static readonly Color Dark = new(.05f, .035f, .09f), Wood = new(.33f, .21f, .15f), Iron = new(.5f, .53f, .62f), Stone = new(.34f, .34f, .41f), Gold = new(.8f, .58f, .25f);

    [MenuItem("Game/도트 그림 다시 만들기 (기존 그림 덮어씀)")]
    static void Menu()
    {
        if (EditorUtility.DisplayDialog("도트 그림", "Resources/Art 의 그림을 모두 다시 만듭니다. 직접 바꾼 그림도 덮어씁니다.", "만들기", "취소")) Generate();
    }

    public static void Generate()
    {
        Directory.CreateDirectory(Folder);
        GameData.Load();
        Creatures();
        Weapons();
        Icons();
        Effects();
        foreach (var r in GameData.Regions) { Terrain(r); Background(r); }
        Props();
        Traps();
        Interface();
        AssetDatabase.Refresh();
    }

    static void Save(string name, PixelCanvas c) => File.WriteAllBytes(Folder + name + ".png", c.Png());

    static void Draw(string name, int w, int h, Action<PixelCanvas> paint, bool outline = true)
    {
        var c = new PixelCanvas(w, h);
        paint(c);
        if (outline) c.Outline(Dark);
        Save(name, c);
    }

    static Color C(string hex) => GameData.Hex(hex);
    static Color Mul(Color c, float f) => new(c.r * f, c.g * f, c.b * f, 1);
    static Vector2 V(float x, float y) => new(x, y);

    // ───────── 캐릭터 ─────────

    static void Creatures()
    {
        var bone = C("D8D4C0"); var skin = C("D8A888"); var green = C("6E8A5A"); var stone = C("7A7A86");
        var looks = new List<Look>
        {
            L("hero_warrior", "human", "plate helm cape glow", skin, "33364A", "6E7890", "D02038"),
            L("hero_archer", "human", "hood cape", skin, "2F4438", "6A4A30", "5E8A40"),
            L("hero_mage", "human", "robe hat cape glow", skin, "2C2A5E", "5A4E80", "58B8F0"),
            L("hero_assassin", "human", "hood mask cape glow", skin, "282531", "545064", "B01C38"),
            L("npc_elder", "human", "robe beard hood", skin, "5A5266", "6A5A4A", "B09858"),
            L("npc_smith", "human", "beard", skin, "6A4630", "4A4A52", "D07030", 1.05f, 1.35f),
            L("npc_merchant", "human", "robe feather", skin, "6E3E5A", "5A3E30", "E0B050"),
            L("npc_witch", "human", "robe hat glow", C("B8C0A0"), "3A2A56", "4A3A5A", "B070F0"),

            L("monster_wolf", "beast", "mane", C("5E5668"), "3A3344", "2A2430", "B080F0", .95f, 1, 44, 32),
            L("monster_hunter", "human", "hood bow faceless glow", C("8A9A78"), "44503A", "5A4A38", "B0E060"),
            L("monster_spider", "spider", "", C("4A4058"), "4A4058", "D8D0B0", "8BE04A", 1, 1, 44, 28),
            L("monster_warden", "human", "branches cracks glow", C("6A5238"), "57482F", "4A3A28", "80C050", 1.35f, 1.45f, 64, 60),
            L("monster_treant", "human", "branches cracks glow beard", C("5E4630"), "4E3C28", "3E2E20", "A0D040", 2.05f, 1.55f, 104, 92),
            L("monster_miner", "human", "pick helm glow small", C("9AA08A"), "5A4A3A", "8A7A58", "FFB060"),
            L("monster_cavebat", "bat", "", C("5A4460"), "7A4A78", "000000", "FFB0FF", 1, 1, 34, 28),
            L("monster_crystalling", "human", "cracks glow small", C("4A7080"), "3E5A68", "5AA0A8", "60E0E0", .9f, 1.7f, 40, 34),
            L("monster_overseer", "human", "plate helm bomb glow", C("A08068"), "5A3A28", "7A6A5A", "FF9040", 1.3f, 1.3f, 54, 50),
            L("monster_titan", "human", "plate helm cracks glow", C("5A5A66"), "44444E", "5E5E6C", "FF9030", 2.3f, 1.6f, 100, 90),
            L("monster_skeleton", "human", "bone sword glow", bone, "5A3A3A", "A0A8B0", "FF6060"),
            L("monster_wraith", "ghost", "", C("C8E0D0"), "44606A", "000000", "80F0C0", 1, 1, 40, 36),
            L("monster_bonearcher", "human", "bone hood bow glow", bone, "3E4A5A", "6A6A72", "A0F0E0"),
            L("monster_deathknight", "human", "plate helm cape greatsword glow", bone, "2E3440", "5A6A74", "50C898", 1.35f, 1.15f, 76, 60),
            L("monster_lich", "human", "bone robe crown scythe cape glow", bone, "2E3A48", "8AA0A0", "40B088", 2f, 1.05f, 110, 88),
            L("monster_guardian", "human", "plate helm sword glow", stone, "6A5A38", "A08A50", "FFD060", 1.1f, 1.25f, 48, 44),
            L("monster_runepriest", "human", "robe hood staff faceless glow", stone, "4A5A6A", "8A7A50", "60D0FF", 1.05f, 1, 48, 44),
            L("monster_gargoyle", "human", "wings horns glow small", stone, "5E5E6A", "8A8A94", "FFD060", .9f, 1.15f, 46, 42),
            L("monster_sentinel", "human", "plate helm cracks glow", C("8A7448"), "6A5834", "B09450", "FFC040", 1.45f, 1.6f, 60, 58),
            L("monster_dragon", "beast", "wings horns mane glow", C("8A3A2A"), "5A2420", "D8C090", "FFB040", 2.4f, 1, 140, 96),
            L("monster_gazer", "eye", "", C("6A3A78"), "5A2E68", "000000", "E060FF", 1, 1, 36, 36),
            L("monster_crawler", "crawler", "", C("6E3452"), "8A4468", "000000", "FFB0D0", 1, 1, 50, 38),
            L("monster_stalker", "human", "hood mask cape sword glow faceless", C("4A3E68"), "2A2240", "7A6AA8", "8060F0", 1.05f, .9f, 48, 44),
            L("monster_devourer", "beast", "mane flame glow", C("3E2A56"), "7A3AA0", "C8A8E0", "D060FF", 1.6f, 1.1f, 72, 52),
            L("monster_watcher", "eye", "many", C("5A2A6A"), "4A2058", "000000", "F050E0", 2.7f, 1, 72, 84),
            L("monster_hellhound", "beast", "mane flame glow", C("4A2A28"), "FF6A30", "D8B8A0", "FF7A30", 1, 1, 46, 34),
            L("monster_demon", "human", "horns sword glow plate", C("A03A34"), "3E2428", "6A4A4A", "FFB040", 1.1f, 1.2f, 50, 44),
            L("monster_pyromancer", "human", "robe hood staff faceless glow", C("A05040"), "5A2020", "8A4A30", "FF9030", 1.05f, 1, 48, 44),
            L("monster_demonknight", "human", "plate horns wings greatsword glow", C("7A2A2A"), "3A1A20", "54424E", "FF5030", 1.4f, 1.2f, 84, 64),
            L("monster_demonking", "human", "plate horns wings crown cape greatsword glow", C("9A2A2E"), "3A1222", "4A3A48", "D02838", 2.2f, 1.15f, 132, 98),
        };
        foreach (var k in looks) File.WriteAllBytes(Folder + k.Name + ".png", CreatureArt.Sheet(k));
        foreach (var k in looks.Where(x => x.Name.StartsWith("monster_")))
        {
            var data = GameData.Monster(k.Name["monster_".Length..]);
            foreach (var act in Moves.For(data)) File.WriteAllBytes(Folder + Moves.Sheet(data.id, act) + ".png", CreatureArt.AttackSheet(k, act));
        }
        foreach (var k in looks.Where(x => x.Name.StartsWith("hero_")).ToList())
        {
            foreach (bool lower in new[] { false, true })
            {
                string part = k.Name + (lower ? "_lower" : "_upper");
                Draw(part, 9, 12, c => CreatureArt.ArmPart(c, k, lower), false);
                Draw(part + "_line", 9, 12, c => CreatureArt.ArmPart(c, k, lower));
            }
            k.Features += " armless";
            File.WriteAllBytes(Folder + k.Name + "_body.png", CreatureArt.Sheet(k, Art.HeroFrameCount));
        }
        File.WriteAllText("Assets/_Game/Resources/Data/herorig.json", JsonUtility.ToJson(new RigFile { shoulders = CreatureArt.Shoulders() }));
    }

    [Serializable] class RigFile { public Vector2[] shoulders; }

    static Look L(string name, string shape, string features, Color skin, string cloth, string metal, string glow, float size = 1, float bulk = 1, int w = 44, int h = 42) =>
        new() { Name = name, Shape = shape, Features = features, Skin = skin, Cloth = C(cloth), Metal = C(metal), Glow = C(glow), Size = size, Bulk = bulk, W = w, H = h };

    // ───────── 무기: 위로 세운 그림. _glow는 룬 색을 입힐 날 부분 ─────────

    static void Weapons()
    {
        Weapon("sword", 13, 32, (c, g) => { Blade(c, 6.5f, 9, 30, 1.7f, g); if (!g) { c.Limb(V(2.5f, 8.5f), V(10.5f, 8.5f), 1, 1, Gold); c.Limb(V(6.5f, 2), V(6.5f, 7), 1.1f, 1.1f, Wood); c.Ball(6.5f, 2, 1.5f, 1.5f, Gold); } });
        Weapon("greatsword", 17, 46, (c, g) => { Blade(c, 8.5f, 12, 43, 3.4f, g); if (!g) { c.Limb(V(2.5f, 11), V(14.5f, 11), 1.4f, 1.4f, Iron); c.Limb(V(8.5f, 2), V(8.5f, 10), 1.3f, 1.3f, Wood); c.Ball(8.5f, 2.2f, 1.9f, 1.9f, Iron); } });
        Weapon("dagger", 11, 19, (c, g) => { Blade(c, 5.5f, 7, 17, 1.4f, g); if (!g) { c.Limb(V(2.5f, 6.5f), V(8.5f, 6.5f), .9f, .9f, Gold); c.Limb(V(5.5f, 2), V(5.5f, 5.5f), 1, 1, Wood); } });
        Weapon("spear", 13, 52, (c, g) => { if (!g) { c.Limb(V(6.5f, 1), V(6.5f, 40), 1, 1, Wood); c.Limb(V(4, 39), V(9, 39), 1, 1, Gold); } c.Poly(g ? Color.white : Iron, V(6.5f, 51), V(3, 43), V(5, 39), V(8, 39), V(10, 43)); });
        void Bow(PixelCanvas c, bool g, bool cord)
        {
            for (int i = -7; i < 7; i++)
            {
                Vector2 P(int k) => V(12.5f - k * k * .16f, 17 + k * 2.1f);
                if (!g || Mathf.Abs(i) > 3) c.Limb(P(i), P(i + 1), 1.2f, 1.2f, g ? Color.white : Wood);
            }
            if (g) return;
            c.Limb(V(12.5f, 14), V(12.5f, 20), 1.6f, 1.6f, Mul(Wood, .7f));
            if (cord) for (int y = 3; y < 32; y++) c.Set(4, y, new Color(.8f, .78f, .7f));
        }
        Weapon("bow", 17, 34, (c, g) => Bow(c, g, true));
        Draw("weapon_bow_held", 17, 34, c => Bow(c, false, false)); // 손에 들었을 때의 시위는 HeroRig가 그린다.
        Weapon("crossbow", 25, 21, (c, g) =>
        {
            for (int i = -4; i < 4; i++) c.Limb(V(18 - i * i * .3f, 10.5f + i * 2.2f), V(18 - (i + 1) * (i + 1) * .3f, 10.5f + (i + 1) * 2.2f), 1.1f, 1.1f, g ? Color.white : Iron);
            if (g) return;
            c.Limb(V(3, 9), V(20, 10.5f), 1.7f, 1.5f, Wood);
            c.Limb(V(8, 9), V(7, 5), 1.2f, 1, Wood);
        });
        Weapon("staff", 15, 46, (c, g) => { if (!g) { c.Limb(V(7.5f, 1), V(7.5f, 34), 1.1f, 1.1f, Wood); c.Limb(V(7.5f, 34), V(3, 40), 1.2f, .7f, Wood); c.Limb(V(7.5f, 34), V(12, 40), 1.2f, .7f, Wood); } c.Ball(7.5f, 40, 3.2f, 3.4f, g ? Color.white : C("9C7BE0")); });
        Weapon("tome", 21, 19, (c, g) =>
        {
            if (!g) { c.Poly(C("4A3A6A"), V(1, 3), V(10, 1.5f), V(10, 15), V(1, 17)); c.Poly(C("4A3A6A"), V(20, 3), V(11, 1.5f), V(11, 15), V(20, 17)); c.Poly(C("E0D6B8"), V(3, 5), V(10, 3.5f), V(10, 15.5f), V(3, 17.5f)); c.Poly(C("D0C6A8"), V(18, 5), V(11, 3.5f), V(11, 15.5f), V(18, 17.5f)); }
            else for (int i = 0; i < 4; i++) { c.Flat(5, 6 + i * 3, 4, 1, Color.white); c.Flat(13, 6 + i * 3, 4, 1, Color.white); }
        });
    }

    static void Weapon(string id, int w, int h, Action<PixelCanvas, bool> paint)
    {
        Draw("weapon_" + id, w, h, c => paint(c, false));
        Draw("weapon_" + id + "_glow", w, h, c => paint(c, true), false);
    }

    static void Blade(PixelCanvas c, float x, float y0, float y1, float r, bool glow)
    {
        if (glow) { c.Poly(Color.white, V(x - r * .5f, y0 + 1), V(x + r * .5f, y0 + 1), V(x + r * .5f, y1 - 5), V(x, y1 - 1), V(x - r * .5f, y1 - 5)); return; }
        c.Poly(Mul(Iron, 1.15f), V(x - r, y0), V(x + r, y0), V(x + r * .82f, y1 - 5), V(x, y1), V(x - r * .82f, y1 - 5));
        for (int y = (int)y0; y < y1 - 1; y++)
        {
            int left = Mathf.FloorToInt(x - r * .8f);
            if (c.Get(left, y).a > 0) c.Set(left, y, C("D8E0F0")); // 벼린 날
            if (y < y1 - 7) c.Set(Mathf.FloorToInt(x), y, C("343848")); // 피홈
        }
    }

    // ───────── 아이콘 ─────────

    static void Icons()
    {
        foreach (var i in GameData.Items) Draw("icon_" + i.id, 18, 18, c => Icon(c, i.icon, C(i.color)));
        string[] marks = { "X", "I", "Z", "S", "O", "V", "T", "Y", "H", "N" };
        for (int i = 0; i < GameData.Runes.Length; i++)
        {
            var r = GameData.Runes[i];
            int n = i;
            Draw("icon_rune_" + r.id, 18, 18, c =>
            {
                c.Poly(Stone, V(4, 2), V(14, 2), V(16, 6), V(15, 14), V(11, 17), V(6, 16), V(2, 12), V(2, 5));
                Glyph(c, marks[n], C(r.color));
            });
        }
        Draw("icon_gold", 18, 18, c => { c.Ball(9, 9, 6.5f, 6.5f, Gold); c.Ball(9, 9, 4, 4, Mul(Gold, .8f)); c.Flat(8, 6, 2, 6, C("FFE9A0")); });
        Draw("icon_armor", 18, 18, c => { c.Poly(Iron, V(4, 2), V(14, 2), V(15, 10), V(17, 14), V(12, 16), V(9, 13), V(6, 16), V(1, 14), V(3, 10)); c.Limb(V(9, 3), V(9, 12), .8f, .8f, Gold); });
        Draw("icon_helmet", 18, 18, c => { c.Ball(9, 9, 6.5f, 7, Iron); c.Flat(9, 7, 7, 2, Dark); c.Flat(11, 2, 1, 6, Dark); c.Limb(V(9, 15), V(3, 17), 1.4f, .8f, C("B02838")); });
        Draw("icon_gloves", 18, 18, c => { c.Limb(V(8, 2), V(8, 9), 3.4f, 3.6f, Iron); for (int i = 0; i < 4; i++) c.Limb(V(5 + i * 2.2f, 9), V(5 + i * 2.6f, 15), 1.1f, .9f, C("7A5638")); c.Limb(V(11, 7), V(15, 9), 1.3f, 1, C("7A5638")); });
        Draw("icon_boots", 18, 18, c => { c.Limb(V(7, 15), V(7, 5), 3, 2.8f, C("7A5638")); c.Limb(V(7, 4), V(13.5f, 3.5f), 2.6f, 2, C("7A5638")); c.Flat(3, 1, 13, 1, Iron); c.Limb(V(4.5f, 13), V(9.5f, 13), .8f, .8f, Gold); });
        Draw("icon_trinket", 18, 18, c => { for (int i = 0; i < 9; i++) { float a = i / 8f * Mathf.PI; c.Ball(9 + Mathf.Cos(a) * 6, 10 + Mathf.Sin(a) * 6, .9f, .9f, Gold); } c.Ball(9, 6, 4, 4.2f, C("C03858")); c.Ball(9, 6, 2, 2, C("FF90A0")); });
        Draw("icon_skull", 18, 18, c => { c.Ball(9, 10, 6, 6, C("D8D4C0")); c.Rect(6, 2, 6, 4, C("C8C4B0")); c.Flat(5, 8, 3, 3, Dark); c.Flat(10, 8, 3, 3, Dark); c.Flat(8, 2, 1, 2, Dark); });
        Draw("icon_unknown", 18, 18, c => { c.Ball(9, 9, 7, 7, C("3A3848")); foreach (var (x, y) in new[] { (7, 12), (8, 13), (9, 13), (10, 12), (10, 11), (9, 10), (8, 9), (8, 8), (8, 5) }) c.Flat(x, y, 2, 1, C("8A88A0")); });
    }

    static void Icon(PixelCanvas c, string kind, Color col)
    {
        switch (kind)
        {
            case "gem": c.Poly(col, V(9, 1), V(15, 7), V(13, 14), V(9, 17), V(5, 14), V(3, 7)); c.Limb(V(7, 12), V(6, 8), .8f, .5f, Color.white); break;
            case "ore": c.Ball(6, 6, 4.5f, 4, Stone); c.Ball(12, 6, 4.5f, 4.5f, Stone); c.Ball(9, 11, 4.5f, 4, Stone); c.Ball(6, 7, 1.8f, 1.6f, col); c.Ball(12, 5, 2, 1.8f, col); c.Ball(10, 12, 2, 1.7f, col); break;
            case "bone": c.Limb(V(5, 5), V(13, 13), 1.7f, 1.7f, col); c.Ball(4, 6, 2, 2, col); c.Ball(6, 3.5f, 2, 2, col); c.Ball(12, 14.5f, 2, 2, col); c.Ball(14, 12, 2, 2, col); break;
            case "hide": c.Poly(col, V(3, 2), V(7, 4), V(11, 2), V(15, 3), V(14, 9), V(16, 15), V(10, 14), V(5, 16), V(2, 12), V(4, 8)); c.Limb(V(6, 6), V(11, 12), .6f, .6f, Mul(col, .6f)); break;
            case "silk": for (int i = 0; i < 4; i++) c.Limb(V(4, 4 + i * 3), V(14, 5 + i * 3), 1.3f, 1.3f, col); c.Limb(V(9, 2), V(9, 16), 1, 1, Mul(col, .7f)); break;
            case "shard": c.Poly(col, V(4, 2), V(9, 4), V(8, 16), V(3, 9)); c.Poly(Mul(col, .85f), V(9, 2), V(15, 5), V(12, 12), V(9, 8)); break;
            case "orb": c.Ball(9, 9, 6.5f, 6.5f, col); c.Ball(7, 11, 1.8f, 1.8f, Color.Lerp(col, Color.white, .7f)); break;
            case "claw": for (int i = 0; i < 3; i++) { c.Limb(V(4 + i * 4, 3), V(5 + i * 4, 10), 1.8f, 1.4f, col); c.Limb(V(5 + i * 4, 10), V(8 + i * 3.4f, 15), 1.4f, .4f, col); } break;
            case "heart": c.Ball(6, 11, 4, 4, col); c.Ball(12, 11, 4, 4, col); c.Poly(col, V(2.5f, 9), V(15.5f, 9), V(9, 1)); c.Limb(V(9, 14), V(10, 17), 1.2f, 1, Mul(col, .6f)); break;
            case "herb": c.Limb(V(9, 1), V(9, 10), .8f, .8f, Mul(col, .6f)); c.Ball(5, 7, 3, 1.8f, col); c.Ball(13, 8, 3, 1.8f, col); c.Ball(9, 13, 2.6f, 3, C("9A6AD0")); break;
            case "dust": c.Poly(col, V(1, 2), V(17, 2), V(12, 7), V(9, 11), V(6, 7)); c.Flat(5, 12, 1, 1, col); c.Flat(12, 13, 1, 1, col); c.Flat(9, 15, 1, 1, col); break;
            case "potion": c.Ball(9, 6.5f, 5.5f, 5.5f, col); c.Rect(7, 11, 4, 4, C("B8C8D0")); c.Rect(6, 14, 6, 3, Wood); c.Ball(7, 8, 1.3f, 1.6f, Color.Lerp(col, Color.white, .7f)); break;
        }
    }

    static void Glyph(PixelCanvas c, string mark, Color col)
    {
        void Line(float x0, float y0, float x1, float y1)
        {
            for (float t = 0; t <= 1; t += .05f) c.Set(Mathf.RoundToInt(Mathf.Lerp(x0, x1, t)), Mathf.RoundToInt(Mathf.Lerp(y0, y1, t)), col);
        }
        switch (mark)
        {
            case "X": Line(6, 5, 12, 13); Line(12, 5, 6, 13); break;
            case "I": Line(9, 4, 9, 14); Line(6, 6, 12, 12); Line(12, 6, 6, 12); break;
            case "Z": Line(11, 14, 6, 9); Line(6, 9, 12, 9); Line(12, 9, 7, 4); break;
            case "S": Line(12, 13, 6, 11); Line(6, 11, 12, 7); Line(12, 7, 6, 5); break;
            case "O": Line(9, 14, 13, 9); Line(13, 9, 9, 4); Line(9, 4, 5, 9); Line(5, 9, 9, 14); break;
            case "V": Line(6, 13, 9, 5); Line(9, 5, 12, 13); break;
            case "T": Line(9, 4, 9, 14); Line(9, 14, 6, 11); Line(9, 14, 12, 11); break;
            case "Y": Line(9, 4, 9, 9); Line(9, 9, 6, 13); Line(9, 9, 12, 13); break;
            case "H": Line(6, 5, 6, 13); Line(12, 5, 12, 13); Line(6, 9, 12, 9); break;
            default: Line(5, 9, 13, 9); Line(13, 9, 10, 12); Line(13, 9, 10, 6); break;
        }
    }

    // ───────── 이펙트: 흰색으로 그리고 게임에서 색을 입힌다 ─────────

    static void Effects()
    {
        Pixels("fx_pixel", 4, 4, (x, y) => 1);
        Pixels("fx_smear", 16, 16, (x, y) => (1 - Mathf.Abs(x - 7.5f) / 8) * Mathf.Lerp(.04f, 1, Mathf.Pow(y / 15f, 2.2f))); // 날 끝으로 갈수록 밝다.
        Pixels("fx_glow", 32, 32, (x, y) => Mathf.Pow(Mathf.Clamp01(1 - Dist(x, y, 15.5f, 15.5f, 16, 16)), 2));
        Pixels("fx_light", 128, 128, (x, y) => { float d = Mathf.Clamp01(1 - Dist(x, y, 63.5f, 63.5f, 64, 64)); return d * d * (3 - 2 * d); });
        Pixels("fx_spark", 16, 4, (x, y) => (x + 1) / 16f * (y is 1 or 2 ? 1 : x > 7 ? .45f : 0));
        Pixels("fx_star", 48, 48, (x, y) =>
        {
            float dx = Mathf.Abs(x - 23.5f), dy = Mathf.Abs(y - 23.5f), a = Mathf.Max(0, 1 - dx / 24 - dy * (.12f + dx * .025f)), b = Mathf.Max(0, 1 - dy / 14 - dx * (.2f + dy * .04f));
            return Mathf.Clamp01(Mathf.Max(a, b) * 1.6f + Mathf.Pow(Mathf.Clamp01(1 - (dx + dy) / 9), 2));
        });
        Pixels("fx_ring", 64, 64, (x, y) =>
        {
            float d = Dist(x, y, 31.5f, 31.5f, 31.5f, 31.5f), a = Mathf.Atan2(y - 31.5f, x - 31.5f);
            if (d > 1) return 0;
            float edge = .9f + .08f * Mathf.Sin(a * 7) * Mathf.Sin(a * 3 + 1), torn = .55f + .45f * Mathf.Sin(a * 5 + 2) * Mathf.Sin(a * 11); // 군데군데 끊긴 충격파
            return d > edge ? 0 : (d > edge - .06f ? 1 : Mathf.Pow(Mathf.Clamp01((d - .6f) / .3f), 3) * .35f) * torn;
        });
        var puff = new Random(11);
        var lumps = Enumerable.Range(0, 9).Select(_ => new Vector3(8 + puff.Next(17), 8 + puff.Next(17), 5 + puff.Next(5))).ToArray();
        Pixels("fx_smoke", 32, 32, (x, y) => { float v = lumps.Sum(p => Mathf.Pow(Mathf.Clamp01(1 - Dist(x, y, p.x, p.y, p.z, p.z)), 1.2f)); return v < .12f ? 0 : Mathf.Floor(Mathf.Clamp01(v) * 4) / 4; });
        Pixels("fx_mist", 480, 112, (x, y) =>
        {
            float a = x * Mathf.PI * 2 / 480, top = 62 + 18 * Mathf.Sin(a * 2) + 11 * Mathf.Sin(a * 5 + 1) + 5 * Mathf.Sin(a * 13 + 2);
            float v = Mathf.Clamp01((top - y) / 60) * Mathf.Clamp01(y / 34f) * (.8f + .2f * Mathf.Sin(a * 7 + y * .09f));
            return Mathf.Floor(v * 14 + ((x + y) % 2 == 0 ? .5f : 0)) / 14;
        });
        Pixels("fx_slash", 64, 48, (x, y) =>
        {
            float outer = Dist(x, y, 16, 24, 46, 23), inner = Dist(x, y, 6, 24, 44, 20.5f);
            if (outer > 1 || inner < 1) return 0;
            float along = Mathf.Clamp01(1.15f - Mathf.Abs(y - 18) / 30), band = Mathf.InverseLerp(.6f, 1, outer);
            return (outer > .93f ? 1 : .15f + band * band * .75f) * along;
        });
        Pixels("fx_stab", 64, 18, (x, y) =>
        {
            float t = x / 63f, d = Mathf.Abs(y - 8.5f), r = 8.5f * Mathf.Pow(t, .7f) * Mathf.Clamp01((1 - t) * 3.2f);
            return d > r ? 0 : d < r * .25f + .6f ? .4f + t * .6f : (.15f + t * .5f) * (((int)y + (int)(x / 9)) % 3 == 0 ? .4f : 1);
        });
        Pixels("fx_wave", 32, 48, (x, y) =>
        {
            float a = Dist(x, y, 3, 24, 28, 24), b = Dist(x, y, -9, 24, 30, 22);
            if (a > 1 || b < 1) return 0;
            return a > .9f ? 1 : .2f + .7f * Mathf.InverseLerp(.4f, .9f, a) * (((int)y * 3 + (int)x) % 5 == 0 ? .5f : 1);
        });
        Pixels("fx_orb", 24, 24, (x, y) =>
        {
            float d = Dist(x, y, 11.5f, 11.5f, 11.5f, 11.5f), a = Mathf.Atan2(y - 11.5f, x - 11.5f);
            return d > 1 ? 0 : d < .4f ? 1 : Mathf.Clamp01((1 - d) * 1.25f + .5f * Mathf.Max(0, Mathf.Sin(a * 3 + d * 9)) * (1 - d));
        });
        Pixels("fx_blast", 64, 64, (x, y) =>
        {
            float a = Mathf.Atan2(y - 31.5f, x - 31.5f), d = Dist(x, y, 31.5f, 31.5f, 31, 31);
            float edge = .68f + .16f * Mathf.Sin(a * 7 + 1) + .12f * Mathf.Sin(a * 13);
            if (d > edge) return 0;
            float v = d / edge; // 가운데가 비고 갈래마다 뾰족한 불길
            return v > .86f ? .7f : v > .5f ? 1 - Mathf.Abs(v - .68f) * 1.6f : .22f + v * .5f;
        });
        Pixels("fx_circle", 64, 64, (x, y) =>
        {
            float d = Dist(x, y, 31.5f, 31.5f, 31.5f, 31.5f), a = Mathf.Repeat(Mathf.Atan2(y - 31.5f, x - 31.5f) * Mathf.Rad2Deg, 360);
            if (d is > .95f and <= 1 or > .74f and < .78f or > .3f and < .34f) return 1;
            if (d is > .8f and < .92f) { int cell = (int)(a / 15), part = (int)(Mathf.Repeat(a, 15) / 3); return part is 1 or 3 && (cell * 7 + (int)(d * 40)) % 3 != 0 || part == 2 && (cell + (int)(d * 40)) % 2 == 0 ? .85f : 0; } // 룬 문자 띠
            float star = Mathf.Cos(Mathf.PI / 3) / Mathf.Cos(Mathf.Repeat(a, 120) * Mathf.Deg2Rad - Mathf.PI / 3), other = Mathf.Cos(Mathf.PI / 3) / Mathf.Cos(Mathf.Repeat(a + 60, 120) * Mathf.Deg2Rad - Mathf.PI / 3);
            return Mathf.Abs(d - star * .75f) < .022f || Mathf.Abs(d - other * .75f) < .022f ? .9f : d < .74f ? .06f + .12f * (1 - d) : 0;
        });
        Pixels("fx_flame", 24, 24, (x, y) => { float r = Mathf.Pow(1 - y / 24f, .8f) * 9.5f * (.78f + .22f * Mathf.Sin(y * .9f + 1)), d = Mathf.Abs(x - 11.5f - Mathf.Sin(y * .5f) * 2.2f); return d > r ? 0 : d < r * .35f ? 1 : d < r * .7f ? .65f : .35f; });
        Pixels("fx_pillar", 32, 64, (x, y) =>
        {
            float t = y / 64f, r = 13 * (1 - Mathf.Pow(t, 3)) * (.75f + .17f * Mathf.Sin(y * .6f) + .08f * Mathf.Sin(y * 1.7f)), d = Mathf.Abs(x - 15.5f - Mathf.Sin(y * .22f) * 1.6f);
            return d > r ? 0 : (d < r * .3f ? 1 : d < r * .65f ? .6f : .28f) * (1 - t * .45f);
        });
        Pixels("fx_lightning", 64, 20, (x, y) =>
        {
            float Bolt(float seed, float wild) { int k = (int)(x / 7); float A(int i) => i is 0 or 10 ? 0 : (Mathf.Repeat(Mathf.Sin(i * 12.9f + seed) * 437.5f, 1) - .5f) * wild; return Mathf.Abs(y - 9.5f - Mathf.Lerp(A(k), A(k + 1), x / 7 - k)); }
            float main = Bolt(1, 13), side = Bolt(5, 19);
            return main < .9f ? 1 : main < 2.4f ? .4f : side < .6f ? .55f : main < 4 ? .1f : 0;
        });
        Pixels("fx_shard", 20, 9, (x, y) => { float r = x < 13 ? x * .33f : (19 - x) * .72f, d = Mathf.Abs(y - 4); return d > r ? 0 : d < 1 ? 1 : y > 4 ? .75f : .35f; });
        Pixels("fx_arrow", 24, 7, (x, y) => { float d = Mathf.Abs(y - 3); return d < .5f ? .5f + x / 46f : x > 17 && d <= (23 - x) * .5f ? 1 : x < 5 && d <= 2 && ((int)x + (int)d) % 2 == 0 ? .7f : d < 1.5f ? x / 90f : 0; });
        Pixels("fx_bolt", 32, 9, (x, y) => { float d = Mathf.Abs(y - 4); return d <= 1 ? .4f + x / 50f : x > 21 && d <= (31 - x) * .42f ? 1 : x < 5 && d <= 3 ? .6f : d < 3 ? x / 80f : 0; });
        Pixels("fx_bomb", 16, 16, (x, y) => Dist(x, y, 7.5f, 7.5f, 7.5f, 7.5f) > 1 ? 0 : 1, (x, y) => ((int)(x * 1.7f) ^ (int)(y * 1.3f)) % 7 == 0 ? .95f : .12f + .5f * Mathf.Clamp01(1 - Dist(x, y, 5, 11, 10, 10)));
    }

    static float Dist(float x, float y, float cx, float cy, float rx, float ry) => new Vector2((x - cx) / rx, (y - cy) / ry).magnitude;

    static void Pixels(string name, int w, int h, Func<float, float, float> alpha, Func<float, float, float> light = null)
    {
        var c = new PixelCanvas(w, h);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float a = alpha(x, y), l = light?.Invoke(x, y) ?? 1;
                if (a > 0) c.Set(x, y, new Color(l, l, l, a));
            }
        Save(name, c);
    }

    // ───────── 지형 ─────────

    static void Terrain(RegionData r)
    {
        var rng = new Random(r.id.Length * 97 + r.id[0]);
        Color g = C(r.ground), top = C(r.top), accent = C(r.accent);
        bool brick = r.id is "ruins" or "castle" or "grave";
        const int S = 128; // 8칸마다 되풀이된다.
        Draw("tile_" + r.id, S, S, c =>
        {
            c.Flat(0, 0, S, S, Mul(g, .3f));
            if (brick)
                for (int row = 0; row < 12; row++)
                {
                    // 줄마다 높이와 폭이 다른 닳은 돌
                    int y0 = row * S / 12, high = (row + 1) * S / 12 - y0 - 1, x0 = rng.Next(16);
                    for (int used = 0; used < S;)
                    {
                        int wide = Mathf.Min(S - used, 12 + rng.Next(13));
                        if (S - used - wide < 10) wide = S - used;
                        float tone = .55f + (float)rng.NextDouble() * .38f;
                        int chip = rng.Next(4);
                        for (int y = 0; y < high; y++) for (int x = 0; x < wide - 1; x++)
                            {
                                if (chip == 0 && x + y < 3 || chip == 1 && wide - x + high - y < 6 || (x == 0 || x == wide - 2) && (y == 0 || y == high - 1)) continue;
                                float light = y == high - 1 ? .74f : x == 0 ? .6f : y == 0 || x == wide - 2 ? .18f : .42f + (float)rng.NextDouble() * .12f;
                                Wrap(c, x0 + used + x, y0 + y, PixelCanvas.Shade(Mul(g, tone), light, x, y));
                            }
                        used += wide;
                    }
                }
            else
                for (int i = 0; i < 210; i++)
                {
                    int cx = rng.Next(S), cy = rng.Next(S);
                    float rx = 5 + rng.Next(8), ry = 3 + rng.Next(5), tone = .5f + (float)rng.NextDouble() * .42f, skew = (float)rng.NextDouble() - .5f;
                    for (int y = -9; y <= 9; y++) for (int x = -15; x <= 15; x++)
                        {
                            float nx = (x + y * skew) / rx, ny = y / ry, d = Mathf.Max(Mathf.Abs(nx) + Mathf.Abs(ny) * .45f, Mathf.Abs(ny)); // 모난 바위
                            if (d <= 1) Wrap(c, cx + x, cy + y, d > .84f ? PixelCanvas.Shade(Mul(g, tone), ny > .3f ? .7f : .05f, x, y) : PixelCanvas.Shade(Mul(g, tone), .42f + ny * .26f - nx * .14f, x, y));
                        }
                }
            // 갈라진 틈
            for (int i = 0; i < 9; i++)
            {
                float x = rng.Next(S), y = rng.Next(S), dir = (float)rng.NextDouble() * 6;
                for (int k = 0; k < 12 + rng.Next(18); k++) { Wrap(c, (int)x, (int)y, Mul(g, .16f)); Wrap(c, (int)x, (int)y - 1, Mul(g, .75f)); dir += ((float)rng.NextDouble() - .5f) * 1.6f; x += Mathf.Cos(dir); y += Mathf.Sin(dir); }
            }
            // 돌 틈에 박힌 유골과 지역의 빛
            for (int i = 0; i < 2; i++) Skull(c, 18 + i * 62 + rng.Next(20), 20 + i * 55 + rng.Next(18), Mul(C("8A8474"), r.id == "abyss" ? .55f : .7f));
            for (int i = 0; i < (r.id is "abyss" or "mine" or "castle" ? 8 : 3); i++)
            {
                int x = rng.Next(S), y = rng.Next(S), n = 3 + rng.Next(5);
                for (int k = 0; k < n; k++) Wrap(c, x + k * 2 / 3, y + (k % 2) + k / 3, Mul(accent, .35f + k % 3 * .16f));
            }
        }, false);

        Draw("top_" + r.id, 64, 16, c =>
        {
            for (int x = 0; x < 64; x++)
            {
                float a = x * Mathf.PI / 32;
                int down = 5 + (int)(2 * Mathf.Sin(a * 4) + 1.6f * Mathf.Sin(a * 9 + 1) + rng.Next(3));
                for (int y = 12 - down; y < 12; y++) c.Set(x, y, PixelCanvas.Shade(top, y >= 11 ? .95f : y >= 10 ? .7f : y < 13 - down ? .05f : .3f + (float)rng.NextDouble() * .15f, x, y));
                if (rng.Next(9) == 0) for (int y = 0; y < 3 + rng.Next(4); y++) c.Set(x, 11 - down - y, Mul(top, .55f - y * .06f)); // 늘어진 뿌리
                int blade = r.id is "forest" or "grave" ? Mathf.Max(0, rng.Next(6) - 1) : r.id == "abyss" ? (x % 7 == 0 ? 2 + rng.Next(3) : 0) : rng.Next(7) == 0 ? 1 : 0;
                for (int y = 0; y < blade; y++) c.Set(x + (y > 2 ? 1 : 0), 12 + y, Mul(top, .6f + y * .2f));
            }
        }, false);

        Draw("platform_" + r.id, 32, 8, c =>
        {
            bool wood = r.id is "forest" or "mine";
            var p = wood ? Mul(Wood, 1.05f) : Color.Lerp(g, top, .45f);
            for (int x = 0; x < 32; x++)
                for (int y = 2; y < 8; y++)
                {
                    bool seam = wood ? y == 4 && x % 11 != 3 : x % 16 == 15 || x % 16 == 0 && y > 5;
                    c.Set(x, y, PixelCanvas.Shade(p, y == 7 ? .95f : y == 2 || seam ? .08f : .34f + (float)rng.NextDouble() * .2f, x, y));
                }
            foreach (int x in new[] { 1, 2, 15, 16, 29, 30 }) for (int y = 2; y < 7; y++) c.Set(x, y, PixelCanvas.Shade(Iron, y == 6 ? .8f : x % 2 == 0 ? .1f : .35f, x, y)); // 쇠 띠
            for (int x = 0; x < 32; x++) if (rng.Next(3) == 0) { c.Set(x, 1, Mul(top, .5f)); if (rng.Next(2) == 0) c.Set(x, 0, Mul(top, .35f)); }
        }, false);

        var ore = C(GameData.Item(r.ore).color);
        Draw("ore_" + r.id, 24, 20, c =>
        {
            c.Ball(8, 5, 7, 6, Mul(g, 1.5f)); c.Ball(16, 5, 7, 5.5f, Mul(g, 1.35f)); c.Ball(12, 9, 6, 6, Mul(g, 1.55f));
            void Crystal(float x, float y, float w, float h, float lean) { c.Poly(ore, V(x - w, y), V(x + w, y), V(x + w + lean, y + h * .7f), V(x + lean * 1.3f, y + h), V(x - w + lean, y + h * .7f)); for (int k = 1; k < h - 2; k++) c.Set((int)(x + lean * k / h), (int)y + k, Color.Lerp(ore, Color.white, .6f)); }
            Crystal(6, 5, 1.8f, 9, -2); Crystal(12, 7, 2.2f, 12, 0); Crystal(18, 4, 1.7f, 9, 2.5f);
        });
        for (int i = 0; i < 3; i++) { int n = i; Draw($"deco_{r.id}_{i}", 48, 64, c => Deco(c, r, n)); }
    }

    static void Skull(PixelCanvas c, int x, int y, Color bone)
    {
        string[] rows = { ".#####.", "#######", "#oo#oo#", "#oo#oo#", "###o###", ".#####.", ".#o#o#." };
        for (int j = 0; j < rows.Length; j++)
            for (int i = 0; i < 7; i++)
                if (rows[j][i] != '.') Wrap(c, x + i, y - j, rows[j][i] == 'o' ? Dark : PixelCanvas.Shade(bone, .75f - j * .07f - i * .05f, i, j));
    }

    static void Wrap(PixelCanvas c, int x, int y, Color col) => c.Set((x % c.W + c.W) % c.W, (y % c.H + c.H) % c.H, col);

    static void Deco(PixelCanvas c, RegionData r, int n)
    {
        Color g = Mul(C(r.ground), 1.25f), t = C(r.top), a = C(r.accent);
        switch (r.id)
        {
            case "forest":
                if (n == 0) { Tree(c, 24, 0, 46, C("4A3A2E"), true); }
                else if (n == 1) { c.Ball(18, 4, 9, 6, g); c.Ball(30, 3, 7, 5, g); c.Ball(16, 8, 6, 2, t); }
                else for (int i = 0; i < 4; i++) { c.Limb(V(10 + i * 8, 0), V(10 + i * 8, 6 + i % 2 * 5), 1.2f, 1, C("B8AE98")); c.Ball(10 + i * 8, 8 + i % 2 * 5, 4, 2.6f, Mul(a, .8f)); }
                break;
            case "mine":
                if (n == 0) { c.Limb(V(8, 0), V(8, 52), 2.4f, 2.4f, Wood); c.Limb(V(40, 0), V(40, 52), 2.4f, 2.4f, Wood); c.Limb(V(3, 54), V(45, 54), 2.8f, 2.8f, Wood); c.Limb(V(8, 42), V(18, 53), 1.5f, 1.5f, Wood); c.Limb(V(40, 42), V(30, 53), 1.5f, 1.5f, Wood); c.Ball(24, 46, 3, 3.6f, a); }
                else if (n == 1) { c.Rect(10, 5, 28, 13, Iron * .7f + new Color(0, 0, 0, 1)); c.Ball(16, 4, 4, 4, Mul(Iron, .5f)); c.Ball(32, 4, 4, 4, Mul(Iron, .5f)); for (int i = 0; i < 5; i++) c.Ball(14 + i * 5, 19, 3.6f, 3, i % 2 == 0 ? Stone : a); }
                else { c.Rect(12, 0, 14, 14, Wood); c.Rect(27, 0, 11, 11, Wood); c.Rect(16, 14, 11, 10, Wood); }
                break;
            case "grave":
                if (n == 0) { c.Rect(14, 0, 18, 18, Stone); c.Ball(23, 18, 9, 7, Stone); c.Flat(22, 9, 2, 10, Dark); c.Flat(19, 15, 8, 2, Dark); }
                else if (n == 1) Tree(c, 24, 0, 44, C("3A363E"), false);
                else { c.Rect(20, 0, 7, 30, Stone); c.Rect(12, 18, 23, 6, Stone); c.Limb(V(8, 3), V(38, 2), 3, 2, g); }
                break;
            case "ruins":
                if (n == 0) { c.Rect(14, 0, 20, 5, g * 1.3f); for (int i = 0; i < 4; i++) c.Rect(17 + i * 4, 5, 4, 48, Mul(t, .9f)); c.Rect(13, 53, 22, 6, t); }
                else if (n == 1) { c.Rect(14, 0, 20, 5, g); for (int i = 0; i < 4; i++) c.Rect(17 + i * 4, 5, 4, 14 + i * 5 % 9, Mul(t, .85f)); c.Ball(38, 4, 6, 4, t); }
                else { c.Rect(12, 0, 24, 6, t); c.Limb(V(24, 6), V(24, 20), 7, 5, Mul(t, .9f)); c.Ball(24, 26, 5.5f, 6, Mul(t, .95f)); c.Flat(25, 26, 2, 2, a); }
                break;
            case "abyss":
                if (n == 0) for (int i = 0; i < 4; i++) { var p = V(10 + i * 9, 0); for (int j = 0; j < 8; j++) { var q = p + V(Mathf.Sin(j * .8f + i) * 2.6f, 4.5f); c.Limb(p, q, 2.6f - j * .28f, 2.3f - j * .28f, t); p = q; } }
                else if (n == 1) { c.Poly(a, V(18, 0), V(28, 0), V(26, 30), V(21, 38)); c.Poly(Mul(a, .7f), V(8, 0), V(16, 0), V(9, 20)); c.Poly(Mul(a, .7f), V(30, 0), V(38, 0), V(40, 24)); }
                else { c.Ball(24, 8, 14, 9, Mul(t, .8f)); c.Ball(24, 9, 9, 5.5f, C("E0D0D8")); c.Ball(25, 9, 4, 5, a); c.Ball(25, 9, 1.4f, 4, Dark); }
                break;
            default:
                if (n == 0) { c.Limb(V(24, 0), V(24, 58), 1.4f, 1.4f, Iron); c.Limb(V(12, 56), V(36, 56), 1.3f, 1.3f, Gold); c.Poly(C("8A1E28"), V(14, 55), V(34, 55), V(34, 20), V(24, 27), V(14, 20)); c.Ball(24, 42, 5, 5, Gold); c.Ball(24, 42, 3, 3, C("5A1018")); }
                else if (n == 1) { c.Rect(16, 0, 16, 5, Stone); c.Limb(V(24, 5), V(24, 20), 2, 2, Iron); c.Limb(V(14, 21), V(34, 21), 2.4f, 2.4f, Iron); Fire(c, 24, 23, 8, 18); }
                else { c.Rect(12, 0, 24, 5, Stone); c.Limb(V(24, 6), V(24, 20), 6, 7, Mul(Stone, .9f)); c.Ball(24, 27, 5, 5, Stone); c.Limb(V(21, 30), V(17, 37), 1.5f, .6f, Stone); c.Limb(V(27, 30), V(31, 37), 1.5f, .6f, Stone); c.Poly(Mul(Stone, .8f), V(18, 20), V(4, 32), V(8, 12)); c.Poly(Mul(Stone, .8f), V(30, 20), V(44, 32), V(40, 12)); }
                break;
        }
    }

    static void Fire(PixelCanvas c, float x, float y, float r, float h)
    {
        c.Poly(C("E04A1A"), V(x - r, y), V(x + r, y), V(x + r * .8f, y + h * .5f), V(x + r * .2f, y + h), V(x - r * .3f, y + h * .6f), V(x - r * .7f, y + h * .75f));
        c.Poly(C("FFC040"), V(x - r * .5f, y), V(x + r * .5f, y), V(x + r * .1f, y + h * .6f));
    }

    static void Tree(PixelCanvas c, float x, float y, float h, Color bark, bool moss)
    {
        var rng = new Random((int)(h * 7));
        // 비틀린 줄기에서 마른 가지가 갈라진다.
        void Grow(Vector2 at, float angle, float length, float r, int depth)
        {
            for (int i = 0; i < 3; i++)
            {
                angle += ((float)rng.NextDouble() - .5f) * .55f;
                var next = at + V(Mathf.Cos(angle), Mathf.Sin(angle)) * length / 3;
                c.Limb(at, next, r, r * .86f, bark);
                at = next; r *= .86f;
                if (depth > 0 && i > 0) Grow(at, angle + (rng.Next(2) == 0 ? -1 : 1) * (.7f + (float)rng.NextDouble() * .5f), length * .62f, r * .7f, depth - 1);
            }
            if (depth > 0) { Grow(at, angle - .5f, length * .55f, r * .8f, depth - 1); Grow(at, angle + .45f, length * .6f, r * .8f, depth - 1); }
            if (moss && depth == 0) for (int k = 0; k < 3 + rng.Next(5); k++) c.Set((int)at.x, (int)at.y - k, C("3E5236")); // 늘어진 이끼
        }
        c.Limb(V(x - 1, y + 1), V(x - 8, y), 2.6f, .8f, bark);
        c.Limb(V(x + 1, y + 1), V(x + 9, y), 2.6f, .8f, bark);
        Grow(V(x, y), Mathf.PI / 2 + .08f, h * .6f, 4.4f, 2);
        c.Flat((int)x - 1, (int)(y + h * .26f), 2, 3, Dark);
    }

    // ───────── 배경: 가로로 끝없이 이어지는 세 겹 ─────────

    static void Background(RegionData r)
    {
        const int w = 480, h = 320;
        var rng = new Random(r.id[0] * 31 + r.id.Length);
        Color sky = C(r.sky), glow = C(r.glow), accent = C(r.accent);
        bool open = r.id is "forest" or "grave" or "castle";
        var moon = r.id == "castle" ? C("C8281E") : r.id == "grave" ? C("BFD2D8") : C("CFD6BE");
        Draw($"bg_{r.id}_0", w, h, c =>
        {
            const int mx = 322, my = 226, mr = 34;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float a = x * Mathf.PI * 2 / w, t = Mathf.Clamp01(1 - Mathf.Abs(y - 112) / 170f);
                    t = t * t * 1.15f;
                    // 겹겹이 흐르는 구름
                    float cloud = Mathf.Sin(a * 3 + y * .05f + 2 * Mathf.Sin(a * 2)) + .6f * Mathf.Sin(a * 7 - y * .11f + 1) + .5f * Mathf.Sin(y * .16f + Mathf.Sin(a * 5) * 2);
                    t += cloud > .55f ? .13f : cloud > .15f ? .06f : 0;
                    float d = Dist(x, y, mx, my, mr, mr), lit = open ? Mathf.Clamp01(1 - (d - 1) / 3.4f) : 0;
                    t = Mathf.Floor((t + lit * lit * .55f) * 11 + ((x + y) % 2 == 0 ? .3f : 0) + ((x + y * 3) % 4 == 0 ? .2f : 0)) / 11;
                    var col = Color.Lerp(sky, glow, t);
                    if (open) col = Color.Lerp(col, moon, Mathf.Floor(lit * lit * lit * 9) / 9 * .42f);
                    c.Set(x, y, col);
                }
            for (int i = 0; i < 60; i++) { int x = rng.Next(w), y = rng.Next(open ? 170 : 60, h); c.Set(x, y, Color.Lerp(glow, open ? Color.white : accent, .4f)); }
            if (!open) return;
            for (int y = -mr; y <= mr; y++) for (int x = -mr; x <= mr; x++)
                {
                    float d = Mathf.Sqrt(x * x + y * y) / mr;
                    if (d > 1) continue;
                    float spots = Mathf.Sin(x * .19f + 1.3f) * Mathf.Sin(y * .23f + x * .06f) + .5f * Mathf.Sin(x * .41f + y * .33f);
                    float light = 1.02f - d * d * .22f - (spots > .45f ? .2f : spots > .2f ? .09f : 0);
                    float band = Mathf.Sin(y * .17f + 1.5f * Mathf.Sin(x * .06f + 1) + .5f * Mathf.Sin(x * .17f)) + .3f * Mathf.Sin(x * .11f - y * .4f); // 달을 가리는 흐트러진 구름
                    float veil = Mathf.Floor(Mathf.Clamp01((band - .35f) / .8f) * 5 + ((x + y) & 1) * .6f) / 5 * .6f;
                    c.Set(mx + x, my + y, Color.Lerp(Mul(moon, Mathf.Floor(light * 12 + ((x + y) & 1) * .4f) / 12), glow, veil));
                }
        }, false);
        for (int layer = 1; layer <= 2; layer++)
        {
            int n = layer;
            var col = Mul(Color.Lerp(glow, sky, layer == 1 ? .5f : .9f), layer == 1 ? .8f : .5f);
            Draw($"bg_{r.id}_{layer}", w, h, c => Silhouettes(c, r, n, col, rng), false);
        }
    }

    static void Silhouettes(PixelCanvas c, RegionData r, int layer, Color col, Random rng)
    {
        int w = c.W, ground = layer == 1 ? 116 : 90;
        float big = layer == 1 ? .8f : 1.15f;
        Color haze = Color.Lerp(C(r.glow), col, layer == 1 ? .25f : .5f), light = Color.Lerp(col, C(r.accent), layer == 1 ? .4f : .75f);
        // 아래로 갈수록 안개에 잠긴다.
        Color Fog(int y, Color k) { float t = Mathf.Clamp01(1 - (y - ground + 20) / 95f); return Color.Lerp(k, haze, Mathf.Floor(t * t * 8) / 8 * .75f); }
        void Dot(int x, int y, Color k) { if (y >= 0 && y < c.H) c.Set((x % w + w) % w, y, Fog(y, k)); }
        void Lamp(int x, int y, Color k) { if (y >= 0 && y < c.H) c.Set((x % w + w) % w, y, k); }
        Color rim = Color.Lerp(col, C(r.glow), .45f);
        void Box(int x, int y, int bw, int bh) { for (int j = 0; j < bh; j++) for (int i = 0; i < bw; i++) Dot(x + i, y + j, i == 0 ? rim : (j * 7 + i * 3) % 23 == 0 ? Mul(col, .8f) : col); }
        void Limb(Vector2 a, Vector2 b, float r0, float r1)
        {
            int steps = (int)(Vector2.Distance(a, b) * 1.5f) + 1;
            for (int s = 0; s <= steps; s++)
            {
                float t = (float)s / steps, q = Mathf.Lerp(r0, r1, t);
                var p = Vector2.Lerp(a, b, t);
                for (int j = Mathf.FloorToInt(-q); j <= q; j++) for (int i = Mathf.FloorToInt(-q); i <= q; i++) if (i * i + j * j <= q * q + .3f) Dot((int)p.x + i, (int)p.y + j, i < -q * .6f && q > 1.2f ? rim : col);
            }
        }
        void Dead(Vector2 at, float angle, float length, float thick, int depth)
        {
            for (int i = 0; i < 4; i++)
            {
                angle += ((float)rng.NextDouble() - .5f) * .5f;
                var next = at + V(Mathf.Cos(angle), Mathf.Sin(angle)) * length / 4;
                Limb(at, next, thick, thick * .85f);
                at = next; thick *= .85f;
                if (depth > 0 && i > 0) Dead(at, angle + (rng.Next(2) == 0 ? -1 : 1) * (.6f + (float)rng.NextDouble() * .6f), length * .55f, thick * .65f, depth - 1);
            }
        }
        // 뾰족한 고딕 첨탑. 꼭대기에 십자가, 벽에 긴 창
        void Spire(int x, int bw, int wall, int roof, bool lit)
        {
            Box(x - bw / 2, ground - 40, bw, wall + 40);
            for (int k = -1; k <= 1; k += 2) { Box(x + k * bw / 2 - 2, ground - 40, 4, wall + 48); for (int j = 0; j < 10; j++) Dot(x + k * bw / 2, ground + wall + 8 + j, col); }
            for (int j = 0; j < roof; j++) { float q = (bw / 2f + 1) * Mathf.Pow(1 - (float)j / roof, 1.25f); for (int i = (int)-q; i <= q; i++) Dot(x + i, ground + wall + j, i == (int)-q ? rim : col); if (j % 9 == 4) { Dot(x + (int)q + 1, ground + wall + j, col); Dot(x - (int)q - 1, ground + wall + j, rim); } }
            Box(x, ground + wall + roof, 1, 8); Box(x - 2, ground + wall + roof + 4, 5, 1);
            int panes = Mathf.Max(1, bw / 10);
            for (int k = 0; k < panes; k++)
                for (int f = 0; f < wall / 34; f++)
                {
                    int px = x - bw / 2 + (k + 1) * bw / (panes + 1), py = ground + 12 + f * 34;
                    bool on = lit && rng.Next(3) > 0;
                    for (int j = 0; j < 13; j++) for (int i = -1; i <= 1; i++) if (j < 11 || i == 0) { if (on) Lamp(px + i, py + j, i == 0 && j is > 1 and < 9 ? light : Color.Lerp(col, light, .55f)); else Dot(px + i, py + j, Mul(col, .55f)); }
                }
        }
        void Chain(int x, int y0, int y1) { for (int y = y1; y < y0; y++) if (y % 4 != 0) { Dot(x, y, col); if (y % 4 == 2) { Dot(x - 1, y, col); Dot(x + 1, y, col); } } }

        // 이음매가 맞도록 주기가 화면 너비로 나누어떨어지는 물결만 쓴다.
        for (int x = 0; x < w; x++)
        {
            float a = x * Mathf.PI * 2 / w;
            int y1 = ground + (int)(Mathf.Sin(a * 2 + layer) * 8 + Mathf.Sin(a * 5) * 4 + Mathf.Sin(a * 13) * 2);
            for (int y = 0; y < y1; y++) Dot(x, y, y >= y1 - 1 ? rim : col);
        }
        int count = layer == 1 ? 9 : 7;
        for (int i = 0; i < count; i++)
        {
            int x = i * w / count + rng.Next(-10, 11);
            int tall = (int)((layer == 1 ? 70 : 100) + rng.Next(50));
            switch (r.id)
            {
                case "forest":
                    if (layer == 1 && i % 4 == 1) { Spire(x, 22, tall / 2, 46, false); Spire(x + 19, 12, tall / 3, 26, false); }
                    else { Dead(V(x, ground - 14), Mathf.PI / 2 + rng.Next(-20, 21) * .01f, tall * 1.25f, 5 * big, 2); Limb(V(x, ground - 4), V(x - 16 * big, ground - 16), 3.5f * big, 1); Limb(V(x, ground - 4), V(x + 17 * big, ground - 16), 3.5f * big, 1); }
                    break;
                case "mine":
                    int drop = 50 + rng.Next(80), half = 7 + rng.Next(11);
                    for (int j = 0; j < drop; j++) { float q = half * Mathf.Pow(1 - (float)j / drop, 1.3f) + (j % 11 < 2 ? 1 : 0); for (int k = (int)-q; k <= q; k++) Dot(x + k, c.H - 1 - j, k == (int)-q ? rim : col); }
                    if (i % 2 == 0)
                    {
                        Box(x + 14, ground - 20, 6, tall + 10); Box(x + 54, ground - 20, 6, tall + 10); Box(x + 6, ground + tall - 16, 62, 7);
                        for (int k = 0; k < 12; k++) { Box(x + 20 + k, ground + tall - 28 + k, 2, 2); Box(x + 52 - k, ground + tall - 28 + k, 2, 2); }
                        Chain(x + 37, ground + tall - 16, ground + tall - 38);
                        for (int k = -3; k <= 3; k++) for (int j = -4; j <= 4; j++) if (Mathf.Abs(k) + Mathf.Abs(j) < 6) Lamp(x + 37 + k, ground + tall - 42 + j, Mathf.Abs(k) + Mathf.Abs(j) < 3 ? light : Color.Lerp(col, light, .4f));
                    }
                    else { Chain(x + 24, c.H, ground + tall - 10); Box(x + 16, ground + tall - 34, 17, 2); Box(x + 16, ground + tall - 10, 17, 2); for (int k = 0; k < 5; k++) Box(x + 16 + k * 4, ground + tall - 34, 1, 24); } // 매달린 철창
                    break;
                case "grave":
                    if (i % 3 == 0) Dead(V(x, ground - 14), Mathf.PI / 2, tall, 4.2f * big, 2);
                    else if (i % 3 == 1) { Spire(x, (int)(34 * big), tall / 2, 40, true); Spire(x - (int)(23 * big), 12, tall / 3, 30, false); Spire(x + (int)(23 * big), 12, tall / 3, 30, false); }
                    else for (int k = 0; k < 4; k++)
                        {
                            int gx = x + k * 15 - 20, gh = 14 + rng.Next(12);
                            if (k % 2 == 0) { Box(gx, ground - 14, 10, gh + 8); for (int j = 0; j < 5; j++) Box(gx + j, ground - 6 + gh + j, 10 - j * 2, 1); }
                            else { Box(gx + 3, ground - 14, 4, gh + 22); Box(gx - 2, ground + gh, 14, 4); }
                        }
                    break;
                case "ruins":
                    bool broken = rng.Next(3) == 0;
                    int ch = broken ? tall / 2 : tall + 26, wide = (int)(17 * big);
                    Box(x - wide / 2, ground - 16, wide, ch);
                    for (int k = 2; k < wide - 1; k += 4) for (int j = 0; j < ch; j++) Dot(x - wide / 2 + k, ground - 16 + j, Mul(col, .7f));
                    Box(x - wide / 2 - 4, ground - 16, wide + 8, 16);
                    if (broken) { for (int k = 0; k < wide; k++) for (int j = 0; j < rng.Next(9); j++) Dot(x - wide / 2 + k, ground - 16 + ch + j, col); break; }
                    Box(x - wide / 2 - 5, ground + ch - 22, wide + 10, 7);
                    if (i % 2 == 0) // 다음 기둥까지 잇는 아치
                    {
                        int span = w / count;
                        for (int k = 0; k <= span; k++) { int arc = (int)(20 * Mathf.Sin(Mathf.PI * k / span)); for (int j = ground + ch - 15 + arc; j < ground + ch + 14; j++) Dot(x + k, j, col); if (rng.Next(8) == 0) for (int j = 0; j < 8 + rng.Next(22); j++) Dot(x + k, ground + ch - 15 + arc - j, col); }
                    }
                    break;
                case "abyss":
                    int fy = ground + 40 + rng.Next(120), rad = 15 + rng.Next(18);
                    for (int j = 0; j < rad * 1.6f; j++) { float q = rad * Mathf.Pow(1 - j / (rad * 1.6f), .8f) + rng.Next(2); for (int k = (int)-q; k <= q; k++) Dot(x + k, fy - j, k == (int)-q ? rim : col); }
                    if (i % 2 == 0) for (int k = -9; k <= 9; k++) for (int j = -4; j <= 4; j++) { float d = Mathf.Abs(k) / 9f + j * j / 16f; if (d <= 1) Lamp(x + k, fy - rad / 2 + j, Mathf.Abs(k) < 2 ? Dark : d < .7f ? light : Color.Lerp(col, light, .4f)); } // 바위에 뜬 눈
                    else Spire(x, 14, 0, 0, false);
                    for (int k = -rad; k <= rad; k++) { float peak = Mathf.Abs(Mathf.Sin(k * .37f + i * 2)) * Mathf.Abs(Mathf.Sin(k * .13f + i)) * rad * .9f * (1 - Mathf.Abs(k) / (rad + 1f)); for (int j = 0; j <= peak; j++) Dot(x + k, fy + j, j >= (int)peak ? rim : col); } // 부서진 봉우리
                    var tip = V(x + 26, ground - 16);
                    for (int k = 0; k < 14; k++) { var next = tip + V(Mathf.Sin(k * .55f + i) * 6, tall * .075f); Limb(tip, next, (6 - k * .4f) * big, (5.6f - k * .4f) * big); tip = next; }
                    break;
                default:
                    int bw = (int)((18 + rng.Next(12)) * big);
                    Spire(x, bw, tall - 14, 48 + rng.Next(24), true);
                    if (i % 2 == 0) { Spire(x + bw / 2 + 9, 10, tall / 2, 32, true); for (int k = 0; k < w / count; k++) { Box(x + k, ground - 20, 1, 50 + (k % 10 < 5 ? 6 : 0)); } } // 성벽
                    break;
            }
        }
    }

    // ───────── 소품과 건물 ─────────

    static void Props()
    {
        Draw("herb", 18, 20, c => { for (int i = -2; i <= 2; i++) c.Limb(V(9, 0), V(9 + i * 3, 9 + (2 - Mathf.Abs(i)) * 2), 1, .7f, C("4A8A5A")); c.Ball(5, 13, 2.2f, 2.2f, C("9A6AD0")); c.Ball(12, 14, 2.4f, 2.4f, C("B080F0")); });
        foreach (bool gold in new[] { false, true })
            foreach (bool open in new[] { false, true })
                Draw($"chest{(gold ? "_gold" : "")}{(open ? "_open" : "")}", 24, 24, c =>
                {
                    var body = gold ? C("6A2A3A") : Wood; var trim = gold ? Gold : Iron;
                    c.Rect(2, 0, 20, 9, body); c.Rect(2, 0, 3, 9, trim); c.Rect(19, 0, 3, 9, trim);
                    if (open) { c.Flat(4, 9, 16, 4, Dark); c.Rect(2, 13, 20, 7, Mul(body, .8f)); c.Rect(2, 18, 20, 2, trim); }
                    else { c.Rect(2, 9, 20, 6, Mul(body, 1.15f)); c.Rect(2, 9, 20, 2, trim); c.Rect(10, 6, 4, 6, Gold); c.Flat(11, 8, 2, 2, Dark); }
                });
        Draw("portal", 40, 48, c =>
        {
            for (int i = 0; i < 6; i++) { c.Rect(2, i * 5, 8, 5, Stone); c.Rect(30, i * 5, 8, 5, Stone); }
            for (int i = 0; i <= 10; i++) { float a = i / 10f * Mathf.PI; c.Ball(20 + Mathf.Cos(a) * 14, 29 + Mathf.Sin(a) * 13, 4.4f, 4, Stone); }
            c.Ball(20, 43, 4, 4, Gold); c.Ball(20, 43, 2, 2, C("C03050"));
        });
        Pixels("portal_glow", 40, 48, (x, y) => { if (x is < 10 or > 29 || y > 40) return 0; float d = Dist(x, y, 19.5f, 26, 10, 14); if (y > 26 && d > 1) return 0; return .45f + .4f * Mathf.Abs(Mathf.Sin(x * .45f + y * .3f)); });
        Draw("crack", 16, 42, c => { var p = V(8, 40); var rng = new Random(5); while (p.y > 3) { var q = p + V(rng.Next(-5, 6), -5); q.x = Mathf.Clamp(q.x, 3, 13); c.Limb(p, q, .8f, .6f, Dark); if (rng.Next(2) == 0) c.Limb(q, q + V(rng.Next(-4, 5), -3), .6f, .4f, Dark); p = q; } }, false);
        Draw("ladder", 16, 16, c => { c.Rect(2, 0, 3, 16, Wood); c.Rect(11, 0, 3, 16, Wood); c.Rect(3, 3, 10, 2, Mul(Wood, 1.3f)); c.Rect(3, 11, 10, 2, Mul(Wood, 1.3f)); }, false);
        Draw("altar", 40, 34, c => { c.Rect(4, 0, 32, 5, Stone); c.Rect(9, 5, 22, 10, Mul(Stone, .9f)); c.Rect(5, 15, 30, 5, Stone); c.Ball(20, 21, 9, 3, C("A01828")); c.Limb(V(12, 14), V(12, 8), 1, .6f, C("A01828")); c.Limb(V(27, 14), V(27, 6), 1, .6f, C("A01828")); Fire(c, 7, 20, 2, 7); Fire(c, 33, 20, 2, 7); });
        Draw("spring", 44, 34, c => { c.Rect(4, 0, 36, 9, Stone); c.Ball(22, 9, 17, 4, C("48D0B0")); c.Rect(18, 9, 8, 14, Stone); c.Ball(22, 23, 9, 3, Stone); c.Ball(22, 24, 6, 2, C("70F0D0")); c.Limb(V(15, 22), V(13, 11), 1, 1, C("90FFE8")); c.Limb(V(29, 22), V(31, 11), 1, 1, C("90FFE8")); c.Ball(22, 30, 2.5f, 3, C("90FFE8")); });
        Draw("coffin", 30, 46, c => { c.Poly(C("3E2E3A"), V(7, 0), V(23, 0), V(28, 30), V(21, 44), V(9, 44), V(2, 30)); c.Poly(C("5A3E4A"), V(9, 2), V(21, 2), V(25, 30), V(19, 41), V(11, 41), V(5, 30)); c.Limb(V(15, 14), V(15, 36), 1.3f, 1.3f, Gold); c.Limb(V(9, 29), V(21, 29), 1.3f, 1.3f, Gold); for (int i = 0; i < 4; i++) c.Limb(V(4, 8 + i * 8), V(26, 11 + i * 8), .9f, .9f, Iron); });
        Draw("lamp", 18, 50, c => { c.Rect(5, 0, 8, 3, Iron); c.Limb(V(9, 3), V(9, 36), 1.1f, 1.1f, Mul(Iron, .7f)); c.Rect(4, 36, 10, 9, Mul(Iron, .5f)); c.Flat(6, 37, 6, 7, C("FFD070")); c.Flat(8, 38, 2, 4, C("FFF6D0")); c.Poly(Mul(Iron, .7f), V(2, 45), V(16, 45), V(9, 49)); });
        Draw("forge", 88, 78, c => { Building(c, 88, 44, C("5A5058"), C("4A3030")); c.Rect(60, 40, 13, 36, Stone); c.Flat(12, 2, 26, 22, Dark); Fire(c, 25, 2, 10, 17); c.Rect(9, 0, 32, 3, Stone); c.Rect(52, 7, 22, 6, Iron); c.Rect(58, 0, 10, 8, Mul(Iron, .7f)); c.Limb(V(52, 11), V(46, 12), 1.8f, .8f, Iron); c.Limb(V(62, 14), V(71, 20), 1, 1, Wood); c.Rect(69, 18, 7, 5, Iron); });
        Draw("stall", 80, 60, c => { c.Rect(6, 0, 4, 44, Wood); c.Rect(70, 0, 4, 44, Wood); c.Rect(4, 0, 72, 16, Wood); for (int i = 0; i < 9; i++) c.Poly(i % 2 == 0 ? C("5E1A28") : C("8A7C60"), V(4 + i * 8, 42), V(12 + i * 8, 42), V(12 + i * 7.4f, 56), V(6 + i * 7.4f, 56)); c.Ball(16, 18, 4, 4, C("C03848")); c.Ball(26, 18, 4, 4, C("4870C0")); c.Rect(34, 16, 10, 7, Gold); c.Ball(52, 19, 4, 5, C("60C080")); c.Rect(60, 16, 6, 9, C("7A5638")); });
        Draw("enchanter", 72, 74, c => { c.Rect(6, 0, 60, 6, Stone); c.Rect(12, 6, 48, 5, Mul(Stone, .85f)); c.Rect(14, 11, 6, 40, Mul(Stone, .9f)); c.Rect(52, 11, 6, 40, Mul(Stone, .9f)); c.Poly(C("7050C0"), V(36, 20), V(45, 34), V(36, 56), V(27, 34)); c.Poly(C("B090FF"), V(36, 26), V(39, 35), V(36, 50), V(32, 35)); c.Ball(17, 55, 4, 5, C("A070FF")); c.Ball(55, 55, 4, 5, C("A070FF")); c.Limb(V(26, 13), V(46, 13), 1.6f, 1.6f, C("A070FF")); });
        Draw("house", 92, 86, c => { Building(c, 92, 46, C("5E4E44"), C("3A3448")); c.Rect(36, 0, 18, 28, Wood); c.Ball(50, 13, 1.3f, 1.3f, Gold); foreach (int x in new[] { 14, 64 }) { c.Rect(x, 16, 14, 14, Wood); c.Flat(x + 2, 18, 10, 10, C("FFC860")); c.Flat(x + 6, 18, 2, 10, Wood); c.Flat(x + 2, 22, 10, 2, Wood); } });
        Draw("skin_altar", 48, 66, c => { c.Rect(8, 0, 32, 6, Stone); c.Ball(24, 36, 17, 27, Gold); c.Ball(24, 36, 13.5f, 23, C("3A5A80")); c.Limb(V(17, 46), V(24, 54), 1.6f, 1, C("B0E0FF")); c.Limb(V(16, 38), V(20, 44), 1.1f, .8f, C("B0E0FF")); c.Ball(24, 63, 3, 2.6f, C("C03858")); });
        Draw("weapon_rack", 64, 48, c => { c.Rect(4, 0, 5, 40, Wood); c.Rect(55, 0, 5, 40, Wood); c.Rect(2, 12, 60, 4, Wood); c.Rect(2, 32, 60, 4, Wood); for (int i = 0; i < 4; i++) { float x = 16 + i * 11; if (i == 2) { c.Limb(V(x, 3), V(x, 44), 1, 1, Wood); c.Ball(x, 44, 3, 3, C("9C7BE0")); } else { Blade(c, x, 14, 44 - i * 3, 2.2f, false); c.Limb(V(x - 4, 13), V(x + 4, 13), 1.2f, 1.2f, Gold); c.Limb(V(x, 6), V(x, 12), 1.2f, 1.2f, Wood); } } });
        Draw("library", 76, 70, c => { c.Rect(2, 0, 72, 68, Wood); var rng = new Random(3); for (int s = 0; s < 4; s++) { c.Flat(6, 3 + s * 16, 64, 13, Dark); for (int x = 7; x < 67;) { int bw = 3 + rng.Next(3); c.Rect(x, 3 + s * 16, bw, 8 + rng.Next(5), Color.HSVToRGB((float)rng.NextDouble(), .5f, .55f)); x += bw + (rng.Next(6) == 0 ? 4 : 0); } } });
    }

    static void Building(PixelCanvas c, int w, int wall, Color plaster, Color roof)
    {
        c.Rect(6, 0, w - 12, wall, plaster);
        foreach (int x in new[] { 6, w - 10 }) c.Rect(x, 0, 4, wall, Wood);
        c.Rect(6, wall - 4, w - 12, 4, Wood);
        for (int i = 0; i < 9; i++) c.Rect(i * 3, wall + i * 4, w - i * 6, 4, Mul(roof, 1 + i % 2 * .25f));
    }

    static void Traps()
    {
        Draw("trap_spikes", 16, 16, c => { c.Poly(Iron, V(0, 0), V(8, 0), V(4, 13)); c.Poly(Iron, V(8, 0), V(16, 0), V(12, 11)); c.Set(4, 12, C("A01828")); c.Set(12, 10, C("A01828")); c.Set(4, 11, C("A01828")); }, false);
        Draw("trap_thorns", 34, 18, c => { for (int i = 0; i < 5; i++) { var a = V(2 + i * 6, 0); var b = a + V(6, 9 + i % 2 * 4); c.Limb(a, b, 1.5f, 1.2f, C("4A5A38")); c.Limb(b, b + V(4, -8), 1.2f, 1, C("4A5A38")); c.Limb(b, b + V(-1, 4), .9f, .3f, C("C8D890")); c.Limb(a + V(3, 5), a + V(0, 9), .8f, .3f, C("C8D890")); } });
        Draw("trap_rocks", 30, 22, c => { c.Ball(9, 13, 8, 7, Stone); c.Ball(20, 12, 8, 8, Mul(Stone, .85f)); c.Ball(14, 7, 6, 6, Stone); c.Limb(V(4, 20), V(26, 20), 1.4f, 1.4f, C("8A6A48")); });
        Draw("trap_hands", 20, 26, c => { c.Limb(V(10, 0), V(9, 14), 2.6f, 2, C("8AA08A")); c.Ball(9, 15, 3.4f, 3, C("8AA08A")); for (int i = -2; i <= 2; i++) c.Limb(V(9 + i * 1.4f, 16), V(10 + i * 3, 22 - Mathf.Abs(i)), 1, .6f, C("A0B8A0")); });
        Draw("trap_darts", 24, 26, c => { c.Rect(4, 0, 16, 22, C("7A6844")); c.Rect(2, 20, 20, 4, C("9A8450")); c.Flat(4, 11, 3, 4, Dark); c.Flat(17, 11, 3, 4, Dark); c.Ball(12, 13, 3, 3, C("FFD060")); });
        Draw("trap_orbs", 18, 18, c => { c.Ball(9, 9, 6, 6, C("C8C0D8")); for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; c.Limb(V(9, 9) + V(Mathf.Cos(a), Mathf.Sin(a)) * 5, V(9, 9) + V(Mathf.Cos(a + .5f), Mathf.Sin(a + .5f)) * 8, 1.2f, .4f, C("C8C0D8")); } c.Ball(9, 9, 2.6f, 2.6f, Dark); });
        Draw("trap_flames", 26, 10, c => { c.Rect(2, 0, 22, 6, Iron); for (int i = 0; i < 4; i++) c.Flat(5 + i * 5, 2, 2, 3, C("FF7030")); });
    }

    // ───────── 창과 버튼 ─────────

    static void Interface()
    {
        Draw("ui_panel", 48, 48, c =>
        {
            for (int y = 0; y < 48; y++) for (int x = 0; x < 48; x++) c.Set(x, y, Color.Lerp(C("120D16"), C("0B080F"), (x + y) % 2 * .5f + ((x * 7 + y * 13) % 11 == 0 ? .5f : 0)));
            Border(c, 0, Dark); Border(c, 1, C("3A3038")); Border(c, 2, C("7E6A4A")); Border(c, 3, C("4A3A2A")); Border(c, 4, Dark); Border(c, 6, C("3E1420"));
            foreach (int sx in new[] { 0, 1 }) foreach (int sy in new[] { 0, 1 }) // 모서리의 가시 장식과 핏빛 보석
                {
                    void P(int x, int y, Color k) => c.Set(sx == 0 ? x : 47 - x, sy == 0 ? y : 47 - y, k);
                    for (int i = 0; i < 12; i++) for (int j = 0; j < 12; j++) if (i + j < 11 && (i < 4 || j < 4 || i + j < 8)) P(i, j, i == 0 || j == 0 ? Dark : i + j == 10 || i + j == 7 && i > 3 && j > 3 ? C("2E2620") : PixelCanvas.Shade(C("8A744E"), .75f - (i + j) * .055f, i, j));
                    for (int i = 2; i < 6; i++) for (int j = 2; j < 6; j++) P(i, j, i + j < 6 ? C("E0304A") : i + j < 9 ? C("8A1228") : C("40060F"));
                }
        }, false);
        Draw("ui_button", 24, 24, c =>
        {
            for (int y = 0; y < 24; y++) for (int x = 0; x < 24; x++) c.Set(x, y, Color.Lerp(C("1C141C"), C("382430"), Mathf.Floor(y / 24f * 5 + (x + y) % 2 * .5f) / 5));
            Border(c, 0, Dark); Border(c, 1, C("6A5640")); Border(c, 2, C("160E16"));
            foreach (int x in new[] { 1, 22 }) foreach (int y in new[] { 1, 22 }) c.Set(x, y, C("C8A868"));
        }, false);
        Draw("ui_slot", 16, 16, c => { c.Flat(0, 0, 16, 16, new Color(.055f, .04f, .07f, .94f)); Border(c, 0, Dark); Border(c, 1, C("54464E")); foreach (int x in new[] { 1, 14 }) foreach (int y in new[] { 1, 14 }) c.Set(x, y, C("8A7450")); }, false);
        Pixels("ui_vignette", 160, 90, (x, y) => { float d = Dist(x, y, 79.5f, 44.5f, 100, 60); return Mathf.Clamp01((d - .6f) * .8f) * .75f; }, (_, _) => .01f);
    }

    static void Border(PixelCanvas c, int inset, Color col)
    {
        int w = c.W - inset * 2, h = c.H - inset * 2;
        c.Flat(inset, inset, w, 1, col);
        c.Flat(inset, inset + h - 1, w, 1, col);
        c.Flat(inset, inset, 1, h, col);
        c.Flat(inset + w - 1, inset, 1, h, col);
    }
}
