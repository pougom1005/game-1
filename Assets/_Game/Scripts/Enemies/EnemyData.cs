using UnityEngine;

namespace DarkFantasy.Data
{
    public enum EnemyRank { Normal, Elite, Boss }
    // 크기를 정하는 세부 등급. ByRank는 Rank를 그대로 따르므로 새 몬스터는 따로 지정하지 않아도 된다.
    public enum EnemyGrade { ByRank, Normal, Elite, MiniBoss, Boss, FinalBoss }

    // 공격하지 않을 때 움직이는 방식. Approach는 기존 몬스터와 같이 곧장 다가간다.
    public enum EnemyTactic { Approach, KeepDistance, Flank, Guard }

    [CreateAssetMenu(menuName = "Dark Fantasy/Enemy", fileName = "EnemyData")]
    public sealed class EnemyData : ScriptableObject
    {
        public enum Style { Melee, Pack, Ranged }
        public Style style;
        public HazardKind[] immune=System.Array.Empty<HazardKind>();
        [System.NonSerialized] public EnemyVariantData variant;
        public bool Immune(HazardKind kind)=>System.Array.IndexOf(immune,kind)>=0 ||
            (variant?.immune!=null && System.Array.IndexOf(variant.immune,kind)>=0);
        [Header("각성 테스트 패턴 · 70/50/30%")]
        public float[] patternCooldown={6,7,8};
        public float[] patternRadius={1.1f,1.3f,1.5f};
        [Min(.6f)] public float warningSeconds=.95f;
        [System.NonSerialized] public int allowedPhases;
        [TextArea] public string trait;
        public string id, displayName;
        [TextArea] public string description;
        public Sprite icon, sprite;
        [Tooltip("그림의 몸통 크기에 맞춘 충돌 반지름"),Range(.2f,.7f)] public float bodyRadius=.36f;
        public EnemyController prefab;
        public EnemyRank rank;
        [Header("크기")]
        [Tooltip("중간보스와 최종보스만 지정한다. 전투방에서는 방 종류에 맞춰 자동으로 정해진다.")]
        public EnemyGrade grade;
        [Tooltip("그림을 일반 몬스터 크기로 맞추는 기본 배율. 일반 몬스터 크기로 그린 그림은 1이다. 등급 배율은 이 값에 곱한다."),Range(.1f,3)]
        public float baseScale=1;
        // 보스는 공격에도, 몸으로 부딪혀도 밀려나지 않는다.
        public bool Unmovable => rank==EnemyRank.Boss;
        public EnemyGrade Grade => grade!=EnemyGrade.ByRank ? grade : rank switch
        { EnemyRank.Boss=>EnemyGrade.Boss, EnemyRank.Elite=>EnemyGrade.Elite, _=>EnemyGrade.Normal };

        // 크기는 저장된 원본 값에서 매번 새로 계산한다. 원본을 고치지 않으므로 몇 번 적용해도 배율이 쌓이지 않는다.
        public float Size => DungeonDifficultyData.Load() is var rules && rules ? rules.SizeOf(this) : 1;
        public float VisualScale => baseScale*Size*Body;
        // 화면 크기에 맞춘 공통 몸집 배율. 공격 거리와 등급 배율에는 들어가지 않는다.
        public float Body => DungeonDifficultyData.Load() is var rules && rules ? rules.bodyScale : 1;
        public float Radius => bodyRadius*VisualScale;
        // 일반 크기였을 때보다 몸이 더 나온 거리
        public float Girth => bodyRadius*baseScale*Body*(Size-1);
        // 기본 근접 사거리는 크기와 같은 비율로 늘어나고, 다른 공격도 같은 거리만큼 더 멀리 닿는다.
        const float NormalReach=1.2f;
        public float ReachBonus => NormalReach*(Size-1);
        // 화면 크기에 맞춘 실제 거리. 데이터에 적힌 값은 그대로 둔다.
        static float RangeScale => DungeonDifficultyData.Load() is var rules && rules ? rules.attackRangeScale : 1;
        public static float Pace => DungeonDifficultyData.Load() is var rules && rules ? rules.windupSpeedScale : 1;
        public static float Span => CombatRulesData.Reach*RangeScale;
        public float Reach => (attackRange+ReachBonus)*Span;
        public float Keep => keepRange*CombatRulesData.Reach;
        public EnemyStrike Fit(EnemyStrike strike) => strike.Grown(ReachBonus,Girth*2*RangeScale,Span,CombatRulesData.Reach,Pace);
        public ScriptableObject rewards;
        [Header("미궁 기본 보상")]
        [Min(0)] public int baseExperience=20, baseGold=5;

        [Min(1)] public float maxHealth;
        [Min(0)] public float attackPower, defense, moveSpeed;
        [Min(0)] public float detectionRange, attackRange;
        [Min(0)] public float windup, recovery;
        [Tooltip("준비와 후딜 시간에 적용할 속도 배율")]
        [Min(.01f)] public float attackSpeed = 1;
        [Range(0,1)] public float criticalChance;
        [Min(0)] public float criticalMultiplier = 1;

