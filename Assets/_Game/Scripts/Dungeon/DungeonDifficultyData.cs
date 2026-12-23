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

    [CreateAssetMenu(menuName="Dark Fantasy/Dungeon difficulty")]
    public sealed class DungeonDifficultyData:ScriptableObject
    {
        public double attackGrowth=1.2, defenseGrowth=1.1, healthGrowth=1.3;
        public DifficultyRow[] ranks={
            new("보통",1,1,1,1),new("어려움",1.2,1.1,1.3,1.5),
            new("악몽",1.5,1.2,1.7,2),new("지옥",1.8,1.35,2.2,3),new("심연",2.3,1.5,3,4)
        };
        [Tooltip("층과 난이도 보정 뒤에 곱하는 최대 체력 배율 · 일반, 엘리트, 중간, 층, 최종 보스")]
        public float[] healthMultiplier={3,5,10,10,10};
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
        public static DungeonDifficultyData Load()=>Resources.Load<DungeonDifficultyData>("Difficulty");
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
