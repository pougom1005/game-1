using System.Collections.Generic;
using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    public readonly struct SkillCast
    {
        public readonly Health Target;
        public readonly Vector2 Origin, Center, Direction;
        public SkillCast(Health target, Vector2 origin, Vector2 center, Vector2 direction)
        {
            Target = target;
            Origin = origin;
            Center = center;
            Direction = direction;
        }
    }

    public sealed class SkillTargetingSystem
    {
        readonly ContactFilter2D targetFilter, travelFilter, wallFilter;
        readonly int wallBits;
        readonly List<Collider2D> parts = new(32);
        readonly List<RaycastHit2D> hits = new(16);
        readonly List<Health> nearby = new(32);
        readonly HashSet<Health> seen = new();
        float cachedRadius;

        public SkillTargetingSystem(LayerMask targets, LayerMask walls)
        {
            wallBits = walls.value;
            var filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(targets);
            targetFilter = filter;
            filter.SetLayerMask(targets.value | walls.value);
            travelFilter = filter;
            filter.SetLayerMask(walls);
            filter.useTriggers = false;
            wallFilter = filter;
        }

        public void BeginFrame() => cachedRadius = -1;
        static bool Valid(Health unit) => unit && unit.isActiveAndEnabled && !unit.IsDead && unit.Team != Faction.Player;

        void Query(Vector2 center, float range, List<Health> result)
        {
            result.Clear();
            seen.Clear();
            Physics2D.OverlapCircle(center, range, targetFilter, parts);
            foreach (var part in parts)
            {
                var unit = part.GetComponentInParent<Health>();
                if (Valid(unit) && seen.Add(unit)) result.Add(unit);
            }
        }

        static bool InSector(Vector2 offset, Vector2 direction, float angle)
            => angle >= 360 || offset.sqrMagnitude < .000001f ||
                Vector2.Dot(offset.normalized, direction) >= Mathf.Cos(angle * .5f * Mathf.Deg2Rad) - .00001f;

        // 시전자 앞으로 곧게 뻗은 줄기의 폭 안에 있는지 확인한다. 길이는 거리로 먼저 거른다.
        static bool InBeam(Vector2 offset, Vector2 direction, float half) =>
            offset.sqrMagnitude < .000001f || (Vector2.Dot(offset, direction) >= 0 && Mathf.Abs(direction.x * offset.y - direction.y * offset.x) <= half);

        public bool TrySelect(SkillInstance skill, Vector2 aim, out SkillCast cast)
        {
            var d = skill.Data;
            Vector2 origin = skill.Owner.transform.position;
            cast = default;
            if (d.targeting == SkillTarget.Self)
            {
                cast = new SkillCast(skill.Owner.Stats.Health, origin, origin, aim);
                return true;
            }
            bool around = d.targeting == SkillTarget.AroundOwner;
            bool aimed = d.targeting == SkillTarget.Aim;
            float radius = d.radius * skill.Size;
            float range = around || d.autoAim ? radius : d.searchRange * CombatRulesData.Reach;
            if (aimed && d.execution == SkillExecution.Projectile)
            {
                var start = origin + (aim * d.launchOffset.x + Vector2.Perpendicular(aim) * d.launchOffset.y) * CombatRulesData.Reach;
                if (!Trace(start, aim, range, d.projectileRadius * skill.Size, skill.Owner.transform, out var victim, out _) || !victim)
                    return false;
                cast = new SkillCast(victim, origin, victim.transform.position, aim);
                return true;
            }
            // 같은 프레임에 준비된 스킬끼리 탐색 결과를 공유한다.
            if (range > cachedRadius)
            {
                cachedRadius = range;
                Query(origin, range, nearby);
            }
            Health chosen = null;
            float best = range * range;
            int eligible = 0;
            foreach (var unit in nearby)
            {
                if (!Valid(unit)) continue;
                Vector2 offset = (Vector2)unit.transform.position - origin;
                float sq = unit.DistanceTo(origin);
                sq *= sq;
                if (sq > range * range) continue;
                if ((around || aimed) && !InSector(offset, aim, d.angle)) continue;
                if (d.execution == SkillExecution.Melee && sq > radius * radius) continue;
                if (d.targeting == SkillTarget.Random)
                {
                    if (Random.Range(0, ++eligible) != 0) continue;
                }
                else if (sq > best) continue;
                best = sq;
                chosen = unit;
            }
            if (!chosen) return false;
            Vector2 destination = chosen.transform.position;
            Vector2 direction = aimed || around ? aim : (destination - origin).normalized;
            if (direction.sqrMagnitude < .001f) direction = aim;
            var center = around || d.execution == SkillExecution.Melee ? origin : destination;
            cast = new SkillCast(chosen, origin, center, direction);
            return true;
        }

        // 적이 없을 때 조준 방향으로 쓰는 시전 정보. 범위형은 사거리 안의 조준 지점에 놓는다.
        internal SkillCast Untargeted(SkillInstance skill, Vector2 aim)
        {
            var d = skill.Data;
            Vector2 origin = skill.Owner.transform.position;
            bool ahead = d.targeting != SkillTarget.AroundOwner && (d.execution == SkillExecution.Area || d.execution == SkillExecution.PersistentArea);
            return new SkillCast(null, origin, ahead ? origin + aim * Mathf.Max(0, d.searchRange * CombatRulesData.Reach) : origin, aim);
        }

        internal void Area(Vector2 center, Vector2 direction, CommonSkillData data, float radius, List<Health> result)
        {
            Query(center, radius, result);
            float half = data.beamWidth > 0 ? data.beamWidth * .5f * radius / data.radius : 0;
            for (int i = result.Count - 1; i >= 0; i--)
            {
                Vector2 offset = (Vector2)result[i].transform.position - center;
                if (result[i].DistanceTo(center) > radius ||
                    !(half > 0 ? InBeam(offset, direction, half + result[i].Girth) : InSector(offset, direction, data.angle)))
                    result.RemoveAt(i);
            }
        }

        // 지속 효과가 겨누던 적을 계속 노릴 수 있는지 확인한다.
        internal static bool InReach(Health unit, Vector2 center, float range) => Valid(unit) && unit.DistanceTo(center) <= range;

        // 중심에서 가장 가까운 살아 있는 적. 범위 안에 없으면 null이다.
        internal Health Closest(Vector2 center, float range, List<Health> buffer)
        {
            Query(center, range, buffer);
            Health chosen = null;
            float best = range;
            foreach (var unit in buffer)
            {
                float distance = unit.DistanceTo(center);
                if (distance > best) continue;
                best = distance;
                chosen = unit;
            }
            return chosen;
        }

        internal static bool Attackable(Health unit) => Valid(unit) && !unit.Untouchable;
        // 벽까지의 거리. 막힌 곳이 없으면 -1이다. 벽과 플레이어가 같은 레이어를 쓰므로 체력이 있는 대상은 벽으로 보지 않는다.
        float WallDistance(Vector2 from, Vector2 to)
        {
            float nearest = -1;
            Physics2D.Linecast(from, to, wallFilter, hits);
            foreach (var hit in hits)
                if ((nearest < 0 || hit.distance < nearest) && !hit.collider.GetComponentInParent<Health>()) nearest = hit.distance;
            return nearest;
        }
        internal bool Blocked(Vector2 from, Vector2 to) => WallDistance(from, to) >= 0;

        // 도착점까지 가는 길에 벽이 있으면 벽 앞 여유 거리에서 멈춘 위치를 돌려준다.
        internal Vector2 Reach(Vector2 from, Vector2 to, float margin)
        {
            float distance = WallDistance(from, to);
            return distance < 0 ? to : Vector2.MoveTowards(from, to, Mathf.Max(0, distance - margin));
        }

        // 벽에 가리지 않은 가장 가까운 적
        internal Health ClosestVisible(Vector2 center, float range, List<Health> buffer)
        {
            Query(center, range, buffer);
            Health chosen = null;
            float best = range;
            foreach (var unit in buffer)
            {
                float distance = unit.DistanceTo(center);
                if (distance > best || !Attackable(unit) || Blocked(center, unit.transform.position)) continue;
                best = distance;
                chosen = unit;
            }
            return chosen;
        }

        // 한 프레임의 이동 경로 전체를 검사해서 얇은 벽을 통과하지 않는다.
        internal bool Trace(Vector2 start, Vector2 direction, float distance, float radius, Transform owner, out Health target,
            out Vector2 point, HashSet<Health> ignore = null)
        {
            target = null;
            point = start;
            Physics2D.CircleCast(start, radius, direction, travelFilter, hits, distance);
            foreach (var hit in hits)
            {
                var part = hit.collider;
                point = hit.centroid;
                if (part.transform.IsChildOf(owner)) continue;
                if ((wallBits & (1 << part.gameObject.layer)) != 0 && !part.isTrigger) return true;
                var unit = part.GetComponentInParent<Health>();
                if (!Valid(unit) || (ignore != null && ignore.Contains(unit))) continue;
                target = unit;
                return true;
            }
            return false;
        }
    }
}
