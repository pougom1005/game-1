using System.Collections.Generic;
using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    // 공격의 예고 범위, 몸과 무기의 동작, 휘두른 궤적을 그린다.
    // 시간은 모두 EnemyAI의 상태와 진행률을 읽으므로 판정 시점과 어긋나지 않는다. 충돌체와 실제 위치는 바꾸지 않는다.
    [DefaultExecutionOrder(40), RequireComponent(typeof(EnemyAI), typeof(EnemyController))]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class EnemyAttackView : MonoBehaviour
    {
        // push 공격 방향으로 내민 거리, hop 떠오른 높이, squash 눌린 정도, tilt 몸 기울기, angle 조준 기준 무기 각도, reach 무기까지의 거리
        readonly struct Pose
        {
            public readonly float push,hop,squash,tilt,angle,reach;
            public Pose(float push,float hop,float squash,float tilt,float angle,float reach)
            { this.push=push;this.hop=hop;this.squash=squash;this.tilt=tilt;this.angle=angle;this.reach=reach; }
            public static Pose Mix(Pose a,Pose b,float t)=>new(Mathf.Lerp(a.push,b.push,t),Mathf.Lerp(a.hop,b.hop,t),
                Mathf.Lerp(a.squash,b.squash,t),Mathf.Lerp(a.tilt,b.tilt,t),Mathf.Lerp(a.angle,b.angle,t),Mathf.Lerp(a.reach,b.reach,t));
        }

        // 몸짓별 준비 자세와 타격 자세
        static (Pose ready,Pose hit) Poses(AttackMotion motion)=>motion switch
        {
            AttackMotion.Slash =>(new(-.12f,0,.06f,-10,110,.3f),   new(.3f,0,0,14,-70,.45f)),
            AttackMotion.Chop  =>(new(-.1f,.14f,-.12f,-18,150,.25f),new(.28f,0,.16f,20,-15,.45f)),
            AttackMotion.Slam  =>(new(0,.34f,-.18f,-8,120,.3f),    new(.12f,0,.3f,6,0,.45f)),
            AttackMotion.Thrust=>(new(-.28f,0,.08f,-6,0,0),        new(.45f,0,-.06f,10,0,.6f)),
            AttackMotion.Claw  =>(new(-.16f,.05f,.1f,-14,80,.3f),  new(.4f,0,-.05f,16,-50,.4f)),
            AttackMotion.Leap  =>(new(-.05f,0,.34f,0,0,0),         new(.6f,0,-.16f,0,0,0)),
            AttackMotion.Reap  =>(new(-.08f,.1f,-.06f,-12,165,.35f),new(.18f,.1f,0,12,-140,.5f)),
            AttackMotion.Shoot =>(new(-.06f,0,.04f,-4,0,.3f),      new(-.16f,0,.06f,-10,0,.22f)),
            AttackMotion.Cast  =>(new(-.06f,.12f,-.06f,-6,75,.2f), new(.12f,0,.06f,10,0,.35f)),
            AttackMotion.Bash  =>(new(-.2f,0,.1f,-10,100,.25f),    new(.42f,0,-.04f,12,60,.25f)),
            AttackMotion.Guard =>(new(0,0,.14f,0,75,.25f),         new(0,.04f,.04f,0,90,.3f)),
            _                  =>(new(0,0,.12f,-16,120,.4f),       new(0,.06f,-.06f,12,-300,.5f)),
        };

        const int Unit=26;
        const float SwingSeconds=.3f;
        EnemyAI ai;
        EnemyController owner;
        // 갈래 하나의 예고 범위, 궤적, 날아가는 그림
        sealed class Branch
        {
            public SpriteRenderer area,fill,edge,swing,shot;
            public IEnumerable<SpriteRenderer> All { get { yield return area;yield return fill;yield return edge;yield return swing;yield return shot; } }
        }
        readonly List<Branch> branches=new();
        SpriteRenderer body,weapon,offhand;
        Rigidbody2D mover;
        Vector3 rest;
        // 여러 마리가 똑같이 움직이지 않게 하는 시작 시점
        float seed;
        bool posed;
        float swingAt=-10;
        EnemyStrike shown;
        public bool Telegraphing => branches.Exists(b=>b.area.enabled);
        public bool Posed => posed;
        public Color WarningColor => branches.Count>0 ? branches[0].fill.color : default;
        public int Warnings => branches.FindAll(b=>b.area.enabled).Count;
        public bool Holding => weapon && weapon.enabled;
        public bool Shielded => offhand && offhand.enabled;
        // 날아가고 있는 투사체
        internal IEnumerable<SpriteRenderer> Shots { get { foreach (var branch in branches) if (branch.shot.enabled) yield return branch.shot; } }
        // 번쩍임을 그릴 자리. 무기를 들었으면 무기 끝, 맨몸이면 몸의 위쪽이다.
        internal Vector2 Tip => Holding
            ?(Vector2)weapon.transform.position+(Vector2)weapon.transform.right*(weapon.sprite.bounds.extents.x*weapon.transform.localScale.x*.8f)
            :(Vector2)body.transform.position+new Vector2((body.flipX?-1:1)*.15f,.2f)*owner.VisualScale;
        static readonly Color warning=new(1,.12f,.1f,.42f), urgent=new(1,0,0,.95f);

        void Awake()
        {
            ai=GetComponent<EnemyAI>();
            owner=GetComponent<EnemyController>();
            body=GetComponentInChildren<SpriteRenderer>();
            rest=body.transform.localPosition;
            mover=GetComponent<Rigidbody2D>();
            ai.Blinked+=Ghost;
            seed=Random.value*6;
        }

        // 순간이동하거나 돌진한 자리에 잠깐 남는 잔상
        Vector3 seen;
        void Ghost()
        {
            foreach (var at in new[]{seen,transform.position})
            {
                var ghost=new GameObject("Blink").AddComponent<SpriteRenderer>();
                ghost.transform.SetPositionAndRotation(at+rest,Quaternion.identity);
                ghost.transform.localScale=body.transform.localScale;
                ghost.sharedMaterial=body.sharedMaterial;
                ghost.sortingLayerID=body.sortingLayerID;
                ghost.sortingOrder=3;
                ghost.sprite=body.sprite;
                ghost.flipX=body.flipX;
                var color=owner.Data.swing;
                color.a=.55f;
                ghost.color=color;
                Destroy(ghost.gameObject,.25f);
            }
        }

        // 화면을 덮는 어둠보다 예고와 공격 효과를 위에 그릴 때 더하는 순서
        int lift;
        internal int Lift
        {
            get=>lift;
            set
            {
                if (lift==value) return;
                foreach (var branch in branches) foreach (var part in branch.All) part.sortingOrder+=value-lift;
                lift=value;
            }
        }

        SpriteRenderer Part(string title,int order)
        {
            var part=new GameObject(title).AddComponent<SpriteRenderer>();
            part.transform.SetParent(transform,false);
            part.sharedMaterial=body.sharedMaterial;
            part.sortingLayerID=body.sortingLayerID;
            part.sortingOrder=order;
            part.enabled=false;
            return part;
        }

        void OnDisable() => Clear();

        void Clear()
        {
            foreach (var branch in branches) foreach (var part in branch.All) part.enabled=false;
            if (weapon) weapon.enabled=false;
            if (offhand) offhand.enabled=false;
            shown=null;
            if (!posed) return;
            posed=false;
            body.transform.localPosition=rest;
            body.transform.localRotation=Quaternion.identity;
            body.transform.localScale=Vector3.one*owner.VisualScale;
            if (owner.Data) body.sprite=ai.State==EnemyState.Dead && owner.Data.frames && owner.Data.frames.down?owner.Data.frames.down:owner.Data.sprite;
        }

        // 걸음의 진행. 1이면 걷는 그림을 한 바퀴 돌린 것이다.
        float pace;
        // 공격하지 않을 때의 프레임 애니메이션. 걸음은 실제로 움직인 거리만큼 넘어간다.
        void Stroll()
        {
            var frames=owner.Data.frames;
            var velocity=mover?mover.linearVelocity:Vector2.zero;
            bool walking=velocity.sqrMagnitude>.04f && !owner.Summoning;
            // 물러설 때는 걸음도 거꾸로 돌린다.
            bool back=Mathf.Abs(velocity.x)>.1f && velocity.x<0!=body.flipX;
            pace=walking?Mathf.Repeat(pace+velocity.magnitude*Time.deltaTime/(frames.stride*owner.Data.Body)*(back?-1:1),1):0;
            var sprite=walking?EnemyMotionData.At(frames.walk,pace):EnemyMotionData.At(frames.idle,Mathf.Repeat(Time.time/frames.breath+seed,1));
            body.sprite=sprite?sprite:owner.Data.sprite;
            posed=true;
            body.transform.localPosition=rest;
            body.transform.localRotation=Quaternion.identity;
            body.transform.localScale=Vector3.one*owner.VisualScale;
        }

        // 공격의 진행에 맞는 그림. 준비는 앞의 70%에서 끝까지 넘기고 마지막 그림으로 멈춰 힘을 모은다.
        Sprite Frame(EnemyStrike strike,float t,float blow)
        {
            var frames=owner.Data.frames;
            if (!frames.Find(strike.title,ai.Blow,out var clip)) return null;
            return ai.State switch
            {
                EnemyState.Windup=>EnemyMotionData.At(clip.ready,t/.7f),
                EnemyState.Attack=>EnemyMotionData.At(clip.strike,strike.motion==AttackMotion.Spin?t:blow),
                _=>t<.6f?EnemyMotionData.At(clip.settle,t/.6f):EnemyMotionData.At(frames.idle,0)
            };
        }

        void LateUpdate()
        {
            var strike=ai.Strike;
            if (strike==null || ai.State==EnemyState.Dead)
            {
                if (posed || shown!=null || ai.State==EnemyState.Dead) Clear();
                if (owner.Data && ai.State!=EnemyState.Dead)
                {
                    if (owner.Data.frames) Stroll();
                    else if (owner.Data.armed) Carry();
                }
                seen=transform.position;
                return;
            }
            Arm();
            while (branches.Count<strike.Spread)
                branches.Add(new Branch
                {
                    area=Part("Attack area",-1+lift), fill=Part("Attack progress",-1+lift),
                    // 큰 몬스터의 몸에 범위가 가려지지 않도록 가장자리는 몸 위에 그린다.
                    edge=Part("Attack edge",5+lift), swing=Part("Attack swing",5+lift), shot=Part("Attack shot",5+lift)
                });
            if (shown!=strike)
            {
                shown=strike;
                foreach (var branch in branches)
                {
                    foreach (var part in branch.All) part.enabled=false;
                    if (strike.Harmless) continue;
                    branch.area.sprite=branch.fill.sprite=Shapes.Area(strike);
                    branch.edge.sprite=Shapes.Edge(strike);
                    branch.swing.sprite=EnemySparks.Quad;
                    branch.swing.sharedMaterial=EnemySparks.Slash;
                    branch.shot.sprite=owner.Data.projectile;
                }
                swingAt=-10;
            }
            if (!ai.Struck) swingAt=-10;
            if (!strike.Harmless) Telegraph(strike);
            Move(strike);
            if (!strike.Harmless) Swing(strike);
            seen=transform.position;
        }

        void Arm()
        {
            if (!weapon) weapon=Part("Attack weapon",5);
            weapon.sprite=owner.Data.weapon;
            if (!owner.Data.offhand) return;
            if (!offhand) offhand=Part("Offhand",5);
            offhand.sprite=owner.Data.offhand;
        }

        float Grip => (owner.Data.rank==EnemyRank.Normal?1:owner.Data.rank==EnemyRank.Elite?1.1f:1.2f)*owner.VisualScale;

        void Hold(SpriteRenderer item,float degrees,float reach,float size,bool flip)
        {
            float r=degrees*Mathf.Deg2Rad;
            var direction=new Vector2(Mathf.Cos(r),Mathf.Sin(r));
            item.transform.localPosition=body.transform.localPosition+(Vector3)(direction*reach);
            item.transform.right=direction;
            item.transform.localScale=Vector3.one*size;
            item.flipY=flip;
            item.enabled=item.sprite;
            item.color=new Color(1,1,1,owner.Opacity);
        }

        // 공격하지 않을 때 무기를 들고 걷는 모습. 직업을 멀리서도 알아볼 수 있게 한다.
        void Carry()
        {
            Arm();
            var data=owner.Data;
            float side=body.flipX?-1:1,scale=owner.VisualScale;
            bool walking=mover && mover.linearVelocity.sqrMagnitude>.04f;
            bool floats=data.hover>0;
            float step=floats?Mathf.Sin(Time.time*4+seed):walking?Mathf.Sin(Time.time*11):0;
            body.transform.localPosition=rest+new Vector3(0,Snap((floats?data.hover*(.5f+.5f*step):Mathf.Abs(step)*.09f)*scale));
            body.transform.localRotation=floats?Quaternion.identity:Quaternion.Euler(0,0,Mathf.Round(step*2)*1.5f);
            if (data.flap) body.sprite=data.windupPose && Mathf.Repeat(Time.time*7+seed,2)<1?data.windupPose:data.sprite;
            posed=true;
            void Item(SpriteRenderer item,float hand)
            {
                float angle=hand>0?data.carryAngle:180-data.carryAngle;
                Hold(item,angle,0,Grip,hand<0);
                var direction=(Vector3)(Vector2)item.transform.right;
                item.transform.localPosition=body.transform.localPosition+new Vector3(hand*.42f,-.22f)*scale+direction*(item.sprite.bounds.extents.x*.7f*Grip);
            }
            if (weapon.sprite) Item(weapon,side);
            if (!data.offhand) return;
            if (data.guardArc>0) Shield(.34f);
            else Item(offhand,-side);
        }

        // 방패는 막는 방향에 그대로 그려 어느 쪽을 막고 있는지 보여 준다.
        void Shield(float reach)
        {
            var at=ai.Shield*(reach*owner.VisualScale);
            offhand.transform.localPosition=body.transform.localPosition+new Vector3(at.x,at.y*.7f-.12f*owner.VisualScale);
            offhand.transform.localRotation=Quaternion.identity;
            // 옆을 향하면 방패가 얇게 보인다.
            offhand.transform.localScale=new Vector3(Mathf.Lerp(1,.7f,Mathf.Abs(ai.Shield.x)),1,1)*Grip;
            offhand.color=new Color(1,1,1,owner.Opacity);
            offhand.sortingOrder=ai.Shield.y>.5f?3:5;
            offhand.enabled=true;
        }

        // 옅은 전체 범위 위로 채워지는 영역이 가장자리에 닿으면 공격이 시작된다. 타격 순간까지 표시한다.
        void Telegraph(EnemyStrike strike)
        {
            // 뛰어오르는 공격은 떨어질 지점이 정해진 뒤부터 예고한다.
            bool rising=strike.step==StrikeStep.Skyfall && ai.State==EnemyState.Windup && !ai.Airborne;
            bool show=!rising && ai.State==EnemyState.Windup || (ai.State==EnemyState.Attack && !ai.Struck);
            for (int i=0;i<branches.Count;i++) branches[i].area.enabled=branches[i].fill.enabled=branches[i].edge.enabled=show && i<strike.Spread;
            if (!show) return;
            float t=ai.State==EnemyState.Windup?ai.Progress:1;
            if (strike.step==StrikeStep.Skyfall) t=Mathf.InverseLerp(strike.rise,1,t);
            // 등급과 관계없이 같은 빨간색을 쓴다. 준비 중에는 반투명하고 타격 직전에 선명해진다.
            for (int i=0;i<strike.Spread;i++)
            {
                var branch=branches[i];
                Tint(branch.area,branch.fill,branch.edge,t);
                foreach (var part in new[]{branch.area,branch.fill,branch.edge}) Aim(part,strike,i);
                branch.fill.transform.localScale=strike.shape==StrikeShape.Line?new Vector3(t,1,1):new Vector3(t,t,1);
            }
        }

        internal static void Tint(SpriteRenderer area,SpriteRenderer fill,SpriteRenderer edge,float t)
        {
            float near=Mathf.InverseLerp(.7f,1,t);
            area.color=Color.Lerp(warning,urgent,near*.5f);
            fill.color=Color.Lerp(warning,urgent,near);
            edge.color=Color.Lerp(new Color(1,.12f,.1f,.6f),urgent,near);
        }

        void Aim(SpriteRenderer part,EnemyStrike strike,int index)
        {
            part.transform.position=strike.Center(ai.Origin,index);
            part.transform.right=strike.Placed?Vector2.right:strike.Heading(ai.Aim,index);
        }

        void Move(EnemyStrike strike)
        {
            posed=true;
            var data=owner.Data;
            var (ready,hit)=Poses(strike.motion);
            float t=ai.Progress;
            // 빠르게 들어 올려 잠시 멈추고, 타격 시점에 끝까지 휘두른 다음 천천히 돌아온다.
            float land=Mathf.Max(.05f,strike.hitPoint);
            float blow=Mathf.Clamp01(t/land);
            var pose=ai.State switch
            {
                EnemyState.Windup=>Pose.Mix(default,ready,1-Mathf.Pow(1-Mathf.Clamp01(t/.7f),2)),
                EnemyState.Attack=>Pose.Mix(ready,hit,blow*blow),
                _=>Pose.Mix(hit,default,Mathf.SmoothStep(0,1,t))
            };
            // 큰 몸일수록 몸짓도 크게 움직이되 크기 배율보다는 조금 덜 움직인다.
            float strength=(1+(owner.Size-1)*.7f)*data.Body;
            float side=ai.Aim.x<0?-1:1;
            // 도약은 타격 직전까지 포물선을 그린다.
            float leap=strike.motion==AttackMotion.Leap && ai.State==EnemyState.Attack?Mathf.Sin(Mathf.PI*blow)*.45f*strength:0;
            // 충돌체는 그대로 두고 그림만 픽셀 단위로 움직인다.
            Vector2 shift=ai.Aim*(pose.push*strength)+Vector2.up*(pose.hop*strength+leap);
            if (ai.State==EnemyState.Windup && t>.7f) shift.x+=Mathf.Sin(Time.time*70)*.03f*strength;
            body.transform.localPosition=rest+new Vector3(Snap(shift.x),Snap(shift.y));
            body.transform.localRotation=Quaternion.Euler(0,0,-pose.tilt*side*Mathf.Min(1.2f,strength/data.Body));
            // 몸집은 그림 크기로 이미 드러나므로 등급에 따라 더 눌리지 않게 한다.
            float squash=Mathf.Clamp(pose.squash,-.18f,.22f);
            body.transform.localScale=new Vector3(1+squash*.7f,1-squash,1)*owner.VisualScale;

            var sprite=ai.State==EnemyState.Windup && t>.2f?data.windupPose:
                ai.State==EnemyState.Attack || ai.State==EnemyState.Recovery && t<.45f?data.strikePose:null;
            body.sprite=sprite?sprite:data.sprite;
            if (data.frames)
            {
                // 자세는 그림이 모두 보여 주므로 기울이지 않고, 내딛는 움직임과 떨림만 남긴다.
                var frame=Frame(strike,t,blow);
                if (frame) body.sprite=frame;
                body.transform.localPosition=rest+new Vector3(Snap(shift.x*.7f),Snap((shift.y-pose.hop*strength)*.7f));
                body.transform.localRotation=Quaternion.identity;
                body.transform.localScale=new Vector3(1+squash*.25f,1-squash*.35f,1)*owner.VisualScale;
            }

            // 무기는 준비 자세에서 꺼내고 후딜레이가 끝나 갈 때 거둔다.
            weapon.enabled=weapon.sprite && (data.armed || !(ai.State==EnemyState.Windup && t<.12f) && !(ai.State==EnemyState.Recovery && t>.75f));
            if (weapon.enabled)
            {
                float aim=Mathf.Atan2(ai.Aim.y,ai.Aim.x)*Mathf.Rad2Deg;
                // 15도 단위로 끊어 프레임 애니메이션처럼 보이게 한다.
                float angle=(aim+Mathf.Round(pose.angle/15)*15*side)*Mathf.Deg2Rad;
                var direction=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                float size=Grip;
                float half=weapon.sprite.bounds.extents.x*size;
                // 무기 끝이 판정 범위보다 멀리 나가 보이지 않도록 손잡이 쪽으로 당긴다.
                float limit=strike.Placed || strike.Harmless?99:strike.range+.15f-half-Mathf.Max(0,Vector2.Dot(shift,direction));
                Hold(weapon,angle*Mathf.Rad2Deg,Mathf.Min(pose.reach*owner.Size*data.Body+half,limit),size,side<0);
                // 쌍단검은 반대쪽 손이 거울처럼 따라 움직인다.
                if (data.offhand && data.guardArc<=0)
                    Hold(offhand,aim-Mathf.Round(pose.angle/15)*15*side*.7f,Mathf.Min(pose.reach*owner.Size*data.Body+half,limit),size,side>0);
            }
            if (data.offhand && data.guardArc>0)
                Shield(ai.Guarding?.55f:strike.motion==AttackMotion.Bash && ai.State!=EnemyState.Windup?Mathf.Lerp(.3f,.75f,blow):.3f);

            // 화살은 발사 순간부터 타격 시점까지 경로를 날아가 판정과 함께 도착한다.
            bool flying=strike.shape==StrikeShape.Line && strike.motion is AttackMotion.Shoot or AttackMotion.Cast && ai.State==EnemyState.Attack && !ai.Struck;
            for (int i=0;i<branches.Count;i++)
            {
                var shot=branches[i].shot;
                shot.enabled=flying && i<strike.Spread && shot.sprite && !strike.Harmless;
                if (!shot.enabled) continue;
                var way=strike.Heading(ai.Aim,i);
                float far=EnemyAttack.Reach(transform.position,way,strike.range);
                shot.transform.localPosition=way*Mathf.Lerp(Mathf.Min(.4f*owner.Size,far),far,blow);
                shot.transform.right=way;
                shot.transform.localScale=Vector3.one*(data.armed?owner.VisualScale:data.Body);
            }
        }

        void Swing(EnemyStrike strike)
        {
            if (ai.Struck && swingAt<0) swingAt=Time.time;
            float t=(Time.time-swingAt)/SwingSeconds;
            for (int i=0;i<branches.Count;i++)
            {
                var swing=branches[i].swing;
                swing.enabled=ai.Struck && t<1 && i<strike.Spread;
                if (!swing.enabled) continue;
                Aim(swing,strike,i);
                Slash(swing,strike,t);
                swing.color=owner.Data.swing;
            }
        }

        static readonly int slashId=Shader.PropertyToID("_Slash"),gridId=Shader.PropertyToID("_Grid");
        static MaterialPropertyBlock block;
        // 판정 범위와 같은 크기의 사각형에 휩쓰는 검광, 뻗는 섬광, 충격파를 그린다.
        void Slash(SpriteRenderer part,EnemyStrike strike,float t)
        {
            bool line=strike.shape==StrikeShape.Line;
            // 몸을 돌려 휘두르는 원형 공격은 충격파 대신 한 바퀴 도는 검광이다.
            bool sweep=strike.shape==StrikeShape.Arc || strike.shape==StrikeShape.Circle && strike.motion is AttackMotion.Spin or AttackMotion.Reap or AttackMotion.Slash;
            var size=line?new Vector2(strike.range,strike.size):Vector2.one*(strike.range*2);
            part.transform.localScale=new Vector3(size.x,size.y,1);
            if (line) part.transform.position+=part.transform.right*(size.x*.5f);
            float half=strike.shape==StrikeShape.Arc?Mathf.Min(180,strike.size*.5f)*Mathf.Deg2Rad:Mathf.PI;
            block??=new MaterialPropertyBlock();
            part.GetPropertyBlock(block);
            block.SetVector(slashId,new Vector4(sweep?0:line?1:strike.shape==StrikeShape.Ground?3:2,half,ai.Aim.x<0?-1:1,t));
            block.SetVector(gridId,new Vector4(Mathf.Round(size.x*Unit*2),Mathf.Round(size.y*Unit*2),strike.motion==AttackMotion.Claw?3:1,seed+ai.Blow*3));
            part.SetPropertyBlock(block);
        }

        static float Snap(float value)=>Mathf.Round(value*Unit)/Unit;

        // 예고와 궤적 그림을 판정 범위와 같은 크기의 20픽셀 격자로 만든다. 모양이 같은 공격은 그림을 공유한다.
        internal static class Shapes
        {
            enum Look { Area, Edge, Trail }
            static readonly Dictionary<(StrikeShape,int,int,Look),Sprite> cache=new();

            public static Sprite Area(EnemyStrike strike)=>Get(strike,Look.Area);
            public static Sprite Edge(EnemyStrike strike)=>Get(strike,Look.Edge);
            public static Sprite Swing(EnemyStrike strike)=>Get(strike,Look.Trail);

            static Sprite Get(EnemyStrike strike,Look look)
            {
                int range=Mathf.Max(4,Mathf.RoundToInt(strike.range*Unit));
                bool line=strike.shape==StrikeShape.Line;
                int size=line?Mathf.Max(4,Mathf.RoundToInt(strike.size*Unit)):strike.shape==StrikeShape.Arc?Mathf.RoundToInt(Mathf.Min(360,strike.size)):360;
                var key=(strike.shape,range,size,look);
                if (cache.TryGetValue(key,out var sprite) && sprite) return sprite;
                int w=line?range:range*2,h=line?size:range*2;
                var texture=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
                var pixels=new Color32[w*h];
                for (int y=0;y<h;y++) for (int x=0;x<w;x++)
                    pixels[y*w+x]=new Color32(255,255,255,(byte)(255*(look==Look.Trail?Trail(strike.shape,x,y,w,h,size):Fill(strike.shape,x,y,w,h,size,look==Look.Edge))));
                texture.SetPixels32(pixels);
                texture.Apply(false,true);
                sprite=Sprite.Create(texture,new Rect(0,0,w,h),line?new Vector2(0,.5f):Vector2.one*.5f,Unit,0,SpriteMeshType.FullRect);
                sprite.hideFlags=HideFlags.HideAndDontSave;
                cache[key]=sprite;
                return sprite;
            }

            static bool Inside(StrikeShape shape,int x,int y,int w,int h,int size)
            {
                if (x<0 || y<0 || x>=w || y>=h) return false;
                if (shape is StrikeShape.Line or StrikeShape.Ground) return true;
                float dx=x+.5f-w*.5f,dy=y+.5f-h*.5f;
                return dx*dx+dy*dy<=w*w*.25f && (size>=360 || Mathf.Abs(Mathf.Atan2(dy,dx))*Mathf.Rad2Deg<=size*.5f);
            }

            static float Fill(StrikeShape shape,int x,int y,int w,int h,int size,bool border)
            {
                if (!Inside(shape,x,y,w,h,size)) return 0;
                bool edge=!Inside(shape,x-1,y,w,h,size) || !Inside(shape,x+1,y,w,h,size) || !Inside(shape,x,y-1,w,h,size) || !Inside(shape,x,y+1,w,h,size);
                // 몸 위에 겹쳐 그리는 가장자리는 공격하는 쪽의 몸 한가운데를 가로지르지 않게 바깥쪽만 남긴다.
                if (border && edge && shape!=StrikeShape.Ground)
                {
                    edge=shape==StrikeShape.Line?x>h*.75f:new Vector2(x+.5f-w*.5f,y+.5f-h*.5f).magnitude>w*.31f;
                }
                return edge?1:border?0:(x+y)%4==0?.5f:.34f;
            }

            static float Trail(StrikeShape shape,int x,int y,int w,int h,int size)
            {
                float dx=x+.5f-w*.5f,dy=y+.5f-h*.5f;
                switch (shape)
                {
                    case StrikeShape.Line:
                        // 끝으로 갈수록 두꺼워지는 찌르기 궤적
                        float u=(x+.5f)/w,half=h*.5f*.42f*Mathf.Sin(Mathf.PI*Mathf.Min(1,u*.9f+.05f));
                        return Mathf.Abs(dy)<=half?(Mathf.Abs(dy)<half*.45f?1:.6f):0;
                    case StrikeShape.Ground:
                        // 바닥에서 퍼지는 충격 자국
                        float box=Mathf.Max(Mathf.Abs(dx),Mathf.Abs(dy))/(w*.5f);
                        return box>.84f?1:(x*7+y*5)%9==0 && box>.35f?.8f:0;
                    default:
                        // 바깥은 두껍고 양 끝은 뾰족한 초승달. 원형 공격은 고리 모양이 된다.
                        float radius=Mathf.Sqrt(dx*dx+dy*dy)/(w*.5f),angle=Mathf.Abs(Mathf.Atan2(dy,dx))*Mathf.Rad2Deg/(size*.5f);
                        if (radius>1 || angle>1) return 0;
                        float thick=.36f*(size>=360?.8f:Mathf.Sqrt(1-angle*angle));
                        return radius<1-thick?0:radius>1-thick*.45f?1:.55f;
                }
            }
        }
    }
}
