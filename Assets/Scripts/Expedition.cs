using System;
using UnityEngine;
using Random = UnityEngine.Random;

[Serializable]
public class LegacyStats
{
    public int stones, vitality, strength, capacity, remainder;
}

[Serializable]
public class Expedition
{
    public const int Width = 11, Height = 7;
    public int seed;
    public RectInt[] chambers;
    public bool[] explored;
    public bool IsDungeonMap => map != null && map.Length == DungeonLayout.Columns * DungeonLayout.Rows;
    public int Columns => IsDungeonMap ? DungeonLayout.Columns : Width;
    public int Rows => IsDungeonMap ? DungeonLayout.Rows : Height;
    public static readonly string[] Themes = {
        "잿빛 수림", "안개 묘지", "폐허가 된 성문",
        "가시 정원", "물에 잠긴 지하묘", "황혼의 감옥",
        "핏빛 성소", "서리 동굴", "어둠의 도서관",
        "불타는 회랑", "망자의 항구", "별 없는 탑",
        "심연의 왕좌", "얼어붙은 대성당", "붉은 달의 요새"
    };
    public static readonly string[] Grades = {"기본", "일반", "희귀", "영웅", "전설"};
    public static readonly string[] Relics = {"늑대 송곳니", "까마귀 깃털", "성자의 뼈"};
    public static readonly string[] Bonuses = {"공격 +2", "방어 +3", "회복 +3"};
    public static readonly string[] Events = {"석상 축복", "길 잃은 기사", "상인 구출", "떠돌이 상점", "유골 수습"};
    public static readonly string[] Monsters = {"잿빛 늑대", "묘지의 사령", "타락한 기사"};
    public static readonly string[] Bosses = {"숲의 파수꾼", "쇠사슬 군주", "침묵의 사제", "심연의 기사", "월식의 왕"};
    public int hp, gold = 25, echoes, turn, stage, theme, x = 1, y = 3;
    public int potions = 2, bombs = 1, sword, blessing, ally, kills, quest = -1, rescued;
    public int enemy, enemyMax, intent, battleTurn, eventId, monster, guard, lastRoll;
    public int lastDie;
    public int burnTurns, burnDamage, charge;
    public bool chest, eventDone, defeated, ended, cleared;
    public string map, note = "오른쪽 성문에서 F를 눌러 모험을 시작하세요.";
    public int[] faces = {1,0,0,0,0,0}, stock = DieSkill.StarterStock();
    public int[] defense = {1,2,3,4,5,6}, healing = {1,2,3,4,5,6};
    public bool[] owned = {true,false,false}, equipped = {true,false,false};
    public LegacyStats legacy;
    public int Floor => (stage - 1) / 6 + 1;
    public int Room => (stage - 1) % 6 + 1;
    public bool Boss => stage > 0 && Room == 6;
    public int MaxHp => 36 + 5 * legacy.vitality;
    public int Capacity => 6 + legacy.capacity;
    public int Used { get { int n = 0; foreach (int s in faces) n += DieSkill.All[s].cost; return n; } }
    public bool UpgradeStock()
    {
        if (stock != null && stock.Length >= DieSkill.All.Length) return false;
        Array.Resize(ref stock,DieSkill.All.Length);
        return true;
    }
    public int Equipped => Array.FindAll(equipped, b => b).Length;
    public int Power => 2 + legacy.strength + sword + blessing + (equipped[0] ? 2 : 0) +
        (ally == 1 ? 2 : 0) + (Equipped == 2 ? 1 : 0);
    public bool Goblin => !Boss && monster == 2 && Room <= 3;
    public string EnemyName => Boss ? Bosses[Floor - 1] : Goblin ? "고블린 도적" : Monsters[monster];
    public string Area => stage == 0 ? "잿불 마을" : Themes[theme];
    public string FloorBonus => (theme % 3) switch
    {
        0 => "승리 시 추가 회복 +3",
        1 => "상자에서 잔향 +1",
        _ => "승리 시 추가 골드 +4"
    };
    public string Companion => new[] {"없음","검사","치유사"}[ally];

    public static Expedition Village(LegacyStats stats)
    {
        var r = new Expedition { legacy = stats, seed = DungeonLayout.NewSeed() };
        r.hp = r.MaxHp;
        r.map = "..........." +
                "..A..Q..S.." +
                "..........." +
                ".........G." +
                "..........." +
                "..C..U..D.." +
                "...........";
        return r;
    }

