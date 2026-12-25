using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    public static class SkillExecutor
    {
        public static bool Execute(SkillInstance skill, SkillCast cast)
        {
            var d = skill.Data;
            switch (d.execution)
            {
                case SkillExecution.Chain:
                    if (!cast.Target) return false;
                    // 첫 적중만 처리하고 연쇄 횟수와 중복 방지는 감전 시스템에 맡긴다.
                    SkillBolt.Show(skill.Owner.GetComponentInChildren<SpriteRenderer>(), cast.Origin, cast.Target.transform.position, d.tint);
                    Hit(skill, cast.Target);
                    break;
                case SkillExecution.SelfBuff:
                    if (!d.status) return false;
                    var owner = skill.Owner.Stats.Health;
                    owner.Effects.Apply(d.status, new StatusEffectContext(skill.Owner.Damage(d, owner)));
                    break;
                case SkillExecution.Projectile:
                    if (d.projectileSpeed <= 0 || d.searchRange <= 0) return false;
                    LaunchProjectiles(skill, cast);
                    break;
                case SkillExecution.OwnerState:
                    if (d.duration <= 0) return false;
                    SkillEffect.Launch(skill, cast);
                    break;
                case SkillExecution.PersistentArea:
                    if (d.tickInterval <= 0 || d.duration <= 0) return false;
                    SkillEffect.Launch(skill, cast);
                    break;
                case SkillExecution.Area:
                case SkillExecution.Melee:
                    SkillEffect.Launch(skill, cast);
                    break;
                default: return false;
            }
            return true;
        }

        static void LaunchProjectiles(SkillInstance skill, SkillCast cast)
        {
            var rules = skill.Owner.Synergies;
            int extra = rules ? Mathf.Max(0, Mathf.RoundToInt(rules.SkillBonus(SynergyEffect.ExtraShots, skill.Data))) : 0;
            // 한 번의 발사에만 공유하는 적중 기록이다. 중앙 탄환을 먼저 처리한다.
            var hits = extra > 0 && !rules.allowRepeatedHits ? new System.Collections.Generic.HashSet<Health>() : null;
            var blasted = hits != null && skill.Data.blastRadius > 0 ? new System.Collections.Generic.HashSet<Health>() : null;
            SkillEffect.Launch(skill, cast, hits, blasted: blasted);
            for (int i = 1; i <= extra; i++)
            {
                int step = (i % 2 == 1 ? 1 : -1) * ((i + 1) / 2);
                Vector2 direction = Quaternion.Euler(0, 0, step * rules.spreadDegrees) * (Vector3)cast.Direction;
                Vector2 origin = cast.Origin + Vector2.Perpendicular(cast.Direction) * (step * rules.lateralSpacing * CombatRulesData.Reach);
                SkillEffect.Launch(skill, new SkillCast(cast.Target, origin, cast.Center, direction), hits, rules.extraDamageMultiplier, blasted);
            }
        }

        // baseDamage는 폭발처럼 스킬의 Base Damage와 다른 피해를 줄 때만 넣는다.
        internal static void Hit(SkillInstance skill, Health target, float multiplier = 1, float? baseDamage = null)
        {
            // 마을에서는 이펙트만 재생하고 어떤 대상에도 피해를 주지 않는다.
            if (!skill.Active || skill.Owner.InTown || !target || target.IsDead || target.Team == Faction.Player) return;
            var d = skill.Data;
            var hit = skill.Owner.Damage(d, target, multiplier, baseDamage);
            target.TakeDamage(hit);
            // 태그에서 이미 처리한 원소는 발동 확률까지 포함해 다시 판정하지 않는다.
            if (!target.IsDead && d.status && System.Array.IndexOf(d.tags.elementTags, d.status.element) < 0)
                target.Effects.Apply(d.status, new StatusEffectContext(hit), chanceScale: d.statusChance);
        }
    }
}
