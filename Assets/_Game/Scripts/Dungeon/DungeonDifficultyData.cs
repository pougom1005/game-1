using UnityEngine;
namespace DarkFantasy.Data
{
    [System.Serializable]
    public struct DifficultyRow
    {
        public string title;
        public double attack, defense, health, reward;
        public DifficultyRow(string name,double a,double d,double h,double r)
        { title=name; attack=a; defense=d; health=h; reward=r; }
    }

    [System.Serializable]
    public struct EnemyCountRow
    {
        [Tooltip("이 크기(%)까지 적용")] public int upTo;
        [Min(1)] public int minimum,maximum;
        public EnemyCountRow(int percent,int low,int high) { upTo=percent; minimum=low; maximum=high; }
    }

    [CreateAssetMenu(menuName="Dark Fantasy/Dungeon difficulty")]
    public sealed class DungeonDifficultyData:ScriptableObject
    {
        public double attackGrowth=1.2, defenseGrowth=1.1, healthGrowth=1.3;
        public DifficultyRow[] ranks={
            new("보통",1,1,1,1),new("어려움",1.2,1.1,1.3,1.5),
            new("악몽",1.5,1.2,1.7,2),new("지옥",1.8,1.35,2.2,3),new("심연",2.3,1.5,3,4)
        };
        [Tooltip("층과 난이도 보정 뒤에 곱하는 최대 체력 배율 · 일반, 엘리트, 중간, 층, 최종 보스")]
        public float[] healthMultiplier={7.5f,25,50,50,50};
        [Tooltip("모든 몬스터의 그림, 무기, 충돌체에 곱하는 몸집 배율. 화면에 맞춘 값이며 공격 거리는 바꾸지 않는다. 그림의 PPU가 이 값에 맞춰져 있다."),Range(.3f,1.5f)]
        public float bodyScale=.7f;
        [Tooltip("모든 몬스터의 선딜레이 속도 배율. 1.2면 준비 시간이 1.2배 빨라진다. 공격 동작, 후딜, 재사용 대기시간은 바꾸지 않는다."),Range(.3f,3)]
        public float windupSpeedScale=1.2f;
        [Tooltip("모든 몬스터의 공격 범위 배율. 판정, 예고 표시, 돌진 거리, 장판에 함께 적용된다."),Range(.3f,3)]
        public float attackRangeScale=1.2f;
        [Tooltip("일반 몬스터를 1로 본 크기 배율 · 일반, 엘리트, 중간, 층, 최종 보스")]
        public float[] sizeMultiplier={1,2,2.5f,3,3};
        public float SizeOf(EnemyData enemy)
        {
            int i=(int)enemy.Grade-1;
            return sizeMultiplier!=null && i<sizeMultiplier.Length ? Mathf.Max(.1f,sizeMultiplier[i]) : 1;
        }
        public float awakeningDamage=1.5f;
        [Tooltip("용암, 낙석, 빙판 등 지형 효과. 끄면 데이터만 보존하고 생성하지 않습니다.")]
        public bool environmentHazards;
        [Header("영구 재화 · 1~5층 / 일반, 엘리트, 중간, 층, 최종 보스")]
        public int[] floorPayout={1000,2000,3000,4000,5000};
        public int[] killPayout={10,100,300,500,1000};
        public double payoutGrowth=1.3;
        public int awakeningPayout=5;
        [Tooltip("전체 공용 후보 · 테마 목록이 있으면 해당 목록 우선")]
        public EnemyData[] monsters;
        public EnemyData finalBoss;
        [Tooltip("방의 몬스터가 고른 테마의 몬스터일 확률. 나머지는 위 목록의 다른 몬스터가 나온다."),Range(0,1)] public float themeChance=.7f;
        [Header("몬스터 종족과 변이")]
        [Tooltip("종족마다 허용된 변이와 등장 비중. 여기 없는 몬스터는 변이하지 않는다.")]
        public EnemyRaceData[] races=System.Array.Empty<EnemyRaceData>();
        [Tooltip("기본형 대신 변이가 나올 확률"),Range(0,1)] public float variantChance=.3f;
        public EnemyRaceData RaceOf(EnemyData basic)=>basic?System.Array.Find(races,r=>r && r.basic!=null && r.basic.enemy==basic):null;
        [Header("정예로 올릴 때 · 전용 정예 데이터가 없는 몬스터")]
        [Tooltip("정예로 올리면 그림이 두 배로 커지므로, 픽셀 크기가 같은 큰 그림으로 바꿔 끼운다.")]
        public ElitePicture[] elitePictures=System.Array.Empty<ElitePicture>();
        [System.Serializable] public struct ElitePicture { public Sprite normal,large; }
        Sprite Large(Sprite normal)
        {
            if(normal && elitePictures!=null) foreach(var pair in elitePictures) if(pair.normal==normal && pair.large) return pair.large;
            return normal;
        }
        [Min(1)] public float eliteAttack=1.4f;
        [Min(0)] public int eliteExperience=100, eliteGold=100;
        [Header("방 구성")]
        [Tooltip("일반·엘리트 방의 크기(%)별 몬스터 수. 작은 크기부터 적고, 마지막 줄은 그보다 큰 방에도 쓴다.")]
        public EnemyCountRow[] enemyCounts={new(92,4,6),new(96,5,7),new(100,6,8),new(104,7,9)};
        public EnemyCountRow CountsFor(int percent)
        {
            foreach(var row in enemyCounts) if(percent<=row.upTo) return row;
            return enemyCounts[^1];
        }
        [Tooltip("한 방에서 원거리 몬스터가 차지할 수 있는 비율. 최소 한 마리는 허용한다."),Range(0,1)] public float rangedLimit=.34f;