    public char Tile(int i, int j)
    {
        if (i < 0 || j < 0 || i >= Columns || j >= Rows) return '#';
        char t = map[j * Columns + i];
        if ((t == 'M' && defeated) || (t == 'T' && chest) || (t == 'E' && eventDone)) return '.';
        return t;
    }

    // Old saves contain the tile map and seed but no room boundaries or exploration history.
    public bool RestoreExploration()
    {
        if (!IsDungeonMap || (chambers?.Length>0 && explored?.Length==map.Length)) return false;
        var initial = new Expedition { seed=seed, stage=stage, theme=theme };
        DungeonLayout.Generate(initial);
        chambers=initial.chambers;
        explored=initial.explored;
        Reveal(x,y);
        for (int i=0;i<map.Length;i++)
            if ((map[i]=='M' && (defeated || enemy>0)) || (map[i]=='T' && chest) || (map[i]=='E' && eventDone))
                Reveal(i%Columns,i/Columns);
        return true;
    }

    public bool Seen(int i,int j) => !IsDungeonMap ||
        (i>=0 && j>=0 && i<Columns && j<Rows && explored[j*Columns+i]);

    public void Reveal(int i,int j)
    {
        var position=new Vector2Int(i,j);
        var area=new RectInt(i,j,1,1);
        foreach(var room in chambers)
            if(room.Contains(position)) { area=room; break; }
        foreach(var p in area.allPositionsWithin)
            explored[p.y*Columns+p.x]=true;
    }

    public void Move(int dx, int dy)
    {
        if (enemy > 0 || ended || Mathf.Abs(dx) + Mathf.Abs(dy) != 1 || Tile(x + dx, y + dy) == '#') return;
        RestoreExploration();
        x += dx; y += dy; turn++;
        if (IsDungeonMap) Reveal(x,y);
        note = Tile(x,y) == '.' ? "표식 위에서 F 키로 상호작용하세요." : "F 키로 상호작용하세요.";
    }

    public void Advance()
    {
        if (stage > 0 && !defeated) { note = "먼저 수호자를 처치하세요."; return; }
        if (stage == 30) { Finish(true); return; }
        stage++;
        chest = defeated = eventDone = false;
        DungeonLayout.Generate(this);
        note = Boss ? "보스가 성문을 지키고 있습니다." : "수호자를 처치하고 청록색 성문을 찾으세요.";
    }

    public void Battle()
    {
        if (defeated || enemy > 0 || stage == 0) return;
        enemy = enemyMax = (Boss ? 22 : 7) + Floor * (Boss ? 6 : 3) + monster;
        battleTurn = guard = lastRoll = lastDie = 0;
        burnTurns = burnDamage = charge = 0;
        intent = Floor + 2;
        note = "공격 전에 적의 다음 피해를 확인하세요.";
    }

    public void Heal(int amount) => hp = Mathf.Min(MaxHp, hp + amount);

