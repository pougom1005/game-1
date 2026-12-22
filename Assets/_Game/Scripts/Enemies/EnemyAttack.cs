using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    public class EnemyAttack : MonoBehaviour
    {
        [SerializeField] Transform attackPivot;
        public void Aim(Vector2 offset)
        {
            if (offset.sqrMagnitude > .00001f) attackPivot.right = offset;
        }

        // 근접 공격의 실제 판정 시점이다. 다른 공격 방식은 이 실행부를 교체한다.
        public virtual void Execute(Health target, EnemyData data)
        {
            if (!target || !target.isActiveAndEnabled || target.IsDead || target.Team != Faction.Player) return;
            Vector2 offset = target.transform.position - transform.position;
            if (offset.sqrMagnitude > data.attackRange * data.attackRange) return;
            if (data.style==EnemyData.Style.Ranged)
                foreach (var hit in Physics2D.LinecastAll(transform.position,target.transform.position))
                    if (!hit.collider.isTrigger && hit.collider.gameObject.layer==0 && !hit.collider.attachedRigidbody) return;
            target.TakeDamage(new DamageInfo(gameObject, target, Faction.Enemy, data.attackTags,
                data.attackPower, 1f, data.criticalChance, data.criticalMultiplier));
        }
    }
}
