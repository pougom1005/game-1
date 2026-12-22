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
        SpriteRenderer warning;
        Vector2 point;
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
        void ClearWarning()
        {
            if (warning) warning.enabled=false;
            pattern=-1;
        }
        bool Warn()
        {
            for (int i=0;i<3;i++)
            {
                if ((Unlocked&(1<<i))==0 || Time.time<ready[i] || last==i ||
                    i>=data.patternCooldown.Length || i>=data.patternRadius.Length) continue;
                if (!warning)
                {
                    warning=new GameObject("Pattern warning").AddComponent<SpriteRenderer>();
                    warning.transform.SetParent(transform);
                    var floor=GetComponentInParent<RoomController>().transform.Find("Floor").GetComponent<SpriteRenderer>();
                    warning.sprite=floor.sprite;
                    warning.sharedMaterial=floor.sharedMaterial;
                    warning.sortingOrder=-1;
                    warning.color=new Color(1,.15f,.05f,.55f);
                }
                point=target.transform.position;
                warning.transform.position=point;
                var size=warning.sprite.bounds.size;
                float width=2*data.patternRadius[i];
                warning.transform.localScale=new Vector3(width/size.x,width/size.y,1);
                warning.enabled=true;
                pattern=i;
                Enter(EnemyState.Windup);
                remaining=Mathf.Max(data.warningSeconds,width/5+.25f);
                return true;
            }
            return false;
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
        }

        void Start()
        {
            // 직접 배치한 적만 한 번 검색한다. 생성기는 플레이어 참조를 주입한다.
            if (!target) target = FindAnyObjectByType<CharacterStats>()?.Health;
        }

        void OnDisable()
        {
            self.Changed-=Observe;
            ClearWarning();
            if (movement) movement.Stop();
            if (State != EnemyState.Dead) State = EnemyState.Idle;
        }

        public void Die()
        {
            State = EnemyState.Dead;
            target = null;
            enabled = false;
        }

        void Enter(EnemyState next, float seconds = 0)
        {
            if (State == EnemyState.Dead) return;
            movement.Stop();
            if (next is EnemyState.Idle or EnemyState.Frozen) ClearWarning();
            State = next;
            remaining = seconds / Mathf.Max(.01f, data.attackSpeed);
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
                    if (distance <= data.attackRange * data.attackRange)
                    {
                        movement.Face(offset);
                        attack.Aim(offset);
                        Enter(EnemyState.Windup, data.windup);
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
                    if(pattern>=0 && warning) warning.transform.position=point;
                    movement.Stop();
                    remaining -= Time.fixedDeltaTime;
                    if (remaining > .00001f) return;
                    // 준비 중 이탈한 대상은 실행부에서 다시 검사한다. 판정은 진입 시 한 번뿐이다.
                    Enter(EnemyState.Attack);
                    if (pattern<0) { attack.Execute(target,data); last=-1; }
                    else
                    {
                        last=pattern;
                        ready[pattern]=Time.time+data.patternCooldown[pattern];
                        Vector2 delta=(Vector2)target.transform.position-point;
                        if (Mathf.Max(Mathf.Abs(delta.x),Mathf.Abs(delta.y))<=data.patternRadius[pattern])
                            target.TakeDamage(new DamageInfo(gameObject,target,Faction.Enemy,data.attackTags,data.attackPower,1,0,1));
                        ClearWarning();
                    }
                    break;
                case EnemyState.Attack:
                    Enter(EnemyState.Recovery, data.recovery);
                    remaining -= Time.fixedDeltaTime;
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
