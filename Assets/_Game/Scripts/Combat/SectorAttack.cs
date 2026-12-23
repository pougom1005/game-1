using System.Collections.Generic;
using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    // 판정은 스프라이트 크기나 회전 애니메이션을 참조하지 않는다.
    public sealed class SectorAttack : AttackShape
    {
        [SerializeField] LayerMask targets;
        public TagSet TestTags { get; set; }
        readonly List<Collider2D> candidates = new List<Collider2D>(16);
        readonly HashSet<IDamageable> hit = new HashSet<IDamageable>();

        public override void Strike(Vector2 direction, WeaponData weapon, StatValues stats)
        {
            Vector2 origin = transform.position;
            var filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(targets);
            Physics2D.OverlapCircle(origin, weapon.range, filter, candidates);
            hit.Clear();
            float threshold = Mathf.Cos(weapon.angle * 0.5f * Mathf.Deg2Rad);
            foreach (var collider in candidates)
            {
                // 범위와 각도의 기준점은 각 피격 콜라이더의 중심이다.
                Vector2 delta = (Vector2)collider.bounds.center - origin;
                var unit = collider.GetComponentInParent<Health>();
                float reach = weapon.range + (unit ? unit.Girth : 0);
                if (delta.sqrMagnitude > reach * reach ||
                    (delta.sqrMagnitude > 0 && Vector2.Dot(direction, delta.normalized) < threshold - 0.00001f)) continue;
                var target = collider.GetComponentInParent<IDamageable>();
                if (target == null || target.IsDead || collider.transform.IsChildOf(transform) || !hit.Add(target)) continue;
                target.TakeDamage(TestTags == null ? new DamageInfo(gameObject, target, weapon, stats) :
                    new DamageInfo(gameObject, target, Faction.Player, TestTags, stats.TotalAttack(weapon.attackPower),
                        weapon.damageMultiplier, stats.criticalChance, stats.criticalMultiplier, item: weapon));
            }
        }
    }
}
