using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    // 물의 파동: 공격 판정의 가장자리와 같은 자리에서 퍼지는 물결. 멀어질수록 옅어진다.
    public sealed class WaterWaveVisual : SkillParticleVisual
    {
        [Min(.01f)] public float width = .5f;
        [Tooltip("뒤따르는 물결의 간격(칸)"), Min(0)] public float gap = .7f;
        LineRenderer back;

        protected override void Awake()
        {
            base.Awake();
            back = Line("Trailing wave");
        }

        protected override void Draw(CommonSkillData data)
        {
            float t = data.radius > 0 ? Effect.Front/data.radius : 1;
            float fade = 1-.8f*t*t;
            // 중심에서는 고리의 두께가 반경보다 커지지 않게 한다.
            Ring(Edge,Effect.Front,Mathf.Min(width,Effect.Front),data.tint,fade);
            float behind = Mathf.Max(0,Effect.Front-gap);
            Ring(back,behind,Mathf.Min(width*.45f,behind),Color.Lerp(data.tint,Color.white,.55f),fade*.7f);
            for (int i=0;i<count;i++)
            {
                float a = Mathf.PI*2*(i+Scatter(i)*.7f)/count;
                float r = Mathf.Max(0,Effect.Front-.12f-.35f*Scatter(i,1));
                var color = Color.Lerp(data.tint,Color.white,.35f+.5f*Scatter(i,2));
                color.a = fade;
                Particle(i,new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r,.6f+.6f*Scatter(i,3),color,false);
            }
        }
    }
}
