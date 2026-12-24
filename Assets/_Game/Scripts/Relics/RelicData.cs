using UnityEngine;

namespace DarkFantasy.Data
{
    // 기존 희귀·영웅·전설 데이터의 직렬화 번호를 유지한다.
    public enum RelicRarity { Normal=0, Rare=2, Epic=3, Legendary=4, Special=5 }

    [CreateAssetMenu(menuName = "Dark Fantasy/Relic", fileName = "RelicData")]
    public sealed class RelicData : SharedItemData
    {
        public override SharedItemType ItemType => SharedItemType.Relic;
        [Tooltip("표시용 등급입니다. 미지정 에셋은 노말 색상을 사용합니다.")]
        public RelicRarity rarity;
        public RelicEffect[] effects = System.Array.Empty<RelicEffect>();
        [Tooltip("장착하는 동안 시너지 단계를 바로 올린다. 태그 개수는 바꾸지 않으며 마지막 단계를 넘지 않는다.")]
        public SynergyTierBonus[] synergyTiers = System.Array.Empty<SynergyTierBonus>();
        [Min(0), Tooltip("장착하는 동안 모든 시너지 단계를 함께 올린다. 0이면 사용하지 않는다.")]
        public int allSynergyTiers;
    }

    [System.Serializable]
    public sealed class SynergyTierBonus
    {
        public SynergyData synergy;
        [Min(1)] public int tiers = 1;
    }

    public enum RelicAction { Modify, Heal, Damage, ApplyStatus }
    public enum RelicTrigger { Always, HealthRatio, HasStatus, PlayerState, BasicHit, SkillHit,
        DirectHit, Critical, Damaged, Kill, DodgeStarted, DodgeCompleted, StatusApplied, SkillCast }
    public enum StatKind { MaxHealth, Attack, Defense, MoveSpeed, AttackSpeed, CritChance, CritMultiplier,
        CooldownReduction, SkillCooldownReduction, BasicDamage, MeleeDamage, OutgoingDamage,
        // 아래는 공격 태그, 상태이상, 스킬별로 조회하는 비율 보정이다. 저장된 번호를 지키기 위해 끝에만 추가한다.
        PhysicalDamage, MagicSkillDamage, RangedDamage, FireDamage, LightDamage, DarknessDamage, ElementalDamage,
        BurnDamage, ShockDamage, PoisonDamage, FreezeDuration, CurseEffect,
        MagicSkillArea, SkillArea, ProjectileSpeed, DamageTaken }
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
