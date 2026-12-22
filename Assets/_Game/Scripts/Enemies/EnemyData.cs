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

        // 장비 시너지 집계와 분리된 공격 판정 정보다.
        public TagSet attackTags = new TagSet();
    }
}
