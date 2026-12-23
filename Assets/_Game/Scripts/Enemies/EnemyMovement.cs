using UnityEngine;

namespace DarkFantasy
{
    [DefaultExecutionOrder(30), RequireComponent(typeof(Rigidbody2D))]
    public sealed class EnemyMovement : MonoBehaviour
    {
        Rigidbody2D body;
        SpriteRenderer visual;
        Vector2 push;
        float remaining;

        public void Knockback(Vector2 direction, float distance, float seconds)
        {
            if (distance <= 0 || direction.sqrMagnitude < .000001f) return;
            remaining = Mathf.Max(Time.fixedDeltaTime,seconds);
            push = direction.normalized * (distance / remaining);
        }

        // AI가 속도를 정한 뒤 물리 이동을 요청하여 벽 충돌을 유지한다.
        void FixedUpdate()
        {
            if (remaining <= 0) return;
            float step = Mathf.Min(remaining,Time.fixedDeltaTime);
            body.MovePosition(body.position + push*step);
            remaining -= step;
        }

        void OnDisable() => remaining = 0;

        RoomController room;
        Health health;
        void Awake()
        {
            health=GetComponent<Health>();
            room=GetComponentInParent<RoomController>();
            body = GetComponent<Rigidbody2D>();
            visual = GetComponentInChildren<SpriteRenderer>();
        }

        public void Face(Vector2 direction)
        {
            if (Mathf.Abs(direction.x) > .001f) visual.flipX = direction.x < 0;
        }

        public void Chase(Vector2 offset, float speed, float stopRange)
        {
            if(room && room.Room?.Cave!=null && offset.sqrMagnitude>1 &&
                Physics2D.CircleCastAll(body.position,.4f,offset.normalized,offset.magnitude)
                    is var hits && System.Array.Exists(hits,h=>!h.collider.isTrigger && (!h.rigidbody || h.rigidbody.bodyType==RigidbodyType2D.Static)))
            {
                Vector2 start=body.position-(Vector2)room.transform.position;
                offset=room.Room.Cave.Route(start,start+offset);
                stopRange=0;
            }
            Face(offset);
            // 동적 원형 콜라이더끼리 물리적으로 분리하고 정지 거리 안으로 파고들지 않는다.
            float remaining = Mathf.Max(0, offset.magnitude - stopRange + .001f);
            body.linearVelocity=health.Terrain(body.linearVelocity,offset.normalized*Mathf.Min(speed,remaining/Time.fixedDeltaTime),speed);
        }

        public void Stop() => body.linearVelocity = Vector2.zero;
    }
}