        public int RangedLimit(int count)=>Mathf.Max(1,Mathf.FloorToInt(count*rangedLimit+.001f));

        public static DungeonDifficultyData Load()=>Resources.Load<DungeonDifficultyData>("Difficulty");
        // 일반 몬스터의 복사본을 정예 등급으로 올린다. 이미 정예인 데이터는 바꾸지 않아 두 번 적용되지 않는다.
        // 체력과 크기 배율은 등급을 보고 따로 한 번만 정해진다.
        public void PromoteCopy(EnemyData copy)
        {
            if(copy.rank!=EnemyRank.Normal) return;
            copy.rank=EnemyRank.Elite;
            copy.displayName="정예 "+copy.displayName;
            copy.attackPower=Mathf.Round(copy.attackPower*eliteAttack);
            copy.baseExperience=eliteExperience;
            copy.baseGold=eliteGold;
            copy.sprite=Large(copy.sprite);
            copy.windupPose=Large(copy.windupPose);
            copy.strikePose=Large(copy.strikePose);
            if(copy.frames && copy.frames.elite) copy.frames=copy.frames.elite;
            copy.weapon=Large(copy.weapon);
            copy.offhand=Large(copy.offhand);
            if(copy.armed) copy.projectile=Large(copy.projectile);
            if(copy.aura.a<=0) { copy.aura=copy.Element==ElementTag.NonElemental?copy.swing:ElementColors.Of(copy.Element);copy.aura.a=1; }
        }
        // 등급별 체력만 늘린다. 공격력, 속도, 패턴, 경험치와 골드는 그대로 둔다.
        public void ToughenCopy(EnemyData copy,RoomType type,bool final)
        {
            int grade=type switch
            {
                RoomType.Boss=>final?4:3, RoomType.MiniBoss=>2, RoomType.Elite=>1,
                _=>copy.rank==EnemyRank.Elite?1:0
            };
            if(healthMultiplier==null || grade>=healthMultiplier.Length) return;
            copy.maxHealth=Mathf.Max(1,Mathf.Round(copy.maxHealth*healthMultiplier[grade]));
        }
        // 원본은 수정하지 않고 방 단위로 복사한 전투 데이터만 변경한다.
        public void ScaleCopy(EnemyData copy,int floor,int tier)
        {
            var row=ranks[tier];
            float Scale(float value,double growth,double factor)=>(float)System.Math.Round(value*System.Math.Pow(growth,floor-1)*factor,System.MidpointRounding.AwayFromZero);
            copy.attackPower=Scale(copy.attackPower,attackGrowth,row.attack);
            copy.defense=Scale(copy.defense,defenseGrowth,row.defense);
            copy.maxHealth=Mathf.Max(1,Scale(copy.maxHealth,healthGrowth,row.health));
        }
    }
}
