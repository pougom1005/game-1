using UnityEngine;

namespace DarkFantasy.Data
{
    // 고블린 주술사와 고블린 로드의 체력별 패턴과 연출 수치. 공격의 피해, 범위, 시간은 EnemyData의 Specials에 있다.
    [CreateAssetMenu(menuName="Dark Fantasy/Goblin boss phases",fileName="GoblinBossPhases")]
    public sealed class GoblinBossData : ScriptableObject
    {
        [Header("부하 소집")]
        [Tooltip("모션과 맞추는 동작의 이름")] public string callTitle="소집";
        [Tooltip("소집을 시작하는 체력 비율. 이때부터 여러 지점에 던지는 공격도 쓴다."),Range(0,1)] public float callBelow=.7f;
        [Tooltip("부르는 몬스터. 능력치는 같은 스테이지의 일반 몬스터와 같다.")] public EnemyData minion;
        [Min(0)] public int callCount=3;
        [Tooltip("동시에 살아 있을 수 있는 부하의 수"),Min(1)] public int maxMinions=5;
        [Tooltip("보스와 부하가 나오는 자리 사이의 거리"),Min(1)] public float callDistance=3;
        [Min(.1f)] public float callSeconds=1.3f;

        [Header("분노")]
        public string rageTitle="분노";
        [Range(0,1)] public float rageBelow=.4f;
        [Min(.1f)] public float rageSeconds=1.4f;
        [Tooltip("분노할 때 부르는 부하의 수"),Min(0)] public int rageCount=2;
        [Tooltip("0보다 크면 분노가 피의 의식이 된다. 의식이 끝날 때 살아 있는 부하를 모두 제물로 바치고, 한 마리마다 최대 체력의 이 비율을 회복한다."),Range(0,.5f)] public float sacrifice;
        [Tooltip("이동 속도 증가"),Min(0)] public float moveBonus=.2f;
        [Tooltip("모든 공격의 선딜레이에 곱하는 값"),Range(.3f,1)] public float windupScale=.85f;
        [Tooltip("갈래가 여럿인 직선 공격에 더하는 갈래의 수"),Min(0)] public int extraShots=2;
        [Tooltip("연속 공격에 더하는 횟수"),Min(0)] public int extraBlows=1;
        [Tooltip("돌진을 연달아 하는 횟수"),Min(1)] public int charges=1;
        [Tooltip("몸에서 피어오르는 기운")] public Color auraColor=new(1,.4f,.25f,1);

        [Header("연출")]
        [Tooltip("여러 지점에 던지는 물건")] public Sprite lob;
        [Tooltip("던진 물건이 그리는 포물선의 높이"),Min(0)] public float lobHeight=4;
        [Tooltip("한 지점을 때리는 공격이 터지는 그림")] public Sprite[] blast;
        [Tooltip("던진 물건이 터지는 그림")] public Sprite[] splash;
        [Tooltip("땅을 가르는 직선 공격을 따라 솟는 그림")] public Sprite[] quake;
        [Tooltip("그림 한 장을 보여 주는 시간"),Min(.02f)] public float frameSeconds=.08f;
    }
}
