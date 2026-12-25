using DarkFantasy.Data;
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
        // 벽 사이로 곧장 지나갈 수 있는지 확인할 때 쓰는 몸의 반지름
        internal float Clearance=.4f;

        public void Knockback(Vector2 direction, float distance, float seconds)
        {
            if (TryGetComponent<EnemyController>(out var unit) && unit.Data && unit.Data.Unmovable) return;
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
                Physics2D.CircleCastAll(body.position,Clearance,offset.normalized,offset.magnitude)
                    is var hits && System.Array.Exists(hits,h=>!h.collider.isTrigger && (!h.rigidbody || h.rigidbody.bodyType==RigidbodyType2D.Static)))
            {
                Vector2 start=body.position-(Vector2)room.transform.position;
                offset=room.Room.Cave.Route(start,start+offset,Clearance);
                stopRange=0;
            }
            Face(offset);
            // 동적 원형 콜라이더끼리 물리적으로 분리하고 정지 거리 안으로 파고들지 않는다.
            float remaining = Mathf.Max(0, offset.magnitude - stopRange + .001f);
            body.linearVelocity=health.Terrain(body.linearVelocity,offset.normalized*Mathf.Min(speed,remaining/Time.fixedDeltaTime),speed);
        }

        public void Stop() => body.linearVelocity = Vector2.zero;

        static bool Solid(Collider2D hit) => !hit.isTrigger && (!hit.attachedRigidbody || hit.attachedRigidbody.bodyType==RigidbodyType2D.Static);

        // 벽에 닿기 전까지 몸이 나아갈 수 있는 거리. 돌진은 플레이어의 몸 앞에서도 멈춘다.
        float Free(Vector2 direction,float distance,Health target=null)
        {
            foreach(var hit in Physics2D.CircleCastAll(body.position,Mathf.Max(.1f,Clearance-.08f),direction,distance))
                if(Solid(hit.collider) && Vector2.Dot(hit.normal,direction)<0 || target && hit.collider.attachedRigidbody && hit.collider.attachedRigidbody.gameObject==target.gameObject)
                    distance=Mathf.Min(distance,hit.distance);
            return distance;
        }

        void Drive(Vector2 velocity,float speed) => body.linearVelocity=health.Terrain(body.linearVelocity,velocity,speed);

        // 대상에게서 멀어진다. 뒤가 막혔으면 옆으로 비켜 가고, 구석이면 멈춰서 싸운다.
        public void Retreat(Vector2 offset,float speed)
        {
            Face(offset);
            Vector2 away=-offset.normalized,best=Vector2.zero;
            float most=.35f;
            foreach(float turn in retreats)
            {
                var way=EnemyStrike.Turned(away,turn);
                float score=Free(way,2.5f)*Mathf.Cos(turn*.6f*Mathf.Deg2Rad);
                if(score>most) { most=score;best=way; }
            }
            Drive(best*speed,speed);
        }
        static readonly float[] retreats={0,35,-35,70,-70,100,-100};

        // 대상을 바라본 채 주어진 방향으로 움직인다. 벽에 막혔으면 false를 돌려준다.
        public bool Sidle(Vector2 offset,Vector2 way,float speed)
        {
            Face(offset);
            bool open=Free(way.normalized,.4f)>.15f;
            Drive(open?way.normalized*speed:Vector2.zero,speed);
            return open;
        }

        // 돌진과 물러서기. 벽과 대상 앞에서 멈추므로 뚫고 지나가거나 밀어내지 않는다.
        public void Dash(Vector2 direction,float speed,Health target)
        {
            float step=speed*Time.fixedDeltaTime;
            body.linearVelocity=direction*(Mathf.Max(0,Free(direction,step+.04f,target)-.04f)/Time.fixedDeltaTime);
        }

        // 원하는 지점에서 가장 가까우면서 몸이 벽에 끼지 않는 자리
        public Vector2 Landing(Vector2 spot)
        {
            var cave=room?room.Room?.Cave:null;
            if(cave==null) return spot;
            Vector2 origin=room.transform.position,local=spot-origin,best=body.position-origin;
            int margin=Mathf.Max(1,CaveLayout.Margin(Clearance-.04f));
            if(cave.Roomy(cave.Cell(local),margin)) return spot;
            float near=float.MaxValue;
            for(int y=0;y<cave.H;y++) for(int x=0;x<cave.W;x++)
            {
                float d=(cave.Center(x,y)-local).sqrMagnitude;
                if(d>=near || !cave.Roomy(new Vector2Int(x,y),margin)) continue;
                near=d;
                best=cave.Center(x,y);
            }
            return origin+best;
        }

        // 몸이 들어가고 벽 너머가 아닌 자리로만 순간이동한다.
        public bool Blink(Vector2 center,Vector2 first,float distance)
        {
            for(int i=0;i<12;i++)
            {
                // 원하는 방향부터 양옆으로 번갈아 넓혀 가며 찾는다.
                var way=EnemyStrike.Turned(first,(i+1)/2*(i%2==0?30:-30));
                if(EnemyAttack.Reach(center,way,distance)<distance-.01f) continue;
                var spot=center+way*distance;
                if(room && room.Room?.Cave!=null)
                {
                    var cell=room.Room.Cave.Cell(spot-(Vector2)room.transform.position);
                    if(!room.Room.Cave.Roomy(cell,Mathf.Max(1,CaveLayout.Margin(Clearance-.04f)))) continue;
                }
                if(System.Array.Exists(Physics2D.OverlapCircleAll(spot,Clearance-.02f),h=>!h.isTrigger && h.attachedRigidbody!=body)) continue;
                body.linearVelocity=Vector2.zero;
                body.position=spot;
                transform.position=spot;
                return true;
            }
            return false;
        }
    }
}
