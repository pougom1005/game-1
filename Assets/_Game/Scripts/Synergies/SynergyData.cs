using System;
using UnityEngine;

namespace DarkFantasy.Data
{
    public enum SynergyEffect
    {
        Attack, Critical, SkillDamage, SkillSize, Penetration, MeleeDamage, ExtraShots,
        RangedDamage, BasicDamage, BurnCap, BurnDamage, PressureGain, PressureDamage,
        FreezeDuration, FreezeDamage, ChainTargets, ShockDamage, ElementDamage, SpreadRadius,
        CollapseRate, PoisonSpeed, PoisonDamage, Outgoing, CurseRate
    }

    [Flags]
    public enum EffectScope { Weapon = 1, Skill = 2, Status = 4, Other = 8, Direct = Weapon | Skill, All = 15 }
    public enum EffectCondition { Always, MatchingTag, Elemental, Blessed }
    public enum EffectUnit { Percent, Points, Count }

    [Serializable]
    public sealed class SynergyEffectData
    {
        public SynergyEffect effect;
        public EffectScope scope = EffectScope.All;
        public EffectCondition condition;
        public EffectUnit unit;
        public float value;
    }

    [Serializable]
    public sealed class SynergyTierData
    {
        [Min(1)] public int tier;
        [Min(1)] public int required;
        public SynergyEffectData[] effects = Array.Empty<SynergyEffectData>();
    }

    [CreateAssetMenu(menuName = "Dark Fantasy/Synergy")]
    public sealed class SynergyData : ScriptableObject
    {
        public string id, displayName;
        [TextArea] public string description;
        public Sprite icon;
        public bool elemental;
        public AttackTag attack;
        public ElementTag element;
        public SynergyTierData[] tiers = Array.Empty<SynergyTierData>();
        public int Key => elemental ? TagCounter.Key(element) : TagCounter.Key(attack);

        public SynergyTierData At(int count)
        {
            SynergyTierData best = null;
            foreach (var t in tiers)
                if (count >= t.required && (best == null || t.tier > best.tier)) best = t;
            return best;
        }

        public SynergyTierData Next(int count)
        {
            SynergyTierData next = null;
            foreach (var t in tiers)
                if (count < t.required && (next == null || t.required < next.required)) next = t;
            return next;
        }
    }
}
