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
        public static float CriticalChance(DamageInfo hit)
        {
            float added = hit.Bonuses?.Value(SynergyEffect.Critical, Scope(hit), TagCounter.Mask(hit.Tags)) ?? 0;
            return Mathf.Clamp01(hit.CriticalChance + added);
        }

        // 시너지까지 더한 공격력. 고정 스킬 피해가 아닌 공격력 부분에만 시너지를 곱한다.
        public static float Attack(DamageInfo hit) => hit.BaseDamage + hit.AttackPortion *
            (hit.Bonuses?.Value(SynergyEffect.Attack, Scope(hit), TagCounter.Mask(hit.Tags)) ?? 0);

        static EffectScope Scope(DamageInfo hit) => hit.IsStatusDamage ? EffectScope.Status :
            hit.Item is CommonSkillData ? EffectScope.Skill : hit.Item is WeaponData ? EffectScope.Weapon : EffectScope.Other;

        public static float ApplyDefense(float damage, float defense)
            => damage * 100f / (100f + Mathf.Max(0f, defense));

        // 방어력 감소는 방어 공식 전에, 받는 피해 증가는 그 뒤에 독립 적용한다.
        // curse는 대상에게 걸린 저주의 증가율이다. 빛의 증가율과 더하기 위해 다른 받는 피해 증가와 나눠 받는다.
        public static DamageResult Calculate(DamageInfo info, float defense, float takenIncrease, float curse = 0)
            => Resolve(info,defense,takenIncrease,curse,true);

        // 미리보기는 일반 적중 한 번을 기준으로 하며 전투 난수와 피해 이벤트를 소비하지 않는다.
        public static float Preview(DamageInfo info) => Resolve(info,0,0,0,false).FinalDamage;

        // 기본 피해 → 공격력 → 종류별 배율(서로 곱연산) → 치명타 → 방어력 → 빛과 저주(서로 합연산) 순서로 계산한다.
        static DamageResult Resolve(DamageInfo info,float defense,float takenIncrease,float curse,bool rollCritical)
        {
            var mods = info.Bonuses;
            var scope = Scope(info);
            int mask = info.IsStatusDamage ? 1 << TagCounter.Key(info.StatusSource.element) : TagCounter.Mask(info.Tags);
            float Bonus(SynergyEffect type) => mods?.Value(type,scope,mask) ?? 0;
            // 상태이상 피해는 해당 데이터의 Bonuses에서 고른 보정만 받는다.
            bool Gets(StatusBonus bonus) => !info.StatusSource || (info.StatusSource.bonuses & bonus) != 0;
            // 물리 공격력은 고정 스킬 피해가 아닌 공격력 계수 부분에만 반영한다.
            float damage = (info.BaseDamage + info.AttackPortion * Bonus(SynergyEffect.Attack)) * info.Multiplier;
            // 영구 피해 보너스는 같은 종류의 시너지 보너스와 더한다.
            float melee=(mask & (1<<TagCounter.Key(AttackTag.Melee)))!=0?info.MeleeBonus:0;
            float basic=info.Cause==DamageCause.Weapon || info.StatusSource && Gets(StatusBonus.Basic)
                ? (mods?.Value(SynergyEffect.BasicDamage,EffectScope.Weapon,mask) ?? 0)+info.BasicBonus : 0;
            damage *= (1+Bonus(SynergyEffect.SkillDamage)) * (1+Bonus(SynergyEffect.MeleeDamage)+melee) *
                (1+Bonus(SynergyEffect.RangedDamage)) * (1+basic) *
                (1+(Gets(StatusBonus.Element)?Bonus(SynergyEffect.ElementDamage):0)) * (1+(Gets(StatusBonus.Gear)?info.TagBonus:0));
            float chance = CriticalChance(info);
            bool critical = rollCritical && (chance >= 1f || (chance > 0f && Random.value < chance));
            if (critical) damage *= info.CriticalMultiplier;
            if (!info.Environment && (!info.StatusSource || !info.StatusSource.ignoreDefense))
                damage = ApplyDefense(damage, defense * (1 - Mathf.Clamp01(Bonus(SynergyEffect.Penetration))));
            if (Gets(StatusBonus.Gear)) damage *= 1 + info.OutgoingBonus;
            float light = mods != null && Gets(StatusBonus.Light) ?
                mods.Value(SynergyEffect.Outgoing,scope,mask,info.Synergies && info.Synergies.Blessed) : 0;
            damage *= 1 + light + (Gets(StatusBonus.Curse) ? curse : 0);
            return new DamageResult(info, critical, Mathf.Max(0, damage * (1f + takenIncrease)));
        }
    }
}
