using System;
using UnityEngine;

namespace DarkFantasy.Data
{
    // 무기를 휘두르는 방식. 몬스터마다 다른 동작을 고른다. Cast는 지팡이, Bash는 방패, Guard는 방패를 세운 자세다.
    public enum AttackMotion { Slash, Chop, Slam, Thrust, Claw, Leap, Reap, Shoot, Spin, Cast, Bash, Guard }
    // Ground는 준비를 시작할 때 고정한 지점을 중심으로 한 사각 범위, Burst는 같은 방식의 원형 범위다.
    public enum StrikeShape { Arc, Line, Circle, Ground, Burst }
    // Skyfall은 화면 밖으로 뛰어올라 고정한 지점에 떨어지고, Barrage는 제자리에서 낙하물을 부른다.
    // 공격에 딸린 몸의 움직임. 돌진은 예고한 경로를 따라가고, 순간이동은 벽이 없는 자리로만 옮긴다.
    public enum StrikeStep { None, Lunge, BackLunge, BlinkAway, BlinkBehind, Guard, Skyfall, Barrage }
    // 공격을 고를 수 있는 조건. Hurt는 방금 맞았을 때, Blocked는 방어 자세로 막아 냈을 때만 쓴다.
    public enum StrikeCue { Ready, Hurt, Blocked }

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
        [Tooltip("공격력에 곱하는 값. 0이면 피해도 예고도 없는 동작이다."),Min(0)] public float damage=1;

        [Header("패턴")]
        [Tooltip("준비된 공격이 여럿일 때 고를 비중"),Min(0)] public float weight=1;
        public StrikeCue cue;
        [Tooltip("이 거리보다 가까우면 쓰지 않는다"),Min(0)] public float near;
        [Tooltip("이 거리 안에서만 쓴다. 0이면 공격 범위를 따른다"),Min(0)] public float cast;
        [Tooltip("연달아 때리는 횟수. 매번 다시 예고한다"),Min(1)] public int count=1;
        [Tooltip("연속 공격 사이의 준비 시간"),Min(.05f)] public float gap=.3f;
        [Tooltip("한 번에 나가는 갈래의 수"),Min(1)] public int spread=1;
        [Tooltip("갈래 사이의 각도")] public float fan;
        public StrikeStep step;
        [Tooltip("등급에 따라 커진 몸집만큼 범위를 넓히지 않고 적힌 수치를 그대로 쓴다")] public bool exact;
        [Tooltip("Skyfall에서 뛰어오르는 데 쓰는 준비 시간의 비율. 그 뒤에 지점을 고정하고 예고를 시작한다"),Range(.05f,.6f)] public float rise=.2f;
        [Tooltip("돌진하는 거리"),Min(0)] public float travel;
        [Tooltip("돌진하기 전에 물러나는 거리"),Min(0)] public float back;
        [Tooltip("맞은 플레이어를 밀어내는 거리. 음수면 몬스터 쪽으로 끌어당긴다")] public float knock;

        [Header("속성 효과")]
        [Tooltip("맞은 플레이어에게 속성의 기본 효과와 별도로 거는 상태이상")] public StatusEffectData inflict;
        [Tooltip("때린 자리에 남는 장판의 유지 시간. 0이면 남기지 않는다"),Min(0)] public float pool;
        [Tooltip("장판의 반지름"),Min(.1f)] public float poolRadius=1;
        [Tooltip("장판이 한 번에 주는 피해의 공격력 배율"),Min(0)] public float poolDamage=.2f;
        [Tooltip("장판의 색. 알파가 0이면 몬스터의 속성 색을 쓴다.")] public Color poolColor=Color.clear;
        [Tooltip("타격 지점까지 번개 줄기를 그린다")] public bool bolt;

        public bool Harmless => damage<=0;
        public int Blows => Mathf.Max(1,count);
        public int Spread => Mathf.Max(1,spread);
        public bool Lunges => step is StrikeStep.Lunge or StrikeStep.BackLunge;
        // 조준한 지점에 고정되는 범위
        public bool Placed => shape is StrikeShape.Ground or StrikeShape.Burst;

        // 몸집만큼 넓힌 사본. 조준한 지점을 때리는 공격은 몸의 크기와 관계없으므로 그대로 둔다.
        internal EnemyStrike Grown(float reach,float width,float scale,float push,float pace)
        {
            var copy=(EnemyStrike)MemberwiseClone();
            if(!Placed && !Harmless && !exact)
            {
                copy.range+=reach;
                if(Lunges) copy.travel+=reach*.5f;
            }
            else width=0;
            // 거리는 모두 화면 배율을 따르고 시간은 선딜레이만 빨라진다.
            copy.range*=scale;
            if(shape==StrikeShape.Line) copy.size=size*scale+width;
            if(!Harmless) { copy.windup/=pace;copy.gap/=pace; }
            copy.travel*=scale;copy.back*=scale;copy.knock*=push;copy.near*=scale;copy.cast*=scale;copy.poolRadius*=scale;
            return copy;
        }

        // 갈래마다의 방향과 중심. 표시와 판정이 함께 쓴다.
        public Vector2 Heading(Vector2 aim,int index)=>
            shape==StrikeShape.Line && Spread>1?Turned(aim,(index-(Spread-1)*.5f)*fan):aim;
        public Vector2 Center(Vector2 origin,int index)=>
            shape==StrikeShape.Burst && index>0?origin+Turned(Vector2.up,(index-1)*360f/(Spread-1))*(range*1.9f):origin;
        internal static Vector2 Turned(Vector2 v,float degrees)
        {
            float r=degrees*Mathf.Deg2Rad,c=Mathf.Cos(r),s=Mathf.Sin(r);
            return new Vector2(v.x*c-v.y*s,v.x*s+v.y*c);
        }

        // 여러 갈래에 겹쳐 있어도 한 번만 맞는다.
        public bool Hits(Vector2 origin,Vector2 aim,Vector2 target)
        {
            if(Harmless) return false;
            for(int i=0;i<Spread;i++) if(Covers(Center(origin,i),Heading(aim,i),target)) return true;
            return false;
        }

        bool Covers(Vector2 origin,Vector2 aim,Vector2 target)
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
                    return shape!=StrikeShape.Arc || size>=360 || delta.sqrMagnitude<.0001f || Vector2.Angle(aim,delta)<=size*.5f;
            }
        }
    }
}
