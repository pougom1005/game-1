using System;
using System.Collections.Generic;
using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    // 단계가 바뀔 때만 새 목록을 만든다. 이미 부여한 효과는 이전 목록을 보관할 수 있다.
    public sealed class SynergyModifiers
    {
        readonly Dictionary<SynergyEffect, StatModifier> effects;
        // 상태이상의 최대 중첩은 효과가 아니라 단계로 정하므로 함께 보관한다.
        readonly int[] tiers = new int[TagCounter.Kinds];
        public int Tier(ElementTag element) => tiers[TagCounter.Key(element)];
        public int Count => effects.Count;
        internal SynergyModifiers(SynergyModifiers previous = null)
        {
            effects = previous == null ? new() : new(previous.effects);
            if (previous != null) Array.Copy(previous.tiers, tiers, tiers.Length);
        }

        internal void Replace(SynergyData source, SynergyTierData oldTier, SynergyTierData tier)
        {
            tiers[source.Key] = tier?.tier ?? 0;
            if (oldTier != null)
                foreach (var e in oldTier.effects) effects.Remove(e.effect);
            if (tier != null)
                foreach (var e in tier.effects) effects[e.effect] = new StatModifier(source, tier.tier, e);
        }

        public StatModifier Modifier(SynergyEffect effect) => effects.TryGetValue(effect, out var mod) ? mod : null;

        public float Value(SynergyEffect effect, EffectScope scope = EffectScope.Status,
            int mask = 0, bool blessed = false)
        {
            var m = Modifier(effect);
            if (m == null || (scope & m.Scope) == 0) return 0;
            if (m.Condition == EffectCondition.Blessed && !blessed) return 0;
            if (m.Condition == EffectCondition.MatchingTag && (mask & (1 << m.SynergySource.Key)) == 0) return 0;
            if (m.Condition == EffectCondition.Elemental && (mask >> (TagCounter.AttackKinds + 1)) == 0) return 0;
            return m.Amount;
        }
    }

    [DisallowMultipleComponent, RequireComponent(typeof(SkillController),typeof(WeaponController))]
    public sealed class SynergyController : MonoBehaviour
    {
        [SerializeField] SynergyData[] definitions = Array.Empty<SynergyData>();
        [Header("상태이상 및 피해 계산")]
        public bool liveStatuses;
        [Min(.01f)] public float minimumPoisonInterval = .05f;
        [Header("추가 투사체 테스트 설정")]
        public float spreadDegrees = 12;
        public float lateralSpacing;
        [Min(0)] public float extraDamageMultiplier = 1;
        public bool allowRepeatedHits;

        readonly SynergyData[] byKey = new SynergyData[TagCounter.Kinds];
        readonly SynergyTierData[] tiers = new SynergyTierData[TagCounter.Kinds];
        public TagCounter Tags { get; } = new();
        public SynergyModifiers Bonuses { get; private set; } = new();
        public event Action Changed;
        SkillController inventory;
        WeaponController weapon;
        PetController pet;
        public bool Blessed => inventory.Stats.Health.Effects.Get(StatusEffectType.Blessing) != null;
        public SynergyData Definition(int key) => byKey[key];
        public SynergyTierData Current(int key) => tiers[key];
        public SynergyTierData Next(int key) => byKey[key]?.Next(Tags.Count(key));
        public int Needed(int key) => Next(key) is SynergyTierData next ? next.required - Tags.Count(key) : 0;
        public IEnumerable<SynergyData> Active
        {
            get { for (int i=0; i<tiers.Length; i++) if (Shown(tiers[i],Tags.Count(i))) yield return byKey[i]; }
        }

        // 태그가 하나도 없는 속성의 0단계 효과는 늘 적용되지만 목록에는 설정에 따라 보여준다.
        public static bool Shown(SynergyTierData tier,int count) =>
            tier != null && (tier.tier > 0 || count > 0 || CombatRulesData.Load().listBaseTiers);

        void Awake()
        {
            inventory = GetComponent<SkillController>();
            weapon = GetComponent<WeaponController>();
            foreach (var data in definitions) if (data) byKey[data.Key] = data;
        }

        void OnEnable()
        {
            Tags.Changed += Refresh;
            inventory.Slots.TagsChanged += Tags.Change;
            inventory.Slots.TagsReplaced += Tags.Replace;
            weapon.EquipmentChanged += Recount;
            pet = inventory.Pet;
            pet.Changed += Recount;
            Recount();
        }

        void OnDisable()
        {
            inventory.Slots.TagsChanged -= Tags.Change;
            inventory.Slots.TagsReplaced -= Tags.Replace;
            weapon.EquipmentChanged -= Recount;
            if (pet) pet.Changed -= Recount;
            Tags.Recount(null);
            Tags.Changed -= Refresh;
        }

        public void Recount() => Tags.Recount(inventory.TagSources());

        void Refresh(int changedMask)
        {
            SynergyModifiers next = null;
            for (int i=0; i<tiers.Length; i++)
            {
                if ((changedMask & (1 << i)) == 0 || !byKey[i]) continue;
                var tier = byKey[i].At(Tags.Count(i),Tags.Raised(i));
                if (tier == tiers[i]) continue;
                next ??= new SynergyModifiers(Bonuses);
                next.Replace(byKey[i],tiers[i],tier);
                tiers[i] = tier;
            }
            if (next != null) Bonuses = next;
            Changed?.Invoke();
        }

        public float SkillBonus(SynergyEffect effect, CommonSkillData data)
            => Bonuses.Value(effect, EffectScope.Skill, TagCounter.Mask(data.tags));
    }
}
