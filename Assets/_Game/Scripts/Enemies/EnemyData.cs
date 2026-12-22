using UnityEngine;

namespace DarkFantasy.Data
{
    public enum EnemyRank { Normal, Elite, Boss }

    [CreateAssetMenu(menuName = "Dark Fantasy/Enemy", fileName = "EnemyData")]
    public sealed class EnemyData : ScriptableObject
    {
        public string id, displayName;
        [TextArea] public string description;
        public Sprite icon, sprite;
        public EnemyController prefab;
        public EnemyRank rank;
        public ScriptableObject rewards;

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
