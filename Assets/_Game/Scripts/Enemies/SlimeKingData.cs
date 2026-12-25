using UnityEngine;

namespace DarkFantasy.Data
{
    // 슬라임 킹의 체력별 패턴과 연출 수치. 공격 5종의 피해, 범위, 시간은 EnemyData의 Specials에 있다.
    [CreateAssetMenu(menuName="Dark Fantasy/Slime king phases",fileName="SlimeKingPhases")]
    public sealed class SlimeKingData : ScriptableObject
    {
        [Header("분열 · 작은 슬라임 소환")]
        [Tooltip("첫 분열을 시작하는 체력 비율. 이때부터 점액비도 쓴다."),Range(0,1)] public float splitBelow=.7f;
        [Tooltip("부르는 몬스터. 능력치는 같은 스테이지의 일반 몬스터와 같다.")] public EnemyData minion;
        [Min(0)] public int splitCount=3;
        [Tooltip("동시에 살아 있을 수 있는 부하의 수. 넘으면 그만큼 덜 부른다."),Min(1)] public int maxMinions=6;
        [Tooltip("보스와 부하가 나오는 자리 사이의 거리"),Min(1)] public float splitDistance=3;
        [Tooltip("몸을 부풀리는 시간"),Min(.1f)] public float splitSeconds=1.1f;

        [Header("왕의 분노")]
        [Range(0,1)] public float rageBelow=.4f;
        [Tooltip("분노할 때 함께 부르는 부하의 수"),Min(0)] public int rageCount=4;
        [Tooltip("이동 속도 증가"),Min(0)] public float moveBonus=.2f;
        [Tooltip("모든 공격의 선딜레이에 곱하는 값"),Range(.3f,1)] public float windupScale=.85f;
        [Tooltip("점액 세례에 더하는 갈래의 수"),Min(0)] public int extraShots=2;
        [Tooltip("왕의 도약을 연달아 하는 횟수"),Min(1)] public int leaps=2;
        [Tooltip("몸에서 피어오르는 기운")] public Color auraColor=new(.75f,1,.35f,1);

        [Header("연출")]
        [Tooltip("화면 밖으로 나가는 높이"),Min(1)] public float leapHeight=15;
        [Tooltip("판정 직전에 떨어지는 모습을 보여 주는 시간"),Min(.02f)] public float dropSeconds=.16f;
        [Tooltip("점액비의 덩어리가 떨어지는 모습을 보여 주는 시간"),Min(.02f)] public float rainSeconds=.35f;
        [Tooltip("걸을 때 통통 튀는 높이"),Min(0)] public float bounce=.22f;
        [Tooltip("날아가고 떨어지는 점액 덩어리. 오른쪽을 향한 그림이다.")] public Sprite glob;
    }
}
