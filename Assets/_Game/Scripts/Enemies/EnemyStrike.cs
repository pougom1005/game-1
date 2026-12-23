using System;
using UnityEngine;

namespace DarkFantasy.Data
{
    // 무기를 휘두르는 방식. 몬스터마다 다른 동작을 고른다.
    public enum AttackMotion { Slash, Chop, Slam, Thrust, Claw, Leap, Reap, Shoot, Spin }
    // Ground는 준비를 시작할 때 고정한 지점을 중심으로 한 사각 범위다.
    public enum StrikeShape { Arc, Line, Circle, Ground }

    // 공격 한 번의 범위와 시간. 예고 표시와 피해 판정이 같은 값을 쓰므로 보이는 범위가 곧 판정 범위다.
    [Serializable] public sealed class EnemyStrike
    {
        public string title;
        public StrikeShape shape;
        public AttackMotion motion;
        [Min(.1f)] public float range=1.2f;
        [Tooltip("Arc는 각도, Line은 폭")] public float size=150;
        [Tooltip("예고 표시와 준비 동작 시간"),Min(0)] public float windup=.6f;
        [Tooltip("공격 동작 시간"),Min(.02f)] public float strike=.2f;
        [Tooltip("공격 동작 중 피해를 판정하는 시점"),Range(0,1)] public float hitPoint=.4f;
        [Min(0)] public float recovery=.8f;
        [Tooltip("판정 시점부터 같은 공격을 다시 쓰기까지의 시간"),Min(0)] public float cooldown=5;
        [Min(0)] public float damage=1;

        public bool Hits(Vector2 origin,Vector2 aim,Vector2 target)
        {
            var delta=target-origin;
            switch(shape)
            {
                case StrikeShape.Ground:
                    return Mathf.Max(Mathf.Abs(delta.x),Mathf.Abs(delta.y))<=range;
                case StrikeShape.Line:
                    float along=Vector2.Dot(delta,aim);
                    return along>=0 && along<=range && Mathf.Abs(delta.x*aim.y-delta.y*aim.x)<=size*.5f;
                default:
                    if(delta.sqrMagnitude>range*range) return false;
                    return shape==StrikeShape.Circle || size>=360 || delta.sqrMagnitude<.0001f || Vector2.Angle(aim,delta)<=size*.5f;
            }
        }
    }
}
