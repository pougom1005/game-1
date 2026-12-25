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
        EnemyController body;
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
        // 직전에 쓴 공격. -1은 기본 공격, -2는 아직 없음
        int previous=-2;
        int blow;
        bool raging, blocked;
        float hurtAt=-10, flankSince=-1;
        int side=1;
        PlayerAim facing;
        BossPhases boss;
        Rigidbody2D rigid;
        // 뛰어올라 화면 밖에 있는 동안. 맞지도 부딪히지도 않는다.
        public bool Airborne {get;private set;}
        // 뛰어오른 몸이 내려설 자리. 벽 가까이를 노리면 판정 중심과 조금 다를 수 있다.
        public Vector2 Landing {get;private set;}
        // 현재 상태가 끝날 때까지 남은 시간
        internal Health Target => target;
        public float Remaining => Mathf.Max(0,remaining);
        // 광폭화한 뒤에는 원본 데이터를 고치지 않고 이 배율만 곱한다.
        public bool Raged {get;private set;}
        float Haste => Mathf.Max(.01f,data.attackSpeed)*(Raged?data.rageHaste:1);
        float Speed => data.moveSpeed*(Raged?data.rageMove:1)*(boss?boss.MoveScale:1);
        // 연속 공격에서 지금까지 끝난 횟수
        public int Blow => blow;
        // 방패가 향한 방향. 대상을 천천히 따라 돌기 때문에 옆이나 뒤로 돌아가면 막지 못한다.
        public Vector2 Shield {get;private set;}=Vector2.right;
        public bool Guarding => Strike!=null && Strike.step==StrikeStep.Guard && State==EnemyState.Attack;
        // 물러서며 피하는 동안은 맞지 않는다.
        const float Hop=.45f;
        public bool Evading => Strike!=null && Strike.step==StrikeStep.BackLunge && State==EnemyState.Windup && blow==0 && Progress<Hop;
        public bool Blocks => data.guardArc>0 && State is EnemyState.Idle or EnemyState.Chase || Guarding;

        // 진행 중인 공격. 준비를 시작할 때 정해지고 공격이 끝나거나 취소되면 비운다.
        public EnemyStrike Strike {get;private set;}
        // 준비 후반에 고정되는 공격 방향
        public Vector2 Aim {get;private set;}=Vector2.right;
        // 지점을 때리는 공격과 돌진은 예고한 자리를 기준으로 판정한다.
        public Vector2 Origin => Strike!=null && (Strike.Placed || Strike.Lunges && State is EnemyState.Attack or EnemyState.Recovery) ? point : (Vector2)transform.position;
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
        void OnEnable()
        {
            self.Changed+=Observe;
            self.Damaged+=Hurt;
            self.Mitigation=Absorb;
        }
        void Hurt(DamageResult hit) { if(!hit.Info.IsStatusDamage && hit.FinalDamage>0) hurtAt=Time.time; }

        // 남는 피해의 비율. 방패는 향한 쪽에서 온 공격만 막는다.
        float Absorb(DamageInfo hit)
        {
            if(Evading) return 0;
            if(!Blocks || self.Effects.Frozen || !hit.Attacker) return 1;
            Vector2 from=hit.Attacker.transform.position-transform.position;
            if(Vector2.Angle(Shield,from)>data.guardArc*.5f) return 1;
            if(Guarding) blocked=true;
            return 1-(Guarding?data.guardStance:data.guardWalk);
        }
        void Observe(float hp,float max)
        {
            // 1회 타격으로 건너뛴 모든 문턱을 보존한다.
            int mask=hp<=max*.3f?7:hp<=max*.5f?3:hp<=max*.7f?1:0;
            pending|=mask & data.allowedPhases;
        }
        void Cancel()
        {
            Ground();
            Strike=null;
            struck=raging=blocked=false;
            blow=0;
            pattern=special=-1;
        }
        void Soar()
        {
            Airborne=true;
            point=target.transform.position;
            Landing=movement.Landing(point);
            self.Untouchable=true;
            rigid.simulated=false;
        }

        void Ground()
        {
            if (!Airborne) return;
            Airborne=false;
            self.Untouchable=false;
            rigid.simulated=true;
        }

        // 전용 보스의 체력 조건 패턴. 준비 중인 공격은 버리고, 이미 시작한 타격과 도약은 끝난 뒤에 실행한다.
        bool Interrupt(Vector2 offset)
        {
            // 앞선 체력 패턴의 포효도 끊지 않아야 여러 조건을 한꺼번에 지났을 때 차례대로 실행된다.
            if (!boss || State==EnemyState.Attack || State==EnemyState.Windup && (Airborne || Strike.Harmless) || !boss.Next(out var strike,out int index)) return false;
            Cancel();
            Begin(Raging(strike),offset);
            special=index;
            return true;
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
                    title="각성 패턴", shape=StrikeShape.Ground, motion=AttackMotion.Slam, range=data.patternRadius[i]*EnemyData.Span,
                    strike=data.strikeSeconds, hitPoint=data.hitPoint, recovery=data.recovery, cooldown=data.attackCooldown
                },point-(Vector2)transform.position);
                pattern=i;
                // 공격 속도와 관계없이 걸어서 벗어날 수 있는 시간을 보장한다.
                remaining=duration=Mathf.Max(data.warningSeconds/EnemyData.Pace,2*data.patternRadius[i]*EnemyData.Span/5+.25f);
                return true;
            }
            return false;
        }

        void Begin(EnemyStrike strike,Vector2 offset)
        {
            Enter(EnemyState.Windup,strike.windup);
            Strike=strike;
            struck=blocked=false;
            blow=0;
            flankSince=-1;
            if (strike.step==StrikeStep.BlinkBehind)
            {
                // 플레이어가 바라보는 반대쪽에 나타난 뒤 처음부터 다시 예고한다.
                Vector2 behind=facing?-facing.Facing:offset.normalized;
                // 플레이어의 몸(반지름 .39)과 겹치지 않을 만큼은 떨어져야 자리를 찾는다.
                if (movement.Blink(target.transform.position,behind,Mathf.Max(movement.Clearance+.42f,strike.range*.7f))) Blinked?.Invoke();
                offset=target.transform.position-transform.position;
            }
            if (strike.shape==StrikeShape.Burst) point=target.transform.position;
            Turn(offset);
        }
        // 순간이동한 직후에 알린다. 화면 표시에만 쓴다.
        public event System.Action Blinked;
        // 공격이 타격 시점에 닿았을 때 알린다. 화면 표시에만 쓴다.
        public event System.Action<EnemyStrike> Landed;

        // 연속 공격의 다음 타격. 짧더라도 매번 예고를 다시 보여 주고 방향을 새로 잡는다.
        void Follow(Vector2 offset)
        {
            var strike=Strike;
            Enter(EnemyState.Windup,strike.gap);
            struck=false;
            if (strike.shape==StrikeShape.Burst) point=target.transform.position;
            Turn(offset);
        }

        void Turn(Vector2 offset)
        {
            if (offset.sqrMagnitude<.0001f) return;
            Aim=offset.normalized;
            // 공격할 때는 방패도 함께 돌아가고, 방어 자세에서만 천천히 돈다.
            if (data.guardArc>0 && Strike!=null && Strike.step!=StrikeStep.Guard) Shield=Aim;
            movement.Face(offset);
            attack.Aim(offset);
        }

        // 커진 몸에 맞춘 기본 공격 사거리
        public float Reach => data.Reach;

        bool Usable(EnemyStrike strike,float distance)
        {
            float scale=EnemyData.Span,near=strike.near*scale;
            if (near>0 && distance<near*near) return false;
            float reach=(strike.cast>0?strike.cast:(strike.range+(strike.exact?0:body.ReachBonus))*.9f)*scale;
            return distance<=reach*reach && strike.cue switch
            {
                StrikeCue.Hurt=>Time.time-hurtAt<1,
                StrikeCue.Blocked=>false,
                _=>true
            };
        }

        // 준비된 공격 가운데 비중에 따라 고른다. 다른 선택지가 있으면 직전에 쓴 공격은 뺀다.
        EnemyStrike Mix(float distance)
        {
            float total=0;
            int count=0;
            for (int pass=0;pass<2;pass++)
            {
                float roll=pass==0?0:Random.value*total;
                for (int i=-1;i<data.specials.Length;i++)
                {
                    float weight=i<0?data.basicWeight:data.specials[i].weight;
                    if (i>=0 && boss && !boss.Allows(data.specials[i])) continue;
                    if (weight<=0 || (i<0?distance>Reach*Reach:Time.time<specialReady[i] || !Usable(data.specials[i],distance))) continue;
                    if (pass==0) { count++;if(i!=previous) total+=weight;continue; }
                    if (i==previous && total>0) continue;
                    if (total>0 && (roll-=weight)>0) continue;
                    special=i;
                    return data.Fit(i<0?data.BasicStrike():data.specials[i]);
                }
                if (count==0) return null;
            }
            // 난수의 끝값에서 아무것도 고르지 못하면 다음 물리 단계에 다시 고른다.
            return null;
        }

        EnemyStrike Choose(float distance)
        {
            special=-1;
            // 달아나는 순간이동은 공격 간격을 기다리지 않고 자체 재사용 시간만 따른다.
            for (int i=0;i<data.specials.Length;i++)
                if (data.specials[i].step==StrikeStep.BlinkAway && Time.time>=specialReady[i] && Usable(data.specials[i],distance))
                {
                    special=i;
                    return data.Fit(data.specials[i]);
                }
            if (Time.time<nextAttack) return null;
            if (data.rageBelow>0 && !Raged && self.Current<=self.Maximum*data.rageBelow)
            {
                raging=true;
                return new EnemyStrike{title="광폭화",shape=StrikeShape.Circle,motion=AttackMotion.Guard,damage=0,windup=.7f,strike=.2f,recovery=.2f};
            }
            // 전용 보스는 기본 공격 없이 준비된 고유 공격만 고른다.
            if (data.basicWeight>0 || boss) return Mix(distance);
            // 비중을 정하지 않은 몬스터는 사거리 안에서 준비된 고유 공격을 먼저 고르고, 같은 고유 공격은 연달아 쓰지 않는다.
            for (int i=0;i<data.specials.Length;i++)
            {
                if (Time.time<specialReady[i] || (i==lastSpecial && data.specials.Length>1)) continue;
                float reach=(data.specials[i].range+body.ReachBonus)*.9f*EnemyData.Span;
                if (distance>reach*reach) continue;
                special=i;
                return data.Fit(data.specials[i]);
            }
            return distance<=Reach*Reach ? data.Fit(data.BasicStrike()) : null;
        }

        void Land()
        {
            struck=true;
            if (raging)
            {
                raging=false;
                Raged=true;
                return;
            }
            float speed=Haste;
            // 이 공격으로 플레이어가 쓰러지면 방이 꺼지면서 Strike가 비워지므로 따로 들고 있는다.
            var strike=Strike;
            // 피해가 없는 동작은 다음 공격을 늦추지 않는다.
            nextAttack=Time.time+(Strike.Harmless?.1f:data.attackCooldown/speed);
            previous=pattern>=0?-2:special;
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
            if (Strike.step==StrikeStep.BlinkAway)
            {
                Vector2 away=transform.position-target.transform.position;
                if (movement.Blink(target.transform.position,away.sqrMagnitude>.01f?away.normalized:Vector2.right,data.Keep)) Blinked?.Invoke();
            }
            if (!Strike.Harmless) attack.Execute(target,data,Strike,Origin,Aim);
            if (Strike==null) return;
            Landed?.Invoke(strike);
            if (strike.pool<=0) return;
            for (int i=0;i<Strike.Spread;i++)
            {
                var spot=Strike.Center(Origin,i);
                // 앞으로 뻗는 공격은 범위의 가운데에 장판을 남긴다.
                if (Strike.shape is StrikeShape.Arc or StrikeShape.Line)
                {
                    var way=Strike.Heading(Aim,i);
                    spot=(Vector2)transform.position+way*EnemyAttack.Reach(transform.position,way,Strike.Lunges?0:Strike.range*(Strike.shape==StrikeShape.Line?.8f:.5f));
                }
                EnemyPool.Leave(body,target,Strike,spot);
            }
        }

        // 방어 자세로 막아 낸 직후의 반격. 준비 동작과 예고는 다른 공격과 같다.
        bool Counter(Vector2 offset)
        {
            if (!blocked) return false;
            for (int i=0;i<data.specials.Length;i++)
            {
                var strike=data.specials[i];
                if (strike.cue!=StrikeCue.Blocked || Time.time<specialReady[i]) continue;
                float reach=(strike.range+body.ReachBonus)*EnemyData.Span;
                if (offset.sqrMagnitude>reach*reach) continue;
                Land();
                Begin(Raging(data.Fit(strike)),offset);
                special=i;
                return true;
            }
            return false;
        }

        EnemyStrike Raging(EnemyStrike strike)
        {
            // Fit이 돌려준 사본이므로 원본 데이터는 바뀌지 않는다.
            if (Raged && strike!=null) strike.damage*=data.rageAttack;
            if (boss && strike!=null) boss.Tune(strike);
            return strike;
        }

        // 직업별 이동. 공격할 수 없는 동안에만 쓴다.
        void Advance(Vector2 offset,float distance)
        {
            float away=Mathf.Sqrt(distance);
            switch (data.tactic)
            {
                case EnemyTactic.KeepDistance:
                    bool sees=attack.Sees(target);
                    if (sees && away<data.Keep-.3f) movement.Retreat(offset,Speed);
                    else if (!sees || away>data.Keep+1.2f) movement.Chase(offset,Speed,sees?data.Keep:0);
                    // 알맞은 거리에서는 옆으로 천천히 움직이며 쏠 때를 기다린다.
                    else if (!movement.Sidle(offset,Vector2.Perpendicular(offset)*side,Speed*.45f)) side=-side;
                    return;
                case EnemyTactic.Flank:
                    if (InFront(offset) && away<4.5f && away>.6f)
                    {
                        if (flankSince<0) flankSince=Time.time;
                        // 정면을 피해 원을 그리며 옆구리로 돌아 들어간다.
                        float turn=Vector2.SignedAngle(facing.Facing,-offset);
                        if (Mathf.Abs(turn)>8) side=turn>0?1:-1;
                        var around=Vector2.Perpendicular(-offset.normalized)*side+offset.normalized*Mathf.Clamp(away-Reach-.3f,-.6f,.6f);
                        if (movement.Sidle(offset,around,Speed)) return;
                    }
                    break;
            }
            movement.Chase(offset,Speed,Reach);
        }

        // 플레이어가 바라보는 쪽에 있는지 확인한다.
        bool InFront(Vector2 offset) => facing && Vector2.Angle(facing.Facing,-offset)<65;
        // 측면을 노리는 몬스터는 잠시 정면 공격을 참는다. 계속 마주 보면 결국 공격한다.
        bool Patient(Vector2 offset) => data.tactic==EnemyTactic.Flank && InFront(offset) && Time.time-hurtAt>1 &&
            (flankSince<0 ? offset.sqrMagnitude<20 : Time.time-flankSince<1.4f);

        void Swivel(Vector2 offset,float speed)
        {
            if (data.guardArc<=0 || offset.sqrMagnitude<.0001f) return;
            Shield=EnemyStrike.Turned(Shield,Mathf.Clamp(Vector2.SignedAngle(Shield,offset),-speed*Time.fixedDeltaTime,speed*Time.fixedDeltaTime)).normalized;
        }

        public EnemyState State { get; private set; }

        void Awake()
        {
            movement = GetComponent<EnemyMovement>();
            self = GetComponent<Health>();
            attack = GetComponent<EnemyAttack>();
            body = GetComponent<EnemyController>();
            rigid = GetComponent<Rigidbody2D>();
            data = body.Data;
        }

        public void SetTarget(Health player)
        {
            data = GetComponent<EnemyController>().Data;
            target = player;
            boss = GetComponent<BossPhases>();
            facing = player ? player.GetComponent<PlayerAim>() : null;
            side = Random.value<.5f ? -1 : 1;
            if (player) Shield = ((Vector2)(player.transform.position-transform.position)).normalized;
            Prepare();
        }

        // 소환이 끝난 순간부터 전투를 시작한 것으로 다시 센다.
        internal void Wake()
        {
            if (target) Shield = ((Vector2)(target.transform.position-transform.position)).normalized;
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
            self.Damaged-=Hurt;
            self.Mitigation=null;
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
            remaining = duration = seconds / Haste;
        }

        void FixedUpdate()
        {
            if (body.Summoning) return;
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
            if (Interrupt(offset)) return;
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
                    Swivel(offset,data.guardTurn);
                    var strike=Patient(offset)?null:Raging(Choose(distance));
                    // 위에서 떨어지는 공격은 벽에 가려진 구석의 플레이어에게도 쓴다.
                    if (strike!=null && (raging || strike.step is StrikeStep.Skyfall or StrikeStep.Barrage || attack.Sees(target)))
                    {
                        Begin(strike,offset);
                    }
                    else
                    {
                        raging=false;
                        if (State != EnemyState.Chase) Enter(EnemyState.Chase);
                        // 무리형은 먼 거리에서 양옆으로 분산한 뒤 목표에 합류한다.
                        if(data.style==EnemyData.Style.Pack && distance>5)
                            offset+=Vector2.Perpendicular(offset).normalized*(transform.localPosition.y<0?-.8f:.8f);
                        Advance(offset,distance);
                    }
                    break;
                case EnemyState.Windup:
                    if (Evading) movement.Dash(-Aim,Strike.back/(duration*Hop),null);
                    else movement.Stop();
                    if (!Strike.Placed && Progress<Track) Turn(offset);
                    remaining -= Time.fixedDeltaTime;
                    if (Strike.step==StrikeStep.Skyfall && !Airborne && Progress>=Strike.rise) Soar();
                    if (remaining <= .00001f)
                    {
                        if (Airborne)
                        {
                            transform.position=rigid.position=Landing;
                            Ground();
                        }
                        if (!Strike.Placed) point=transform.position;
                        Enter(EnemyState.Attack,Strike.strike);
                    }
                    break;
                case EnemyState.Attack:
                    // 돌진은 예고한 경로를 따라 타격 시점까지 나아간다.
                    if (Strike.Lunges && !struck)
                    {
                        float pace=Strike.travel/Mathf.Max(.02f,duration*Strike.hitPoint);
                        // 거리를 그대로 지켜야 하는 돌진은 마지막 물리 단계에서 남은 만큼만 움직인다.
                        if (Strike.exact) pace=Mathf.Min(pace,Mathf.Max(0,Strike.travel-Vector2.Dot(rigid.position-point,Aim))/Time.fixedDeltaTime);
                        movement.Dash(Aim,pace,target);
                    }
                    else if (Guarding)
                    {
                        // 방패를 앞세우고 천천히 밀고 들어온다. 막아 냈다면 바로 반격한다.
                        Swivel(offset,data.guardTurn*.7f);
                        if (Counter(offset)) return;
                        movement.Chase(offset,Speed*.6f,Reach*.8f);
                    }
                    else movement.Stop();
                    remaining -= Time.fixedDeltaTime;
                    // 공격 동작의 타격 시점에 한 번만 판정한다.
                    if (!struck && Progress>=Strike.hitPoint) Land();
                    if (remaining <= .00001f && State==EnemyState.Attack)
                    {
                        if (blow+1<Strike.Blows)
                        {
                            blow++;
                            Follow(offset);
                        }
                        else Enter(EnemyState.Recovery,Strike.recovery);
                    }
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
            Gizmos.DrawWireSphere(transform.position, owner.Data.Reach);
        }
    }
}
