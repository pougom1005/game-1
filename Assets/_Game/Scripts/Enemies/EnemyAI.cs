using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    public enum EnemyState { Idle, Chase, Windup, Attack, Recovery, Dead, Frozen }

    [RequireComponent(typeof(EnemyAttack))]
    public sealed class EnemyAI : MonoBehaviour
    {
        EnemyMovement movement;
        EnemyAttack attack;
        EnemyData data;
        Health target;
        Health self;
        float remaining;
        public int Unlocked {get;private set;}
        int pending, pattern=-1, last=-1;
        readonly float[] ready=new float[3];
        Vector2 point;
        float duration, nextAttack;
        float[] specialReady=System.Array.Empty<float>();
        int lastSpecial=-1, special=-1;
        bool struck;

        // 진행 중인 공격. 준비를 시작할 때 정해지고 공격이 끝나거나 취소되면 비운다.
        public EnemyStrike Strike {get;private set;}
        // 준비 후반에 고정되는 공격 방향
        public Vector2 Aim {get;private set;}=Vector2.right;
        public Vector2 Origin => Strike!=null && Strike.shape==StrikeShape.Ground ? point : (Vector2)transform.position;
        // 현재 상태의 진행률. 동작 표시와 판정이 같은 값을 쓴다.
        public float Progress => duration>0 ? Mathf.Clamp01(1-remaining/duration) : 1;
        public bool Struck => struck;
        // 준비 동작 중 이 비율까지만 대상을 따라 방향을 바꾼다. 이후에 옆으로 피하면 맞지 않는다.
        const float Track=.6f;
        public static int PhaseMask(LabyrinthKind kind,RoomType type) =>
            kind!=LabyrinthKind.AwakeningLabyrinth ? 0 : type switch
            {
                RoomType.Elite=>2, RoomType.MiniBoss=>5, RoomType.Boss=>7, _=>0
            };
        void OnEnable() => self.Changed+=Observe;
        void Observe(float hp,float max)
        {
            // 1회 타격으로 건너뛴 모든 문턱을 보존한다.
            int mask=hp<=max*.3f?7:hp<=max*.5f?3:hp<=max*.7f?1:0;
            pending|=mask & data.allowedPhases;
        }
        void Cancel()
        {
            Strike=null;
            struck=false;
            pattern=special=-1;
        }
        bool Warn()
        {
            for (int i=0;i<3;i++)
            {
                if ((Unlocked&(1<<i))==0 || Time.time<ready[i] || last==i ||
                    i>=data.patternCooldown.Length || i>=data.patternRadius.Length) continue;
                point=target.transform.position;
                Begin(new EnemyStrike
                {
                    title="각성 패턴", shape=StrikeShape.Ground, motion=AttackMotion.Slam, range=data.patternRadius[i],
                    strike=data.strikeSeconds, hitPoint=data.hitPoint, recovery=data.recovery, cooldown=data.attackCooldown
                },point-(Vector2)transform.position);
                pattern=i;
                // 공격 속도와 관계없이 걸어서 벗어날 수 있는 시간을 보장한다.
                remaining=duration=Mathf.Max(data.warningSeconds,2*data.patternRadius[i]/5+.25f);
                return true;
            }
            return false;
        }

        void Begin(EnemyStrike strike,Vector2 offset)
        {
            Enter(EnemyState.Windup,strike.windup);
            Strike=strike;
            struck=false;
            Turn(offset);
        }

        void Turn(Vector2 offset)
        {
            if (offset.sqrMagnitude<.0001f) return;
            Aim=offset.normalized;
            movement.Face(offset);
            attack.Aim(offset);
        }

        // 사거리 안에서 준비된 고유 공격을 먼저 고른다. 같은 고유 공격은 연달아 쓰지 않는다.
        EnemyStrike Choose(float distance)
        {
            special=-1;
            if (Time.time<nextAttack) return null;
            for (int i=0;i<data.specials.Length;i++)
            {
                if (Time.time<specialReady[i] || (i==lastSpecial && data.specials.Length>1)) continue;
                float reach=data.specials[i].range*.9f;
                if (distance>reach*reach) continue;
                special=i;
                return data.specials[i];
            }
            return distance<=data.attackRange*data.attackRange ? data.BasicStrike() : null;
        }

        void Land()
        {
            struck=true;
            float speed=Mathf.Max(.01f,data.attackSpeed);
            nextAttack=Time.time+data.attackCooldown/speed;
            if (pattern>=0)
            {
                last=pattern;
                ready[pattern]=Time.time+data.patternCooldown[pattern];
            }
            else if (special>=0)
            {
                lastSpecial=special;
                specialReady[special]=Time.time+Strike.cooldown/speed;
            }
            else last=lastSpecial=-1;
            attack.Execute(target,data,Strike,Origin,Aim);
        }

        public EnemyState State { get; private set; }

        void Awake()
        {
            movement = GetComponent<EnemyMovement>();
            self = GetComponent<Health>();
            attack = GetComponent<EnemyAttack>();
            data = GetComponent<EnemyController>().Data;
        }

        public void SetTarget(Health player)
        {
            data = GetComponent<EnemyController>().Data;
            target = player;
            Prepare();
        }

        // 첫 고유 공격은 전투가 시작되고 잠시 뒤부터 순서대로 쓴다.
        void Prepare()
        {
            specialReady=new float[data.specials.Length];
            for (int i=0;i<specialReady.Length;i++) specialReady[i]=Time.time+1.5f+2*i;
        }

        void Start()
        {
            // 직접 배치한 적만 한 번 검색한다. 생성기는 플레이어 참조를 주입한다.
            if (!target) SetTarget(FindAnyObjectByType<CharacterStats>()?.Health);
        }

        void OnDisable()
        {
            self.Changed-=Observe;
            Cancel();
            if (movement) movement.Stop();
            if (State != EnemyState.Dead) State = EnemyState.Idle;
        }

        public void Die()
        {
            // 준비 중이거나 진행 중인 공격의 예고와 판정을 그 자리에서 없앤다.
            State = EnemyState.Dead;
            Cancel();
            target = null;
            enabled = false;
        }

        void Enter(EnemyState next, float seconds = 0)
        {
            if (State == EnemyState.Dead) return;
            movement.Stop();
            if (next is EnemyState.Idle or EnemyState.Frozen or EnemyState.Chase) Cancel();
            State = next;
            remaining = duration = seconds / Mathf.Max(.01f, data.attackSpeed);
        }

        void FixedUpdate()
        {
            // 준비 중이던 공격을 버리고 해동 후 다시 감지한다.
            if (self.Effects.Frozen)
            {
                Enter(EnemyState.Frozen);
                return;
            }
            if (State == EnemyState.Frozen) Enter(EnemyState.Idle);
            if (!target || !target.isActiveAndEnabled || target.IsDead || target.Team != Faction.Player)
            {
                if (State != EnemyState.Idle) Enter(EnemyState.Idle);
                return;
            }

            Vector2 offset = target.transform.position - transform.position;
            float distance = offset.sqrMagnitude;
            switch (State)
            {
                case EnemyState.Idle:
                case EnemyState.Chase:
                    if (distance > data.detectionRange * data.detectionRange)
                    {
                        if (State != EnemyState.Idle) Enter(EnemyState.Idle);
                        return;
                    }
                    Unlocked|=pending;
                    if (Unlocked!=0 && distance<=16 && Warn()) return;
                    var strike=Choose(distance);
                    if (strike!=null && attack.Sees(target))
                    {
                        Begin(strike,offset);
                    }
                    else
                    {
                        if (State != EnemyState.Chase) Enter(EnemyState.Chase);
                        // 무리형은 먼 거리에서 양옆으로 분산한 뒤 목표에 합류한다.
                        if(data.style==EnemyData.Style.Pack && distance>5)
                            offset+=Vector2.Perpendicular(offset).normalized*(transform.localPosition.y<0?-.8f:.8f);
                        movement.Chase(offset, data.moveSpeed, data.attackRange);
                    }
                    break;
                case EnemyState.Windup:
                    movement.Stop();
                    if (Strike.shape!=StrikeShape.Ground && Progress<Track) Turn(offset);
                    remaining -= Time.fixedDeltaTime;
                    if (remaining <= .00001f) Enter(EnemyState.Attack,Strike.strike);
                    break;
                case EnemyState.Attack:
                    movement.Stop();
                    remaining -= Time.fixedDeltaTime;
                    // 공격 동작의 타격 시점에 한 번만 판정한다.
                    if (!struck && Progress>=Strike.hitPoint) Land();
                    if (remaining <= .00001f && State==EnemyState.Attack) Enter(EnemyState.Recovery,Strike.recovery);
                    break;
                case EnemyState.Recovery:
                    movement.Stop();
                    remaining -= Time.fixedDeltaTime;
                    if (remaining <= .00001f) Enter(EnemyState.Chase);
                    break;
            }
        }

        void OnDrawGizmosSelected()
        {
            var owner = GetComponent<EnemyController>();
            if (!owner || !owner.Data) return;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, owner.Data.detectionRange);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, owner.Data.attackRange);
        }
    }
}
