using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    // 물폭탄: 날아가는 물 구체와, 부딪힌 자리에서 폭발 반경까지 퍼지는 물보라
    public sealed class WaterBombVisual : SkillParticleVisual
    {
        public Sprite orb;
        [Min(.1f)] public float orbSize = 1;
        SpriteRenderer body;
        LineRenderer front;

        protected override void Awake()
        {
            base.Awake();
            body = Part("Water orb",orb,2);
            front = Line("Blast wave");
        }

        protected override void Draw(CommonSkillData data)
        {
            body.enabled = !Effect.Landed;
            Edge.enabled = front.enabled = Effect.Landed;
            if (!Effect.Landed)
            {
                float swell = 1+.08f*Mathf.Sin(Effect.Age*22);
                body.transform.localScale = new Vector3(orbSize*swell,orbSize*(2-swell),1);
                for (int i=0;i<count;i++)
                {
                    if (i >= count/3) { Hide(i); continue; }
                    // 진행 방향이 오른쪽이므로 물방울은 왼쪽으로 흩어진다.
                    float back = Mathf.Repeat(Effect.Age*3+Scatter(i),1);
                    var color = Color.Lerp(Color.white,data.tint,back);
                    color.a = 1-back;
                    Particle(i,new Vector2(-.15f-.7f*back,(Scatter(i,1)-.5f)*.4f),.8f-.4f*back,color,false);
                }
                return;
            }
            float life = Mathf.Max(.18f,data.blastTime);
            float t = Mathf.Clamp01(Effect.SinceImpact/life), spread = Mathf.Clamp01(t/.6f);
            float reach = 1-(1-spread)*(1-spread), fade = 1-t;
            Ring(Edge,data.blastRadius,.07f,data.tint,fade);
            Ring(front,data.blastRadius*reach,Mathf.Min(.5f*fade+.05f,data.blastRadius*reach),Color.Lerp(data.tint,Color.white,.4f*fade),fade*.85f);
            for (int i=0;i<count;i++)
            {
                float a = Mathf.PI*2*(i+Scatter(i))/count;
                var color = Color.Lerp(data.tint,Color.white,.3f+.6f*Scatter(i,1));
                color.a = fade;
                float r = (data.blastRadius-.2f)*reach*Mathf.Sqrt(.15f+.85f*Scatter(i,2));
                Particle(i,new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r,.7f+.8f*fade,color,false);
            }
        }
    }
}
