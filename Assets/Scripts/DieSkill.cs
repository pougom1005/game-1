using System;

// The array index is the permanent skill ID in saves. Append new entries at the end.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public sealed class DieSkill
{
    public readonly string name, description;
    public readonly bool magic;
    public readonly int grade, cost;
    public int Price => grade == 4 ? 30 : 6 * grade;
    public readonly Func<Expedition, Hit> Resolve;

    public readonly struct Hit
    {
        public readonly int bonus, heal, guard, burn, charge;
        public Hit(int bonus, int heal=0, int guard=0, int burn=0, int charge=0)
        {
            this.bonus=bonus; this.heal=heal; this.guard=guard;
            this.burn=burn; this.charge=charge;
        }
    }

    DieSkill(string name,bool magic,int grade,int cost,string description,Func<Expedition,Hit> resolve)
    {
        this.name=name; this.magic=magic; this.grade=grade; this.cost=cost;
        this.description=description; Resolve=resolve;
    }

    public static readonly DieSkill[] All = {
        new("기본 공격",false,0,0,"주사위 눈 + 공격력", r=>new(0)),
        new("불씨",true,1,1,"피해 +3", r=>new(3)),
        new("흡혈",true,2,2,"피해 +4 · 회복 3", r=>new(4,heal:3)),
        new("단죄",false,3,3,"피해 +8", r=>new(8)),
        new("일식",true,4,4,"피해 +12 · 회복 5", r=>new(12,heal:5)),

        // Sword techniques, IDs 5–19.
        new("발도",false,1,1,"피해 +2 · 첫 턴이면 추가 4",r=>new(r.battleTurn==1?6:2)),
        new("흘리기",false,1,1,"피해 +1 · 방어 3",r=>new(1,guard:3)),
        new("연격",false,1,1,"피해 +2 · 짝수 눈이면 추가 3",r=>new(r.lastRoll%2==0?5:2)),
        new("칼등치기",false,1,1,"피해 +2 · 다음 공격 +3",r=>new(2,charge:3)),
        new("반월참",false,2,2,"피해 +3 · 적 체력 절반 이하면 추가 5",r=>new(r.enemy*2<=r.enemyMax?8:3)),
        new("철벽검",false,2,2,"피해 +2 · 방어 6",r=>new(2,guard:6)),
        new("역날베기",false,2,2,"피해 +3 · 남은 방어만큼 추가 (최대 6)",r=>new(3+Math.Min(6,r.guard))),
        new("찌르기",false,2,2,"피해 +2 · 주사위 눈만큼 추가",r=>new(2+r.lastRoll)),
        new("결의",false,2,1,"피해 +2 · 내 체력 절반 이하면 회복 5",r=>new(2,heal:r.hp*2<=r.MaxHp?5:0)),
        new("용살검",false,3,3,"피해 +6 · 보스에게 추가 8",r=>new(r.Boss?14:6)),
        new("응수",false,3,3,"적의 다음 공격만큼 피해 추가 및 방어",r=>new(r.intent,guard:r.intent)),
        new("합격",false,3,2,"피해 +5 · 동료가 있으면 추가 4",r=>new(r.ally!=0?9:5)),
        new("피의 맹세",false,3,3,"피해 +4 · 잃은 체력 3당 추가 1 (최대 10)",r=>new(4+Math.Min(10,(r.MaxHp-r.hp)/3))),
        new("참수",false,4,4,"피해 +10 · 적 체력 절반 이하면 추가 12",r=>new(r.enemy*2<=r.enemyMax?22:10)),
        new("황혼검",false,4,4,"피해 +9 · 방어 8 · 다음 공격 +6",r=>new(9,guard:8,charge:6)),

        // Spells, IDs 20–34. Burning starts on the next die action.
        new("불화살",true,1,1,"피해 +2 · 다음 2턴 화상 2씩",r=>new(2,burn:2)),
        new("서리막",true,1,1,"방어 5",r=>new(0,guard:5)),
        new("생명수",true,1,1,"피해 +1 · 회복 3",r=>new(1,heal:3)),
        new("별빛탄",true,1,1,"피해 +2 · 홀수 눈이면 추가 3",r=>new(r.lastRoll%2==1?5:2)),
        new("뇌격",true,2,2,"피해 +4 · 적이 화상 중이면 추가 6",r=>new(r.burnTurns>0?10:4)),
        new("가시덩굴",true,2,2,"피해 +3 · 방어 3 · 다음 공격 +2",r=>new(3,guard:3,charge:2)),
        new("수호광",true,2,2,"회복 4 · 방어 4",r=>new(0,heal:4,guard:4)),
        new("영혼불",true,2,2,"피해 +3 · 다음 2턴 화상 3씩",r=>new(3,burn:3)),
        new("마력 축적",true,2,1,"피해 +1 · 다음 공격 +7",r=>new(1,charge:7)),
        new("빙결진",true,3,3,"피해 +5 · 방어 9",r=>new(5,guard:9)),
        new("흑염",true,3,3,"피해 +5 · 다음 2턴 화상 5씩",r=>new(5,burn:5)),
        new("별똥비",true,3,3,"피해 +3 · 주사위 눈의 2배 추가",r=>new(3+2*r.lastRoll)),
        new("여명의 기도",true,3,3,"피해 +3 · 회복 8 · 방어 3",r=>new(3,heal:8,guard:3)),
        new("불사조",true,4,4,"피해 +8 · 회복 7 · 다음 2턴 화상 4씩",r=>new(8,heal:7,burn:4)),
        new("심연의 문",true,4,4,"피해 +9 · 적 최대 체력의 20% 추가",r=>new(9+r.enemyMax/5))
    };

    public static int[] StarterStock()
    {
        var stock=new int[All.Length];
        stock[2]=stock[5]=stock[20]=1;
        return stock;
    }

    public static int Drop(int floor)
    {
        int grade=UnityEngine.Random.Range(1,Math.Min(4,floor+1)+1);
        int count=0, chosen=1;
        for(int i=1;i<All.Length;i++)
            if(All[i].grade==grade && UnityEngine.Random.Range(0,++count)==0) chosen=i;
        return chosen;
    }
}
