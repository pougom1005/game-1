using System.Collections.Generic;
using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    // 고블린 주술사와 고블린 로드의 부하 소집, 분노, 피의 의식과 공격 효과.
    // EnemyData에 Goblin Boss 데이터가 있을 때만 EnemyController가 붙인다. 둘의 차이는 데이터에만 있다.
    [DefaultExecutionOrder(45),RequireComponent(typeof(EnemyAI),typeof(EnemyController))]
    public sealed class GoblinBoss : BossPhases
    {
        // 바닥에서 터지는 그림 하나
        struct Play { public Sprite[] frames;public Vector2 at;public float since,scale; }
        const float QuakeStep=1.15f,QuakeSpeed=28;
        readonly Queue<bool> waiting=new();
        readonly List<Play> plays=new();
        readonly List<SpriteRenderer> parts=new(), flying=new();
        // 이미 지나간 체력 조건. 회복한 뒤 다시 내려가도 두 번 실행하지 않는다.
        bool called,rage;
        // 진행 중인 체력 패턴. 순간이동처럼 피해가 없는 다른 동작과 구분한다.
        EnemyStrike roar;

        public bool Called => called;
        public bool Enraged {get;private set;}
        GoblinBossData Rules => owner.Data.goblinBoss;
        internal override float MoveScale => Enraged?1+Rules.moveBonus:1;
        protected override float LeapHeight => 15;
        protected override float DropSeconds => .16f;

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

        // 우두머리가 쓰러지면 부하도 사라져 방을 막거나 보상 도중에 공격하지 않는다.
        void End()
        {
            waiting.Clear();
            Dismiss();
        }

        void Observe(DamageResult hit)
        {
            if (health.IsDead) return;
            float left=health.Current/health.Maximum;
            if (!called && left<=Rules.callBelow) { called=true;waiting.Enqueue(false); }
            if (!rage && left<=Rules.rageBelow) { rage=true;waiting.Enqueue(true); }
        }

        static bool Lobbed(EnemyStrike strike) => strike.shape==StrikeShape.Burst && strike.Spread>1;
        static bool Quakes(EnemyStrike strike) => strike.shape==StrikeShape.Line && strike.motion==AttackMotion.Slam;
        // 던지는 공격은 첫 소집을 마친 뒤부터 쓴다.
        internal override bool Allows(EnemyStrike strike) => called || !Lobbed(strike);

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
                // 의식은 제물을 먼저 불러 놓고 시작한다. 그사이에 처치하면 회복을 막을 수 있다.
                if (Rules.sacrifice>0) Call(Rules.minion,Rules.rageCount,Rules.maxMinions,Rules.callDistance);
            }
            strike=roar=Roar(angry?Rules.rageTitle:Rules.callTitle,angry?Rules.rageSeconds:Rules.callSeconds);
            return true;
        }

        // EnemyAI가 넘겨주는 사본만 고치므로 강화가 쌓이지 않는다.
        internal override void Tune(EnemyStrike strike)
        {
            if (!Enraged || strike.Harmless) return;
            strike.windup*=Rules.windupScale;
            if (strike.shape==StrikeShape.Line && strike.Spread>1) strike.spread+=Rules.extraShots;
            if (strike.Lunges) strike.count=Mathf.Max(strike.count,Rules.charges);
            else if (strike.count>1) strike.count+=Rules.extraBlows;
        }

        void Land(EnemyStrike strike)
        {
            if (strike==roar)
            {
                bool angry=strike.title==Rules.rageTitle;
                roar=null;
                if (angry && Rules.sacrifice>0) Sacrifice();
                else Call(Rules.minion,angry?Rules.rageCount:Rules.callCount,Rules.maxMinions,Rules.callDistance);
                return;
            }
            if (strike.Harmless) return;
            if (strike.shape==StrikeShape.Burst)
                for (int i=0;i<strike.Spread;i++) Burst(Lobbed(strike)?Rules.splash:Rules.blast,strike.Center(ai.Origin,i),strike.range*2,0);
            else if (Quakes(strike))
                for (int i=0;i<strike.Spread;i++)
                {
                    var way=strike.Heading(ai.Aim,i);
                    float far=EnemyAttack.Reach(transform.position,way,strike.range),step=QuakeStep*CombatRulesData.Reach;
                    for (float at=step;at<=far;at+=step) Burst(Rules.quake,(Vector2)transform.position+way*at,strike.size*1.1f,at/QuakeSpeed);
                }
        }

        void Sacrifice()
        {
            int count=0;
            foreach (var minion in Living())
            {
                Burst(Rules.blast,minion.transform.position,2*CombatRulesData.Reach,0);
                minion.Health.Perish();
                count++;
            }
            if (count>0) health.Heal(health.Maximum*Rules.sacrifice*count);
        }

        void Burst(Sprite[] frames,Vector2 at,float width,float delay)
        {
            if (frames==null || frames.Length==0) return;
            float widest=0;
            foreach (var frame in frames) widest=Mathf.Max(widest,frame.bounds.size.x);
            plays.Add(new Play{frames=frames,at=at,since=Time.time+delay,scale=width/widest});
        }

        // ---------------------------------------------------------------- 표시

        void LateUpdate()
        {
            if (!Rules) return;
            Lob();
            int shown=0;
            for (int i=plays.Count-1;i>=0;i--)
            {
                var play=plays[i];
                float age=Time.time-play.since;
                if (age>=play.frames.Length*Rules.frameSeconds) { plays.RemoveAt(i);continue; }
                if (age<0) continue;
                var part=Slot(parts,shown++);
                part.sprite=EnemyMotionData.At(play.frames,age/(play.frames.Length*Rules.frameSeconds));
                part.transform.position=play.at;
                part.transform.localScale=Vector3.one*play.scale;
                part.enabled=true;
            }
            for (int i=shown;i<parts.Count;i++) parts[i].enabled=false;
        }

        SpriteRenderer Slot(List<SpriteRenderer> list,int i)
        {
            while (list.Count<=i) list.Add(Part("Goblin effect",6,0));
            return list[i];
        }

        // 손을 떠난 물건이 포물선을 그리며 날아가 판정 시점에 예고한 지점에 떨어진다.
        void Lob()
        {
            var strike=ai.Strike;
            bool thrown=strike!=null && Lobbed(strike) && ai.State==EnemyState.Attack && !ai.Struck && !health.IsDead && Rules.lob;
            int count=thrown?strike.Spread:0;
            float t=thrown?Mathf.Clamp01(ai.Progress/Mathf.Max(.05f,strike.hitPoint)):0;
            Vector2 from=(Vector2)transform.position+Vector2.up*(owner.Size*owner.Data.Body);
            for (int i=0;i<Mathf.Max(count,flying.Count);i++)
            {
                var part=Slot(flying,i);
                part.enabled=i<count;
                if (!part.enabled) continue;
                part.sprite=Rules.lob;
                part.transform.position=Vector2.Lerp(from,strike.Center(ai.Origin,i),t)+Vector2.up*(Mathf.Sin(Mathf.PI*t)*Rules.lobHeight);
                part.transform.localRotation=Quaternion.Euler(0,0,Mathf.Round(t*(i%2==0?-540:540)/45)*45);
                part.transform.localScale=Vector3.one;
            }
        }
    }
}
