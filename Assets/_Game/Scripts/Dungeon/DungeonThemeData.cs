using UnityEngine;
namespace DarkFantasy.Data
{
    // 층에서 고르는 맵 테마 하나. 색, 지형, 몬스터, 중간보스와 최종 보스를 함께 정한다.
    [CreateAssetMenu(menuName="Dark Fantasy/Cave theme")]
    public sealed class DungeonThemeData:ScriptableObject
    {
        public string id,title;
        [Header("테마 선택 방의 문")]
        [Tooltip("문틀과 불빛의 색")] public Color doorColor=new(.66f,.62f,.56f);
        [Tooltip("문에 새기는 문양. 비워 두면 첫 번째 몬스터의 그림을 쓴다.")] public Sprite symbol;
        [Header("맵 환경")]
        public EnvironmentHazardData[] hazards;
        [Range(0,4)] public int bossHazards;
        public Sprite floorTile,wallTile,decoration;
        public Color lighting=Color.white;
        [Header("지형 · 동굴 형태와 장식")]
        public CaveShapeData terrain=new();
        public AudioClip music,ambient;
        [Header("몬스터 · 변이는 종족 데이터가 정하므로 기본 몬스터만 넣는다")]
        public EnemyData[] monsters;
        public EnemyData[] elites;
        [Tooltip("3스테이지와 5스테이지의 보스. 비워 두면 미궁 데이터의 보스가 나온다.")]
        public EnemyData[] miniBosses,bosses;
        public Sprite Symbol=>symbol?symbol:monsters!=null && monsters.Length>0 && monsters[0]?monsters[0].sprite:null;
        // 테마가 저장되지 않는 개발용 바로 시작과, 등록된 테마가 없는 층에서 쓰는 기본 동굴
        public static DungeonThemeData Load()=>Resources.Load<DungeonThemeData>("Themes/NonElemental");

        // 이 테마에서 실제로 나올 보스 후보. 선택 방의 안내와 전투가 같은 결과를 쓴다.
        public EnemyData[] Guardians(LabyrinthData labyrinth,DungeonDifficultyData rules,int floor,RoomType type)
        {
            bool last=type==RoomType.Boss;
            if(last && floor==5 && rules.finalBoss && rules.finalBoss.prefab) return new[]{rules.finalBoss};
            var pool=last?bosses:miniBosses;
            var ready=pool==null?null:System.Array.FindAll(pool,x=>x && x.prefab);
            return ready!=null && ready.Length>0?ready:new[]{labyrinth.Difficulty(floor,last?5:3).Enemy(type)};
        }
    }
}