    public void Act(int action)
    {
        if (ended || enemy <= 0) return;
        if (action == 3 || action == 4)
        {
            if (action == 3 && potions > 0 && hp < MaxHp) { potions--; Heal(15); note = "물약 사용 · 체력 15 회복"; }
            if (action == 4 && bombs > 0) { bombs--; enemy -= 14; note = "화염병 · 피해 14"; }
            if (enemy <= 0) Victory();
            return;
        }
        int i = Random.Range(0, 6);
        lastRoll = i + 1;
        lastDie = action + 1;
        turn++; battleTurn++;
        int burn = burnTurns > 0 ? burnDamage : 0;
        int ignite = 0;
        if (action == 0)
        {
            var skill = DieSkill.All[faces[i]];
            var hitEffect = skill.Resolve(this);
            int damage = lastRoll + Power + hitEffect.bonus + charge;
            enemy -= damage;
            charge = hitEffect.charge;
            ignite = hitEffect.burn;
            guard += hitEffect.guard;
            int before = hp;
            Heal(hitEffect.heal);
            note = $"{skill.name} · 피해 {damage}";
            if (hp>before) note += $" · 회복 {hp-before}";
            if (hitEffect.guard>0) note += $" · 방어 {hitEffect.guard}";
        }
        else if (action == 1)
        {
            int block = defense[i] + 4 + (equipped[1] ? 3 : 0);
            guard += block;
            enemy -= Mathf.Min(intent, block);
            note = $"방어 +{block} · 반격 {Mathf.Min(intent, block)}";
        }
        else
        {
            int amount = healing[i] + 4 + (equipped[2] ? 3 : 0);
            Heal(amount);
            note = $"체력 회복 +{amount}";
        }
        if (burnTurns>0)
        {
            enemy-=burn;
            note+=$" · 화상 {burn}";
            if (--burnTurns==0) burnDamage=0;
        }
        if (ignite>0) { burnDamage=ignite; burnTurns=2; }
        if (enemy <= 0) { Victory(action==0 ? DieSkill.All[faces[i]].name : null); return; }
        int hit = Mathf.Max(0, intent - guard);
        guard = Mathf.Max(0, guard - intent);
        hp = Mathf.Max(0, hp - hit);
        note += $"  /  받은 피해 {hit}";
        if (hp == 0) { Finish(false); return; }
        if (ally == 2) Heal(2);
        intent = Floor + 1 + monster + (battleTurn % 3 == 2 ? 4 : 0) + (Boss ? 1 : 0);
    }

    void Victory(string skillName=null)
    {
        burnTurns = burnDamage = charge = 0;
        enemy = guard = 0;
        defeated = true; kills++;
        int reward = (Boss ? 20 : 8) + (theme % 3 == 2 ? 4 : 0);
        gold += reward;
        echoes += Boss ? 5 : 2;
        Heal((Boss ? 20 : 5) + (theme % 3 == 0 ? 3 : 0));
        string finisher = skillName==null ? "" : skillName+" · ";
        note = $"{finisher}승리! 골드 +{reward} · 잔향 +{(Boss ? 5 : 2)} · " + Loot();
        if (quest >= 0 && quest < 3 && ++quest == 3)
        {
            echoes += 5; gold += 20;
            note += " · 의뢰 달성! 잔향 +5, 골드 +20";
        }
    }

    string Loot()
    {
        int id = Random.Range(0,3);
        if (id == 0) { potions++; return "물약 획득"; }
        if (id == 1 && Array.IndexOf(owned, false) >= 0)
        {
            int index = Array.IndexOf(owned, false);
            owned[index] = true;
            return Relics[index] + " 획득";
        }
        UpgradeStock();
        int s = DieSkill.Drop(Floor);
        stock[s]++;
        return DieSkill.All[s].name + " 획득";
    }

    public void Treasure()
    {
        if (chest) return;
        chest = true; gold += 5;
        note = "상자 · 골드 +5 · " + Loot();
        if (theme % 3 == 1) { echoes++; note += " · 잔향 +1"; }
    }

    public void Event()
    {
        if (eventDone) return;
        switch (eventId)
        {
            case 0: blessing++; note = "석상 축복 · 이번 모험 공격 +1"; break;
            case 2: rescued = 1; potions++; note = "상인 구출 · 물약 1개와 상점 할인"; break;
            case 4:
                if (!defeated) { note = "수호자를 처치한 뒤 돌아와 유골을 수습하세요."; return; }
                echoes += 4; note = "유골 안장 완료 · 잔향 +4"; break;
            default: return;
        }
        eventDone = true;
    }

    public void Fit(int face, int s)
    {
        UpgradeStock();
        if (s == faces[face] || (s != 0 && stock[s] <= 0)) return;
        var skill = DieSkill.All[s];
        if (Used - DieSkill.All[faces[face]].cost + skill.cost > Capacity) { note = "주사위 용량이 부족합니다."; return; }
        if (faces[face] > 0) stock[faces[face]]++;
        faces[face] = s;
        if (s > 0) stock[s]--;
        note = $"{face + 1}번 면에 {skill.name} 장착";
    }

    public void Finish(bool win)
    {
        if (ended) return;
        ended = true; cleared = win;
        int total = echoes + legacy.remainder;
        legacy.stones += total / 10;
        legacy.remainder = total % 10;
        note = $"마석 +{total / 10}  ·  남은 잔향 {legacy.remainder}개는 다음 모험으로 이월됩니다.";
    }
}
