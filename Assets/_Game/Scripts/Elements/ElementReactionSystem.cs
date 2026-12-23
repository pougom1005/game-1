using System.Collections.Generic;
using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    public static class ElementReactionSystem
    {
        public static float ReactionRange(Health center, float radius)
        {
            var wind = center.Effects.Get(StatusEffectType.Spread);
            return radius * (wind == null ? 1 : wind.Data.reactionRadiusMultiplier);
        }

        // 범위 판정은 대상 중심 기준이며 다중 콜라이더도 한 대상만 반환한다.
        static Health Nearest(Health origin, float radius, HashSet<Health> visited, List<Collider2D> buffer)
        {
            var filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(1 << origin.gameObject.layer);
            Vector2 point = origin.transform.position;
            // 큰 몬스터는 중심이 아니라 몸의 가장자리부터 거리를 잰다.
            radius += origin.Girth;
            Physics2D.OverlapCircle(point, radius, filter, buffer);
            Health nearest = null;
            float best = radius * radius;
            foreach (var part in buffer)
            {
                var target = part.GetComponentInParent<Health>();
                if (!target || target.IsDead || visited.Contains(target) || target.Team == Faction.Player) continue;
                float distance = target.DistanceTo(point);
                distance *= distance;
                if (distance > best) continue;
                // 등거리일 때 물리 엔진의 반환 순서에 따라 연쇄 경로가 바뀌지 않게 한다.
                if (nearest && distance == best)
                {
                    Vector3 delta = target.transform.position - nearest.transform.position;
                    if (delta.y > 0 || (delta.y == 0 && delta.x >= 0)) continue;
                }
                best = distance;
                nearest = target;
            }
            return nearest;
        }

        internal static void Chain(StatusEffectInstance effect, int stacks)
        {
            var data = effect.Data;
            var current = effect.Target;
            if (current.Team == Faction.Player) return;
            var visited = new HashSet<Health> { current };
            var buffer = new List<Collider2D>();
            float damage = data.amount;
            int limit = stacks * (data.targetsPerStack + Mathf.RoundToInt(effect.Bonus(SynergyEffect.ChainTargets)));
            for (int i = 0; i < limit; i++)
            {
                var next = Nearest(current, data.radius, visited, buffer);
                if (!next) break;
                visited.Add(next);
                StatusEffectController.Deal(effect, next, damage);
                current = next;
                damage *= 1 - data.chainFalloff;
            }
        }

        internal static void Spread(StatusEffectInstance wind)
        {
            var center = wind.Target;
            if (center.Team == Faction.Player || wind.Context.FromSpread) return;
            var sources = new List<StatusEffectInstance>();
            foreach (var item in center.Effects.Active)
                if (item != wind && item.Data.spreadable && item.HasOriginal) sources.Add(item);
            if (sources.Count == 0) return;

            var visited = new HashSet<Health> { center };
            var buffer = new List<Collider2D>();
            // 확산 자체는 기본 반경을 쓰며, 이후 반응용 반경만 별도로 확대한다.
            for (int i = 0; i < wind.Data.targetsPerStack; i++)
            {
                float radius = wind.Data.radius * (1 + wind.Bonus(SynergyEffect.SpreadRadius));
                var next = Nearest(center, radius, visited, buffer);
                if (!next) break;
                visited.Add(next);
                foreach (var source in sources)
                    next.Effects.Apply(source.Data, new StatusEffectContext(source.Context.Hit, true), wind.Data.spreadStacks);
            }
        }
    }
}
