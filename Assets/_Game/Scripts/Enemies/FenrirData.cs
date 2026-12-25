using System;
using UnityEngine;

namespace DarkFantasy.Data
{
    // 봉인된 펜리르의 체력별 패턴과 연출 수치. 돌진, 할퀴기, 내려찍기, 균열의 수치는 EnemyData의 Specials에 있다.
    [CreateAssetMenu(menuName="Dark Fantasy/Fenrir phases",fileName="FenrirPhases")]
    public sealed class FenrirData : ScriptableObject
    {
        // 몸 그림 한 장 위에 겹치는 그림. 몸 그림과 크기와 중심이 같아야 한다.
        [Serializable] public struct Layer
        {
            [Tooltip("털만 남긴 흰색 계열 그림. Fur Color를 곱해 그린다.")] public Sprite fur;
            [Tooltip("눈과 눈 주위의 빛. Eye Color를 곱해 그린다.")] public Sprite eyes;
            [Tooltip("글레이프니르 사슬. 봉인이 흔들릴 때 겹쳐 그린다.")] public Sprite seal;
        }

        [Header("체력 70% · 글레이프니르의 균열")]
        [Range(0,1)] public float crackBelow=.7f;
        [Tooltip("파편 하나의 판정. Windup이 경고 시간, Range가 반경, Damage가 공격력 배율이다.")]
        public EnemyStrike shard=new(){title="마법 파편",shape=StrikeShape.Burst,range=2,windup=1,damage=1};
        [Min(1)] public int shards=5;
        [Tooltip("파편이 떨어지는 간격"),Min(.05f)] public float shardInterval=.6f;
        [Tooltip("첫 파편은 플레이어 위치에, 나머지는 이 거리 안에서 흩어져 떨어진다."),Min(0)] public float shardScatter=1.5f;
        [Tooltip("이동 속도 증가. 한 번만 적용한다."),Min(0)] public float moveBonus=.15f;

        [Header("체력 50% · 속박에 대한 저항")]
        [Range(0,1)] public float resistBelow=.5f;
        [Tooltip("포효하는 시간"),Min(.1f)] public float resistRoar=1;
        [Tooltip("기본 공격 3종의 선딜레이에 곱하는 값"),Range(.1f,1)] public float windupScale=.7f;
        [Tooltip("털 색이 바뀌는 데 걸리는 시간"),Min(.05f)] public float furSeconds=1;
        [Tooltip("검붉은 털. 알파는 원래 털을 덮는 정도다.")] public Color furColor=new(.38f,.045f,.065f,1);
        [Tooltip("강화 뒤의 눈빛")] public Color eyeColor=new(1,.34f,.2f,1);
        [Tooltip("몸에서 피어오르는 기운")] public Color auraColor=new(1,.16f,.1f,1);

        [Header("체력 30% · 태양을 삼킨 늑대")]
        [Range(0,1)] public float eclipseBelow=.3f;
        [Tooltip("포효하며 어두워지는 시간"),Min(.1f)] public float eclipseSeconds=1.5f;
        [Tooltip("어둠의 색과 짙기")] public Color darkness=new(.01f,0,.03f,.93f);
        [Tooltip("플레이어 주위에 남는 빛의 반지름"),Min(.5f)] public float lightRadius=2;
        [Tooltip("빛의 한가운데에 남는 어둠의 비율"),Range(0,1)] public float lightShade=.1f;
        [Tooltip("보스를 처치한 뒤 밝아지는 시간"),Min(.05f)] public float restoreSeconds=.6f;
        [Tooltip("어둠을 그리는 순서. 지형과 몬스터보다 크고 피해 숫자(60)보다 작아야 한다. 경고와 공격 효과는 자동으로 이보다 위에 그린다.")]
        public int darknessOrder=50;

        [Header("점프 내려찍기 연출")]
        [Tooltip("화면 밖으로 나가는 높이"),Min(1)] public float leapHeight=15;
        [Tooltip("판정 직전에 떨어지는 모습을 보여 주는 시간"),Min(.02f)] public float dropSeconds=.16f;

        // TODO(아트 교체): 아래 그림은 모두 임시 도트다. 새 그림을 같은 칸에 넣으면 코드 수정 없이 바뀐다.
        [Header("교체용 그림 · 기본, 준비, 타격 순서")]
        public Layer[] layers=Array.Empty<Layer>();
        [Tooltip("떨어지는 마법 파편")] public Sprite shardSprite;
        [Tooltip("파편과 사슬이 빛나는 색")] public Color sealColor=new(.62f,.9f,1,1);

        // 첫 경고부터 마지막 파편이 떨어질 때까지의 시간
        public float BarrageSeconds => shard.windup+(Mathf.Max(1,shards)-1)*shardInterval;
    }
}
