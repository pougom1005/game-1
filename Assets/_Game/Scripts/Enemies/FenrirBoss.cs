using System.Collections.Generic;
using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    // 봉인된 늑대의 체력별 패턴과 외형. EnemyData에 Fenrir 데이터가 있을 때만 EnemyController가 붙인다.
    // 공격의 순서, 재사용 시간, 판정은 EnemyAI가 그대로 맡고 여기서는 무엇을 언제 쓸지만 알려 준다.
    // 코루틴 없이 상태와 시각만으로 움직이므로 도중에 사라져도 남는 동작이 없다.
    [DefaultExecutionOrder(45),RequireComponent(typeof(EnemyAI),typeof(EnemyController))]
    public sealed class FenrirBoss : BossPhases
    {
        enum Phase { Crack, Resist, Eclipse }
        const int Splinters=12;
        const float SplinterSeconds=.7f,RingSeconds=.6f,RingRange=3;

        EnemyAttackView view;
        EnemyAura aura;
        SpriteRenderer fur,eyes,seal,ring;
        readonly SpriteRenderer[] splinters=new SpriteRenderer[Splinters];
        readonly Queue<Phase> waiting=new();
        // 이미 지나간 체력 조건. 회복한 뒤 다시 내려가도 두 번 실행하지 않는다.
        int passed;
        int dropped;
        float barrageAt=-1,resistAt,ringAt=-10,burstAt=-10;
        BossDarkness dark;

        public bool Cracked {get;private set;}
        public bool Resisting {get;private set;}
        public bool Eclipsed {get;private set;}
        public BossDarkness Darkness => dark;
        FenrirData Rules => owner.Data.fenrir;
        // 더하지 않고 상태에서 바로 읽으므로 균열을 되풀이해도 쌓이지 않는다.
        internal override float MoveScale => Cracked?1+Rules.moveBonus:1;
        protected override float LeapHeight => Rules.leapHeight;
        protected override float DropSeconds => Rules.dropSeconds;
        // 암전 중에는 예고와 공격 효과를 어둠 위에 그린다. 가장 낮은 예고의 순서가 -1이다.
        internal int Lift => Eclipsed?Rules.darknessOrder+2:0;

        protected override void Awake()
        {
            base.Awake();
            view=GetComponent<EnemyAttackView>();
            fur=Part("Fenrir fur",body.sortingOrder,-.01f);
            eyes=Part("Fenrir eyes",body.sortingOrder,-.03f);
            seal=Part("Fenrir seal",body.sortingOrder,-.02f);
            ring=Part("Fenrir roar",3,0);
            for (int i=0;i<Splinters;i++) splinters[i]=Part("Seal splinter",6,0);
        }

        void OnEnable()
        {
            health.Damaged+=Observe;
            health.Died+=End;
            ai.Landed+=Land;
        }

        void OnDisable()
        {
            health.Damaged-=Observe;
            health.Died-=End;
            ai.Landed-=Land;
            End();
        }

        // 예약한 패턴과 파편 낙하를 멈춘다. 떨어지던 파편과 어둠은 보스가 쓰러진 것을 보고 스스로 사라진다.
        void End()
        {
            waiting.Clear();
            barrageAt=-1;
        }

        void Observe(DamageResult hit)
        {
            if (health.IsDead) return;
            float left=health.Current/health.Maximum;
            // 한 번에 여러 조건을 지나도 70, 50, 30% 순서로 모두 예약한다.
            Pass(Phase.Crack,left<=Rules.crackBelow);
            Pass(Phase.Resist,left<=Rules.resistBelow);
            Pass(Phase.Eclipse,left<=Rules.eclipseBelow);
        }

        void Pass(Phase phase,bool reached)
        {
            int bit=1<<(int)phase;
            if (!reached || (passed&bit)!=0) return;
            passed|=bit;
            waiting.Enqueue(phase);
        }

        // 균열은 체력 조건으로 한 번 실행한 뒤부터 일반 공격과 함께 고를 수 있다.
        internal override bool Allows(EnemyStrike strike) => strike.step!=StrikeStep.Barrage || Cracked;

        // 예약된 체력 패턴을 하나 꺼낸다. index는 재사용 시간을 관리할 고유 공격의 번호다.
        internal override bool Next(out EnemyStrike strike,out int index)
        {
            strike=null;
            index=-1;
            if (waiting.Count==0) return false;
            switch (waiting.Dequeue())
            {
                case Phase.Crack:
                    Cracked=true;
                    index=System.Array.FindIndex(owner.Data.specials,s=>s.step==StrikeStep.Barrage);
                    if (index<0) { Debug.LogError("펜리르의 Specials에 Barrage 공격이 없습니다.",this);return false; }
                    strike=owner.Data.Fit(owner.Data.specials[index]);
                    break;
                case Phase.Resist:
                    Resisting=true;
                    resistAt=Time.time;
                    if (!aura && !TryGetComponent(out aura)) aura=gameObject.AddComponent<EnemyAura>();
                    aura.Extra=Rules.auraColor;
                    strike=Roar("속박에 대한 저항",Rules.resistRoar);
                    break;
                default:
                    Eclipsed=true;
                    dark=BossDarkness.Spread(owner,ai.Target,Rules);
                    strike=Roar("태양을 삼킨 늑대",Rules.eclipseSeconds);
                    break;
            }
            return true;
        }


        // EnemyAI가 넘겨주는 사본만 고치므로 선딜레이 감소가 쌓이지 않는다.
        internal override void Tune(EnemyStrike strike)
        {
            if (strike.step==StrikeStep.Barrage) strike.strike=Rules.BarrageSeconds+.2f;
            else if (Resisting && !strike.Harmless) strike.windup*=Rules.windupScale;
        }

        void Land(EnemyStrike strike)
        {
            if (strike.step!=StrikeStep.Barrage) return;
            barrageAt=Time.time;
            dropped=0;
        }

        void FixedUpdate()
        {
            if (barrageAt<0) return;
            if (ai.State!=EnemyState.Attack || ai.Strike==null || ai.Strike.step!=StrikeStep.Barrage) { barrageAt=-1;return; }
            if (dropped>=Rules.shards || Time.time<barrageAt+dropped*Rules.shardInterval-.0001f) return;
            Vector2 at=ai.Target.transform.position;
            if (dropped>0) at+=Random.insideUnitCircle*(Rules.shardScatter*CombatRulesData.Reach);
            FallingShard.Drop(owner,this,ai.Target,at);
            dropped++;
        }

        // ---------------------------------------------------------------- 표시


        bool Roaring => ai.Strike!=null && ai.State==EnemyState.Windup && ai.Strike.Harmless;
        EnemyStrike roared;

        void LateUpdate()
        {
            if (!Rules) return;
            view.Lift=health.IsDead?0:Lift;
            Leap();
            Dress();
            if (Roaring && roared!=ai.Strike)
            {
                roared=ai.Strike;
                ringAt=Time.time;
                if (roared.step==StrikeStep.Barrage) burstAt=Time.time;
            }
            Wave();
            Splinter();
        }


        // 원본 그림은 그대로 두고 털, 눈, 사슬을 몸과 같은 자리에 겹쳐 그린다.
        void Dress()
        {
            // 목록에 없는 그림에는 아무것도 겹치지 않는다.
            FenrirData.Layer layer=default;
            foreach (var item in Rules.layers) if (item.body==body.sprite) { layer=item;break; }
            float alpha=body.enabled?body.color.a:0;
            float grown=Resisting?Mathf.Clamp01((Time.time-resistAt)/Rules.furSeconds):0;
            float beat=.5f+.5f*Mathf.Sin(Time.time*5);
            Cover(fur,layer.fur,Rules.furColor,grown*alpha,default);
            Cover(eyes,layer.eyes,Rules.eyeColor,grown*alpha*Mathf.Lerp(.8f,1,beat),default);
            // 암전 중에는 눈빛만 어둠 위에 남는다. 뛰어올라 몸이 사라지면 눈빛도 함께 사라진다.
            eyes.sortingOrder=Eclipsed && !health.IsDead?Rules.darknessOrder+1:body.sortingOrder;
            // 봉인은 흔들리기만 하고 끝까지 몸에 남는다.
            bool shaking=ai.Strike!=null && ai.Strike.step==StrikeStep.Barrage && ai.State is EnemyState.Windup or EnemyState.Attack;
            var jolt=new Vector3(Mathf.Round(Mathf.Sin(Time.time*61)*1.4f),Mathf.Round(Mathf.Sin(Time.time*47)*1.4f))/26;
            Cover(seal,layer.seal,Rules.sealColor,shaking?alpha*Mathf.Lerp(.6f,1,beat):0,jolt);
        }

        void Cover(SpriteRenderer part,Sprite sprite,Color color,float alpha,Vector3 shift)
        {
            part.enabled=sprite && alpha>.001f;
            if (!part.enabled) return;
            part.sprite=sprite;
            part.flipX=body.flipX;
            float depth=part.transform.localPosition.z;
            var at=body.transform.localPosition+shift;
            part.transform.localPosition=new Vector3(at.x,at.y,depth);
            part.transform.localRotation=body.transform.localRotation;
            part.transform.localScale=body.transform.localScale;
            color.a*=alpha;
            part.color=color;
        }

        static readonly EnemyStrike ringShape=new(){shape=StrikeShape.Circle,range=RingRange};
        // 포효할 때 퍼지는 옅은 고리. 공격 예고와 헷갈리지 않게 빨간색을 쓰지 않는다.
        void Wave()
        {
            float t=(Time.time-ringAt)/RingSeconds;
            ring.enabled=t<1 && !health.IsDead;
            if (!ring.enabled) return;
            if (!ring.sprite) ring.sprite=EnemyAttackView.Shapes.Swing(ringShape);
            ring.transform.localScale=Vector3.one*(Mathf.Lerp(.3f,2,t)*CombatRulesData.Reach);
            ring.color=new Color(.92f,.95f,1,.45f*(1-t));
        }

        // 균열이 시작될 때 사슬에서 튀는 빛 조각
        void Splinter()
        {
            float t=(Time.time-burstAt)/SplinterSeconds;
            for (int i=0;i<Splinters;i++)
            {
                var part=splinters[i];
                part.enabled=t<1 && !health.IsDead && Rules.shardSprite;
                if (!part.enabled) continue;
                part.sprite=Rules.shardSprite;
                part.sortingOrder=6+Lift;
                var way=EnemyStrike.Turned(Vector2.up,i*360f/Splinters+i*17%23);
                part.transform.localPosition=way*(Mathf.Lerp(.6f,2.6f+i%3*.5f,1-(1-t)*(1-t))*CombatRulesData.Reach);
                part.transform.up=way;
                part.transform.localScale=Vector3.one*.5f;
                var color=Rules.sealColor;
                color.a*=1-t*t;
                part.color=color;
            }
        }
    }
}
