using UnityEngine;

namespace Labyrinth.Combat
{
    [CreateAssetMenu(menuName="Labyrinth/Combat tuning")]
    public sealed class CombatTuning : ScriptableObject
    {
        [Header("Dash")]
        [Min(.01f)] public float dashTime=.16f;
        [Min(0)] public float dashGrace=.20f;
        [Min(.01f)] public float dashCooldown=.85f;
        [Min(1)] public float dashDistance=132;
        [Header("Timing (seconds)")]
        [Min(0)] public float buffer=.12f;
        [Min(0)] public float comboWindow=.60f;
        [Min(0)] public float hurtGrace=.65f;
        [Min(.04f)] public float fireInterval=.16f;
        [Header("Sword")]
        public Strike first=new Strike(4,85,120,.05f,.22f,210,.04f);
        public Strike second=new Strike(5,94,150,.06f,.25f,245,.04f);
        public Strike finisher=new Strike(9,113,210,.10f,.39f,510,.08f);

        public Strike Swing(int stage) => stage==3 ? finisher : stage==2 ? second : first;
    }

    [System.Serializable]
    public struct Strike
    {
        [Min(1)] public int damage;
        [Min(1)] public float reach;
        [Range(1,360)] public float arc;
        [Min(0)] public float windup;
        [Min(.04f)] public float duration;
        [Min(0)] public float knockback;
        [Range(0,.15f)] public float hitStop;

        public Strike(int damage,float reach,float arc,float windup,float duration,float knockback,float hitStop)
        {
            this.damage=damage;
            this.reach=reach;
            this.arc=arc;
            this.windup=windup;
            this.duration=duration;
            this.knockback=knockback;
            this.hitStop=hitStop;
        }

        public bool Contains(Vector2 relative,float radius,Vector2 facing)
        {
            if(relative.sqrMagnitude>(reach+radius)*(reach+radius)) return false;
            if(relative.sqrMagnitude<=radius*radius) return true;
            return Vector2.Dot(relative.normalized,facing)>=Mathf.Cos(arc*.5f*Mathf.Deg2Rad);
        }
    }
}
