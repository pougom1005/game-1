using UnityEngine;

namespace DarkFantasy.Data
{
    public enum EnemyRank { Normal, Elite, Boss }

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
        public EnemyController prefab;
        public EnemyRank rank;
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

        // 기존 사거리, 준비, 후딜 값을 그대로 쓰는 기본 공격
        public EnemyStrike BasicStrike() => new()
        {
            title=displayName, motion=motion,
            shape=motion==AttackMotion.Shoot?StrikeShape.Line:StrikeShape.Arc,
            range=attackRange, size=motion==AttackMotion.Shoot?shotWidth:attackAngle,
            windup=windup, strike=strikeSeconds, hitPoint=hitPoint, recovery=recovery, cooldown=attackCooldown
        };

        // 장비 시너지 집계와 분리된 공격 판정 정보다.
        public TagSet attackTags = new TagSet();
    }
}
