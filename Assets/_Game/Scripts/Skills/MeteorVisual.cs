using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    // 메테오: 낙하 지점의 경고 원, 떨어지는 운석, 반경 끝까지 퍼지는 폭발
    public sealed class MeteorVisual : SkillParticleVisual
    {
        public Sprite rock;
        [Tooltip("착지하기 직전 운석이 보이는 시간(초)"), Min(.05f)] public float fall = .55f;
        public Vector2 from = new(3.5f,8);
        SpriteRenderer body;
        LineRenderer gauge;

        protected override void Awake()
        {
            base.Awake();
            body = Part("Meteor",rock,6);
            gauge = Line("Warning gauge");
        }

        protected override void Draw(CommonSkillData data)
        {
            float delay = Mathf.Max(.01f,data.impactDelay);
            bool landed = Effect.Landed;
            body.enabled = !landed && Effect.Age > delay-fall;
            if (!landed)
            {
                // 안쪽 원이 바깥 원에 닿는 순간 떨어진다.
                float t = Mathf.Clamp01(Effect.Age/delay);
                EdgeColor(data.tint,.65f+.35f*Mathf.PingPong(Effect.Age*6,1),.09f);
                Ring(gauge,data.radius*t,.06f,data.tint,.8f);
                float drop = Mathf.Clamp01((Effect.Age-(delay-fall))/fall);
                Vector2 at = from*(1-drop*drop);
                body.transform.localPosition = at;
                body.transform.localScale = Vector3.one*1.6f;
                for (int i=0;i<count;i++)
                {
                    // 운석 뒤로 늘어지는 불꼬리
                    float back = Scatter(i);
                    var color = Color.Lerp(Color.white,data.tint,back);
                    color.a = body.enabled && i < count/2 ? 1-back : 0;
                    Particle(i,at+from.normalized*(back*2.2f)+new Vector2(Scatter(i,1)-.5f,0)*.7f,1.5f-back,color);
                }
                return;
            }
            float life = Mathf.Max(.18f,data.duration);
            float spread = Mathf.Clamp01(Effect.SinceImpact/(life*.6f));
            float reach = 1-(1-spread)*(1-spread);
            float fade = 1-Mathf.Clamp01(Effect.SinceImpact/life);
            EdgeColor(data.tint,fade,.09f);
            Ring(gauge,data.radius*reach,.6f*fade+.05f,Color.Lerp(data.tint,Color.white,fade*.6f),fade);
            for (int i=0;i<count;i++)
            {
                float a = Mathf.PI*2*Scatter(i);
                var color = Color.Lerp(data.tint,Color.white,fade);
                color.a = fade;
                Particle(i,new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(data.radius-.35f)*reach*Mathf.Sqrt(Scatter(i,2)),1+fade,color);
            }
        }
    }
}
