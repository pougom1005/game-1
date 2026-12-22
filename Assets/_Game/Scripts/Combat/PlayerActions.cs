using UnityEngine;

namespace Labyrinth.Combat
{
    public enum ActionState { Idle, Move, Slash, Shoot, Dash, Hurt }

    // Simulation clock only. Input sampling and rendering live outside this class.
    public sealed class PlayerActions
    {
        public ActionState State { get; private set; }
        public int Combo { get; private set; }
        public float Cooldown { get; private set; }
        public float Grace { get; private set; }
        public float Elapsed { get; private set; }
        public Vector2 Facing { get; private set; }
        public Vector2 Displacement { get; private set; }
        public bool HitFrame { get; private set; }
        public bool Fired { get; private set; }
        public bool DashStarted { get; private set; }
        public bool DashEnded { get; private set; }
        public bool Frozen => freeze>0;

        readonly CombatTuning tuning;
        float slashQueue, shotQueue, dashQueue, comboLeft, duration, freeze;
        bool struck;
        Vector2 push;

        public PlayerActions(CombatTuning data)
        {
            tuning=data;
            Reset();
        }

        public void Reset(float grace=0)
        {
            State=ActionState.Idle;
            Cooldown=Elapsed=comboLeft=duration=freeze=0;
            slashQueue=shotQueue=dashQueue=0;
            Combo=0;
            Grace=grace;
            Facing=Vector2.right;
            Displacement=push=Vector2.zero;
            HitFrame=Fired=DashStarted=DashEnded=struck=false;
        }

        public void Protect(float time) => Grace=Mathf.Max(Grace,time);
        public void StopOnHit(float time) => freeze=Mathf.Max(freeze,time);

        public bool TryHurt(Vector2 away,float bonusGrace)
        {
            if(Grace>0 || State==ActionState.Hurt) return false;
            Grace=tuning.hurtGrace+bonusGrace;
            State=ActionState.Hurt;
            duration=.10f;
            Elapsed=comboLeft=0;
            Combo=0;
            push=away.normalized*235;
            StopOnHit(.035f);
            return true;
        }

        // Return false during local hit stop so monsters and projectiles freeze together.
        public bool Step(float dt,Vector2 move,Vector2 aim,bool slash,bool shoot,bool dash,
                         float speed,float dashDelay,float shotDelay,float attackRate=1f)
        {
            HitFrame=Fired=DashStarted=DashEnded=false;
            Displacement=Vector2.zero;
            float buffer=Mathf.Max(.001f,tuning.buffer);
            if(slash) slashQueue=buffer;
            if(shoot) shotQueue=buffer;
            if(dash) dashQueue=buffer;
            if(freeze>0)
            {
                freeze-=dt;
                return false;
            }
            Cooldown=Mathf.Max(0,Cooldown-dt);
            Grace=Mathf.Max(0,Grace-dt);
            comboLeft-=dt;
            if(aim.sqrMagnitude<.001f) aim=Facing;
            if(dashQueue>0 && Cooldown<=0 && State!=ActionState.Hurt && State!=ActionState.Dash)
            {
                State=ActionState.Dash;
                Facing=move.sqrMagnitude>0 ? move.normalized : aim.normalized;
                duration=tuning.dashTime;
                Cooldown=dashDelay;
                Protect(tuning.dashGrace);
                Elapsed=dashQueue=slashQueue=shotQueue=comboLeft=0;
                Combo=0;
                DashStarted=true;
            }
            else if(State==ActionState.Idle || State==ActionState.Move)
            {
                Facing=aim.normalized;
                State=move.sqrMagnitude>0 ? ActionState.Move : ActionState.Idle;
                if(slashQueue>0)
                {
                    State=ActionState.Slash;
                    Combo=comboLeft>0 ? Combo%3+1 : 1;
                    comboLeft=tuning.comboWindow;
                    duration=tuning.Swing(Combo).duration;
                    Elapsed=slashQueue=shotQueue=0;
                    struck=false;
                }
                else if(shotQueue>0)
                {
                    State=ActionState.Shoot;
                    Fired=true;
                    duration=shotDelay;
                    Elapsed=shotQueue=comboLeft=0;
                    Combo=0;
                }
                else if(comboLeft<=0) Combo=0;
            }
            dashQueue-=dt;
            slashQueue-=dt;
            shotQueue-=dt;
            float active=Mathf.Min(dt,Mathf.Max(0,duration-Elapsed));
            // The animation clock drives both weapon recovery and the contact frame.
            bool attacking=State==ActionState.Slash || State==ActionState.Shoot;
            Elapsed+=attacking ? dt*attackRate : dt;
            switch(State)
            {
                case ActionState.Dash:
                    Displacement=Facing*(tuning.dashDistance*active/duration);
                    DashEnded=Elapsed>=duration;
                    break;
                case ActionState.Hurt:
                    Displacement=push*active;
                    break;
                case ActionState.Slash:
                    var attack=tuning.Swing(Combo);
                    if(!struck && Elapsed>=Mathf.Min(attack.windup,duration))
                    {
                        struck=HitFrame=true;
                        Displacement=Facing*(Combo==3 ? 16 : 9);
                    }
                    Displacement+=move*(speed*dt*.45f);
                    break;
                default:
                    Displacement=move*(speed*dt);
                    break;
            }
            if(State!=ActionState.Move && State!=ActionState.Idle && Elapsed>=duration)
                State=ActionState.Idle;
            return true;
        }
    }
}
