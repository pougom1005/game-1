using System.Collections.Generic;
using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    // 슬라임 킹의 분열, 분노, 외형. EnemyData에 Slime King 데이터가 있을 때만 EnemyController가 붙인다.
    [DefaultExecutionOrder(45),RequireComponent(typeof(EnemyAI),typeof(EnemyController))]
    public sealed class SlimeKingBoss : BossPhases
    {
        const float RainHeight=9,FlySeconds=.45f;
        readonly Queue<bool> waiting=new();

        readonly List<SpriteRenderer> rain=new(), flying=new();
        List<Vector2> goals=new();
        float flyAt=-10;
        // 이미 지나간 체력 조건. 회복한 뒤 다시 내려가도 두 번 실행하지 않는다.
        bool split,rage;
        int calling;

        public bool Split => split;
        public bool Enraged {get;private set;}

        SlimeKingData Rules => owner.Data.slimeKing;
        internal override float MoveScale => Enraged?1+Rules.moveBonus:1;
        protected override float LeapHeight => Rules.leapHeight;
        protected override float DropSeconds => Rules.dropSeconds;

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
            waiting.Clear();
        }

        // 왕이 쓰러지면 부하도 함께 녹아내린다. 부하가 남아 방을 막거나 보상 도중에 공격하지 않는다.
        void End()
        {
            waiting.Clear();
            Dismiss();
        }

        void Observe(DamageResult hit)
        {
            if (health.IsDead) return;
            float left=health.Current/health.Maximum;
            if (!split && left<=Rules.splitBelow) { split=true;waiting.Enqueue(false); }
            if (!rage && left<=Rules.rageBelow) { rage=true;waiting.Enqueue(true); }
        }

        // 점액비는 첫 분열을 마친 뒤부터 쓴다.
        internal override bool Allows(EnemyStrike strike) => split || !Rain(strike);
        // 여러 지점에 한꺼번에 떨어지는 공격
        static bool Rain(EnemyStrike strike) => strike.shape==StrikeShape.Burst && strike.Spread>1;

        internal override bool Next(out EnemyStrike strike,out int index)
        {
            strike=null;
            index=-1;
            if (waiting.Count==0) return false;
            bool angry=waiting.Dequeue();
            if (angry)
            {
                Enraged=true;
                if (!TryGetComponent(out EnemyAura aura)) aura=gameObject.AddComponent<EnemyAura>();
                aura.Extra=Rules.auraColor;
            }
            calling=angry?Rules.rageCount:Rules.splitCount;
            strike=Roar(angry?"왕의 분노":"분열",Rules.splitSeconds);
            return true;
        }

        // EnemyAI가 넘겨주는 사본만 고치므로 강화가 쌓이지 않는다.
        internal override void Tune(EnemyStrike strike)
        {
            if (!Enraged || strike.Harmless) return;
            strike.windup*=Rules.windupScale;
            if (strike.shape==StrikeShape.Line && strike.Spread>1) strike.spread+=Rules.extraShots;
            if (strike.step==StrikeStep.Skyfall) strike.count=Mathf.Max(strike.count,Rules.leaps);
        }

        void Land(EnemyStrike strike)
        {
            if (!strike.Harmless || calling<=0) return;
            goals=Call(Rules.minion,calling,Rules.maxMinions,Rules.splitDistance);
            calling=0;
            flyAt=Time.time;
        }

        // ---------------------------------------------------------------- 표시

        void LateUpdate()
        {
            if (!Rules) return;
            Leap();
            Bounce();
            Rain();
            Scatter();
        }

        // 걸을 때는 통통 튀고, 멈춰 있으면 숨 쉬듯 출렁이고, 부하를 부를 때는 크게 부푼다.
        void Bounce()
        {
            if (health.IsDead || !body.enabled) return;
            float scale=owner.VisualScale;
            if (ai.Strike==null)
            {
                bool walking=ai.State==EnemyState.Chase;
                float beat=Mathf.Sin(Time.time*(walking?8:3)),up=walking?Mathf.Max(0,beat):0;
                float press=walking?(beat<0?.09f*-beat:-.05f*beat):.025f*beat;
                body.transform.localRotation=Quaternion.identity;
                body.transform.localPosition=new Vector3(0,Mathf.Round((up*Rules.bounce*scale-Sink(press,scale))*20)/20);
                body.transform.localScale=new Vector3(1+press*.8f,1-press,1)*scale;
            }
            else if (ai.Strike.Harmless && ai.State==EnemyState.Windup)
            {
                float t=ai.Progress,shake=Mathf.Sin(Time.time*40)*.05f*t;
                body.transform.localScale=new Vector3(1+.16f*t+shake,1+.08f*t-shake,1)*scale;
            }
        }
        // 눌린 만큼 그림을 내려 발밑이 뜨지 않게 한다.
        float Sink(float press,float scale) => press*scale*body.sprite.bounds.extents.y;

        SpriteRenderer Glob(List<SpriteRenderer> list,int i)
        {
            while (list.Count<=i) list.Add(Part("Slime glob",7,0));
            list[i].sprite=Rules.glob;
            return list[i];
        }

        // 예고한 지점마다 점액 덩어리가 떨어진다. 판정 시점에 바닥에 닿는다.
        void Rain()
        {
            var strike=ai.Strike;
            bool falling=strike!=null && Rain(strike) && ai.State is EnemyState.Windup or EnemyState.Attack && !ai.Struck && !health.IsDead && Rules.glob;
            float left=!falling?1:(ai.Remaining+(ai.State==EnemyState.Windup?strike.strike*strike.hitPoint:-strike.strike*(1-strike.hitPoint)))/Rules.rainSeconds;
            int count=falling && left<1?strike.Spread:0;
            for (int i=0;i<Mathf.Max(count,rain.Count);i++)
            {
                var part=Glob(rain,i);
                part.enabled=i<count;
                if (!part.enabled) continue;
                part.transform.position=strike.Center(ai.Origin,i)+Vector2.up*(Mathf.Max(0,left)*RainHeight+.3f);
                part.transform.right=Vector2.down;
                part.transform.localScale=Vector3.one*1.6f;
            }
        }

        // 분열할 때 몸에서 떨어져 나가 부하가 나올 자리까지 날아가는 점액
        void Scatter()
        {
            float t=(Time.time-flyAt)/FlySeconds;
            int count=t<1 && !health.IsDead && Rules.glob?goals.Count:0;
            for (int i=0;i<Mathf.Max(count,flying.Count);i++)
            {
                var part=Glob(flying,i);
                part.enabled=i<count;
                if (!part.enabled) continue;
                Vector2 from=transform.position,way=goals[i]-from;
                part.transform.position=Vector2.Lerp(from,goals[i],t)+Vector2.up*(Mathf.Sin(Mathf.PI*t)*1.8f);
                part.transform.right=way+Vector2.up*(Mathf.Cos(Mathf.PI*t)*1.8f*Mathf.PI);
                part.transform.localScale=Vector3.one*1.4f;
            }
        }
    }
}
