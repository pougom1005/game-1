using UnityEngine;

namespace DarkFantasy.Data
{
    public enum RelicRarity { Common, Uncommon, Rare, Epic, Legendary }

    [CreateAssetMenu(menuName = "Dark Fantasy/Relic", fileName = "RelicData")]
    public sealed class RelicData : SharedItemData
    {
        public override SharedItemType ItemType => SharedItemType.Relic;
        [Tooltip("표시용 등급입니다. 미지정 에셋은 일반 색상을 사용합니다.")]
        public RelicRarity rarity;
        public RelicEffect[] effects = System.Array.Empty<RelicEffect>();
    }

    public enum RelicAction { Modify, Heal, Damage, ApplyStatus }
    public enum RelicTrigger { Always, HealthRatio, HasStatus, PlayerState, BasicHit, SkillHit,
        DirectHit, Critical, Damaged, Kill, DodgeStarted, DodgeCompleted, StatusApplied, SkillCast }
    public enum StatKind { MaxHealth, Attack, Defense, MoveSpeed, AttackSpeed, CritChance, CritMultiplier,
        CooldownReduction, SkillCooldownReduction }
    public enum ModifierMode { Flat, Percent }

    [System.Serializable]
    public sealed class RelicEffect
    {
        public RelicTrigger trigger;
        public RelicAction action;
        public StatKind stat;
        public ModifierMode mode;
        [Tooltip("비율은 0.2 = 20%. 감소 효과는 음수로 지정합니다.")]
        public float amount;
        [Range(0,1)] public float threshold;
        public StatusEffectType requiredStatus;
        public PlayerState requiredState;
        public StatusEffectData status;
        [Range(0,1)] public float chance = 1;
        [Min(0)] public float cooldown, duration;
        public GameObject visualEffect;
        public AudioClip sound;
    }
}
