using System;
using UnityEngine;

namespace DarkFantasy.Data
{
    // 에셋에 번호로 저장된다. 빈 번호는 삭제한 효과이므로 다시 쓰지 않는다.
    public enum SynergyEffect
    {
        Attack = 0, Critical = 1, SkillDamage = 2, SkillSize = 3, Penetration = 4, MeleeDamage = 5, ExtraShots = 6,
        RangedDamage = 7, BasicDamage = 8, FreezeDuration = 13, ChainTargets = 15, ElementDamage = 17, SpreadRadius = 18,
        CollapseRate = 19, PoisonSpeed = 20, Outgoing = 22, CurseRate = 23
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
        // 0단계는 태그가 없어도 적용되는 기본 효과다.
        [Min(0)] public int tier;
        [Min(0)] public int required;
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

        // 태그로 도달한 단계에 유물이 올려 주는 단계를 더한다. 가장 높은 단계에서 멈춘다.
        public SynergyTierData At(int count, int raised)
        {
            var best = At(count);
            if (raised <= 0) return best;
            int goal = (best?.tier ?? 0) + raised;
            foreach (var t in tiers)
                if (t.tier <= goal && (best == null || t.tier > best.tier)) best = t;
            return best;
        }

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