        [Header("공격 동작")]
        public AttackMotion motion;
        [Tooltip("공격할 때 드는 무기. 오른쪽을 향한 그림이며 비워 두면 맨몸으로 공격한다.")]
        public Sprite weapon;
        [Tooltip("Shoot 동작에서 날아가는 그림")] public Sprite projectile;
        [Tooltip("준비와 타격 순간의 몸 그림. 비워 두면 기본 그림을 기울이고 눌러서 표현한다.")]
        public Sprite windupPose, strikePose;
        [Tooltip("휘두른 궤적의 색")] public Color swing=new(1,.9f,.7f);
        [Tooltip("근접 공격 범위의 각도"),Range(30,360)] public float attackAngle=150;
        [Tooltip("원거리 공격 경로의 폭"),Min(.1f)] public float shotWidth=1;
        [Tooltip("공격 동작 시간"),Min(.02f)] public float strikeSeconds=.2f;
        [Tooltip("공격 동작 중 피해를 판정하는 시점"),Range(0,1)] public float hitPoint=.4f;
        [Tooltip("판정 시점부터 다음 공격을 시작하기까지의 최소 시간"),Min(0)] public float attackCooldown=1;
        [Tooltip("기본 공격과 별도의 재사용 대기시간을 가진 고유 공격")]
        public EnemyStrike[] specials=System.Array.Empty<EnemyStrike>();
        [Tooltip("펜리르 전용 체력별 패턴. 다른 몬스터는 비워 둔다.")] public FenrirData fenrir;
        [Tooltip("슬라임 킹 전용 체력별 패턴. 다른 몬스터는 비워 둔다.")] public SlimeKingData slimeKing;
        [Tooltip("고블린 주술사와 고블린 로드의 체력별 패턴. 다른 몬스터는 비워 둔다.")] public GoblinBossData goblinBoss;
        [Tooltip("대기, 이동, 공격의 프레임 애니메이션. 비워 두면 기본 그림을 움직여 표현한다.")] public EnemyMotionData frames;

        [Header("직업별 전투 방식")]
        public EnemyTactic tactic;
        [Tooltip("기본 공격을 고를 비중. 0이면 준비된 고유 공격을 항상 먼저 쓴다."),Min(0)] public float basicWeight;
        [Tooltip("기본 공격의 이름. 비워 두면 몬스터 이름을 쓴다.")] public string basicTitle;
        [Tooltip("KeepDistance가 유지하려는 거리"),Min(0)] public float keepRange=5;
        [Tooltip("방패로 막는 정면 각도. 0이면 막지 않는다."),Range(0,360)] public float guardArc;
        [Tooltip("다가올 때 정면 피해를 줄이는 비율"),Range(0,1)] public float guardWalk;
        [Tooltip("방어 자세에서 정면 피해를 줄이는 비율"),Range(0,1)] public float guardStance;
        [Tooltip("방패를 돌리는 속도 · 초당 각도"),Min(0)] public float guardTurn=150;
        [Tooltip("체력이 이 비율 이하가 되면 한 번 광폭화한다. 0이면 쓰지 않는다."),Range(0,1)] public float rageBelow;
        [Tooltip("광폭화 뒤의 공격력, 이동 속도, 공격 속도 배율"),Min(.1f)] public float rageAttack=1, rageMove=1, rageHaste=1;
        [Header("직업별 외형")]
        [Tooltip("공격하지 않을 때도 무기를 들고 다닌다.")] public bool armed;
        [Tooltip("다른 손에 든 무기나 방패. 정면 방어 각도가 있으면 방패로 그린다.")] public Sprite offhand;
        [Tooltip("평소에 무기를 든 각도"),Range(-90,180)] public float carryAngle=60;
        [Tooltip("공중에 떠서 오르내리는 높이. 0이면 걷는다."),Min(0)] public float hover;
        [Tooltip("이동할 때 기본 그림과 준비 그림을 번갈아 보여 날갯짓처럼 만든다.")] public bool flap;
        [Tooltip("정예의 발밑 문양과 불티 색. 알파가 0이면 그리지 않는다.")] public Color aura=Color.clear;

        // 한 방에 몰리지 않도록 수를 제한하는 원거리 몬스터
        public bool Ranged => tactic==EnemyTactic.KeepDistance || style==Style.Ranged || Shoots;
        bool Shoots => motion is AttackMotion.Shoot or AttackMotion.Cast;

        // 기존 사거리, 준비, 후딜 값을 그대로 쓰는 기본 공격
        public EnemyStrike BasicStrike() => new()
        {
            title=string.IsNullOrEmpty(basicTitle)?displayName:basicTitle, motion=motion,
            shape=Shoots?StrikeShape.Line:StrikeShape.Arc,
            range=attackRange, size=Shoots?shotWidth:attackAngle,
            windup=windup, strike=strikeSeconds, hitPoint=hitPoint, recovery=recovery, cooldown=attackCooldown
        };

        // 장비 시너지 집계와 분리된 공격 판정 정보다.
        public TagSet attackTags = new TagSet();
        [Tooltip("이 몬스터의 속성 공격이 플레이어에게 거는 상태이상. 비워 두면 속성의 기본 상태이상을 쓴다.")]
        public StatusEffectData status;
        // 속성 변이 여부는 공격 속성에서 바로 읽으므로 따로 어긋날 수 없다.
        public ElementTag Element => attackTags?.elementTags!=null && attackTags.elementTags.Length>0 ? attackTags.elementTags[0] : ElementTag.NonElemental;
    }
}
