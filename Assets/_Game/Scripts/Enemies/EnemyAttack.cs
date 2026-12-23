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

        // 벽이나 닫힌 문에 막히기 전까지의 거리
        public static float Reach(Vector2 origin,Vector2 direction,float distance)
        {
            foreach (var hit in Physics2D.RaycastAll(origin,direction,distance))
            {
                var body=hit.collider.attachedRigidbody;
                if (!hit.collider.isTrigger && hit.collider.gameObject.layer==0 && (!body || body.bodyType==RigidbodyType2D.Static))
                    distance=Mathf.Min(distance,hit.distance);
            }
            return distance;
        }

        public bool Sees(Health target)
        {
            Vector2 offset=target.transform.position-transform.position;
            float distance=offset.magnitude;
            // 맞닿은 거리에서는 모서리에 걸친 벽을 무시한다.
            return distance<=1 || Reach(transform.position,offset/distance,distance)>=distance-.01f;
        }

        // 공격 동작의 타격 시점에 한 번만 호출된다. 예고한 범위를 벗어난 대상은 피해를 받지 않는다.
        public virtual bool Execute(Health target,EnemyData data,EnemyStrike strike,Vector2 origin,Vector2 aim)
        {
            if (!target || !target.isActiveAndEnabled || target.IsDead || target.Team != Faction.Player) return false;
            if (!strike.Hits(origin,aim,target.transform.position)) return false;
            bool ground=strike.shape==StrikeShape.Ground;
            if (!ground && !Sees(target)) return false;
            // 각성 패턴은 기존과 같이 치명타가 발생하지 않는다.
            target.TakeDamage(new DamageInfo(gameObject, target, Faction.Enemy, data.attackTags,
                data.attackPower, strike.damage, ground?0:data.criticalChance, ground?1:data.criticalMultiplier));
            return true;
        }
    }
}
