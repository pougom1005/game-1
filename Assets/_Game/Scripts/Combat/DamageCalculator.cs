using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    public enum DamageCause { Other, Weapon, Skill, Status, Relic }
    public interface IDamageable
    {
        bool IsDead { get; }
        DamageResult TakeDamage(DamageInfo info);
    }

    public readonly struct DamageInfo
    {
        public readonly bool Environment;
        public readonly GameObject Attacker;
        public readonly Faction SourceTeam;
        public readonly IDamageable Target;
        public readonly TagSet Tags;
        public readonly StatusEffectData StatusSource;
        public readonly int Depth;
        public readonly ItemData Item;
        public readonly RelicInstance OriginRelic;
        public readonly SynergyController Synergies;
        public readonly SynergyModifiers Bonuses;
        public readonly float AttackPortion;
        internal readonly float BasicBonus,MeleeBonus,OutgoingBonus,TagBonus;
        public DamageCause Cause => IsStatusDamage ? DamageCause.Status :
            OriginRelic != null ? DamageCause.Relic : Item is CommonSkillData ? DamageCause.Skill :
            Item is WeaponData ? DamageCause.Weapon : DamageCause.Other;
        public bool IsStatusDamage => StatusSource != null;
        // Attacker가 모든 공격의 소유자다. 상태이상과 연쇄 피해도 처음 공격한 쪽을 그대로 물려받는다.
        // 무기나 장판처럼 소유자 아래에 붙은 오브젝트가 낸 피해도 같은 소유자로 본다.
        public bool OwnedBy(Component unit) => Attacker && unit && Attacker.transform.IsChildOf(unit.transform);
        public readonly float BaseDamage, Multiplier, CriticalChance, CriticalMultiplier;

        public DamageInfo(GameObject attacker, IDamageable target, WeaponData weapon, StatValues stats)
            : this(attacker, target, Faction.Player, weapon.tags, stats.TotalAttack(weapon.attackPower),
                weapon.damageMultiplier, stats.criticalChance, stats.criticalMultiplier, item: weapon) { }

        // 몬스터는 장비를 만들지 않고 공격용 태그만 전달한다.
        public DamageInfo(GameObject attacker, IDamageable target, Faction team, TagSet tags,
            float power, float multiplier, float criticalChance, float criticalMultiplier,
            StatusEffectData statusSource = null, int depth = 0, ItemData item = null, RelicInstance originRelic = null,
            SynergyModifiers snapshot = null, float? attackPortion = null,bool environment=false)
        {
            Environment=environment;
            BasicBonus=MeleeBonus=OutgoingBonus=TagBonus=0;
            if(team==Faction.Player && attacker && attacker.TryGetComponent<CharacterStats>(out var stats))
            {
                BasicBonus=stats.BasicBonus;
                MeleeBonus=stats.MeleeBonus;
                OutgoingBonus=stats.OutgoingBonus;
                TagBonus=stats.DamageBonus(tags,statusSource,item);
            }
            if (attacker && team==Faction.Enemy && attacker.TryGetComponent<Health>(out var source)) power*=1+source.ZoneAttack;
            Synergies = attacker && team == Faction.Player ? attacker.GetComponent<SynergyController>() : null;
            Bonuses = snapshot ?? (Synergies ? Synergies.Bonuses : null);
            AttackPortion = attackPortion ?? power;
            Item = item;
            OriginRelic = originRelic;
            StatusSource = statusSource;
            Depth = depth;
            Attacker = attacker;
            SourceTeam = team;
            Target = target;
            Tags = tags;
            BaseDamage = power;
            Multiplier = multiplier;
            CriticalChance = criticalChance;
            CriticalMultiplier = criticalMultiplier;
        }
    }

    public readonly struct DamageResult
    {
        public readonly DamageInfo Info;
        public readonly bool IsCritical;
        public readonly float FinalDamage;

        public DamageResult(DamageInfo info, bool critical, float damage)
        {
            Info = info;
            IsCritical = critical;
            FinalDamage = damage;
        }
    }

    public static class DamageCalculator
    {
        // 유물의 태그 조건부 피해도 기존 피해 증가와 같은 단계에서 합산한다.
        static float Combine(bool multiply, float skill, float melee, float ranged, float basic, float elemental)
            => multiply ? (1+skill)*(1+melee)*(1+ranged)*(1+basic)*(1+elemental)
                : 1+skill+melee+ranged+basic+elemental;

        public static float CriticalChance(DamageInfo hit)
        {
            float added = hit.Bonuses?.Value(SynergyEffect.Critical, Scope(hit), TagCounter.Mask(hit.Tags)) ?? 0;
            return Mathf.Clamp01(hit.CriticalChance + added);
        }

        static EffectScope Scope(DamageInfo hit) => hit.IsStatusDamage ? EffectScope.Status :
            hit.Item is CommonSkillData ? EffectScope.Skill : hit.Item is WeaponData ? EffectScope.Weapon : EffectScope.Other;

        public static float ApplyDefense(float damage, float defense)
            => damage * 100f / (100f + Mathf.Max(0f, defense));

        // 방어력 감소는 방어 공식 전에, 받는 피해 증가는 그 뒤에 독립 적용한다.
        public static DamageResult Calculate(DamageInfo info, float defense, float takenIncrease)
            => Resolve(info,defense,takenIncrease,true);

        // 미리보기는 일반 적중 한 번을 기준으로 하며 전투 난수와 피해 이벤트를 소비하지 않는다.
        public static float Preview(DamageInfo info) => Resolve(info,0,0,false).FinalDamage;

        static DamageResult Resolve(DamageInfo info,float defense,float takenIncrease,bool rollCritical)
        {
            var mods = info.Bonuses;
            var scope = Scope(info);
            int mask = info.IsStatusDamage ? 1 << TagCounter.Key(info.StatusSource.element) : TagCounter.Mask(info.Tags);
            float Bonus(SynergyEffect type) => mods?.Value(type,scope,mask) ?? 0;
            // 물리 공격력은 고정 스킬 피해가 아닌 공격력 계수 부분에만 반영한다.
            float damage = (info.BaseDamage + info.AttackPortion * Bonus(SynergyEffect.Attack)) * info.Multiplier;
            // 영구 피해 보너스는 기존 공격 유형별 계산과 전체 피해 단계에 합류한다.
            float melee=(mask & (1<<TagCounter.Key(AttackTag.Melee)))!=0?info.MeleeBonus:0;
            float basic=info.Cause==DamageCause.Weapon?info.BasicBonus:0;
            damage *= Combine(info.Synergies && info.Synergies.multiplyDamageBonuses, Bonus(SynergyEffect.SkillDamage),
                Bonus(SynergyEffect.MeleeDamage)+melee, Bonus(SynergyEffect.RangedDamage),
                Bonus(SynergyEffect.BasicDamage)+basic, Bonus(SynergyEffect.ElementDamage)+info.TagBonus);
            float chance = CriticalChance(info);
            bool critical = rollCritical && (chance >= 1f || (chance > 0f && Random.value < chance));
            if (critical) damage *= info.CriticalMultiplier;
            if (!info.Environment && (!info.StatusSource || !info.StatusSource.ignoreDefense))
                damage = ApplyDefense(damage, defense * (1 - Mathf.Clamp01(Bonus(SynergyEffect.Penetration))));
            if (mods != null)
            {
                bool blessed = info.Synergies && info.Synergies.Blessed;
                damage *= 1 + info.OutgoingBonus + mods.Value(SynergyEffect.Outgoing,scope,mask,blessed);
            }
            else damage *= 1+info.OutgoingBonus;
            return new DamageResult(info, critical, Mathf.Max(0, damage * (1f + takenIncrease)));
        }
    }
}
