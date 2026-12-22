using UnityEngine;

namespace DarkFantasy
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class EnemyMovement : MonoBehaviour
    {
        Rigidbody2D body;
        SpriteRenderer visual;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            visual = GetComponentInChildren<SpriteRenderer>();
        }

        public void Face(Vector2 direction)
        {
            if (Mathf.Abs(direction.x) > .001f) visual.flipX = direction.x < 0;
        }

        public void Chase(Vector2 offset, float speed, float stopRange)
        {
            Face(offset);
            // 동적 원형 콜라이더끼리 물리적으로 분리하고 정지 거리 안으로 파고들지 않는다.
            float remaining = Mathf.Max(0, offset.magnitude - stopRange + .001f);
            body.linearVelocity = offset.normalized * Mathf.Min(speed, remaining / Time.fixedDeltaTime);
        }

        public void Stop() => body.linearVelocity = Vector2.zero;
    }
}
