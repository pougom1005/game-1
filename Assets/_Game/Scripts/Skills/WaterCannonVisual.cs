using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    // 물대포: 판정과 같은 길이와 폭으로 뻗는 물줄기. 맞은 적마다 물보라가 튄다.
    public sealed class WaterCannonVisual : SkillParticleVisual
    {
        const int Points = 12, PerSplash = 5;
        [Tooltip("물방울이 줄기 끝까지 가는 시간(초)"), Min(.05f)] public float travel = .35f;
        [Min(.01f)] public float fade = .12f;
        [Tooltip("물보라가 보이는 시간(초)"), Min(.05f)] public float splash = .25f;
        [Tooltip("물줄기의 진하기. 높이면 뒤의 적이 가려진다."), Range(0,1)] public float opacity = .38f;
        LineRenderer core;

        protected override void Awake()
        {
            base.Awake();
            core = Line("Core");
            foreach (var line in new[]{Edge,core})
            {
                line.useWorldSpace = false;
                line.loop = false;
                line.positionCount = Points;
                line.numCapVertices = 0;
            }
        }

        protected override void Draw(CommonSkillData data)
        {
            float alpha = Mathf.Clamp01(Mathf.Min(Effect.Age,Effect.Left)/fade);
            // 처음에는 줄기가 앞으로 뻗어 나간다.
            float reach = data.radius*Mathf.Clamp01(Effect.Age/fade);
            Vector2 forward = Effect.Direction, side = Vector2.Perpendicular(forward);
            Stream(Edge,forward,side,reach,0,data.beamWidth,data.tint,alpha*opacity);
            Stream(core,forward,side,reach,data.beamWidth*.08f,data.beamWidth*.42f,Color.Lerp(data.tint,Color.white,.65f),alpha*opacity);

            float since = Effect.Age < data.tickInterval ? splash : Mathf.Repeat(Effect.Age,data.tickInterval);
            int wet = since < splash ? Mathf.Min(count/2,Effect.HitPoints.Count*PerSplash) : 0;
            for (int i=0;i<count;i++)
            {
                if (i < wet)
                {
                    Vector2 center = transform.InverseTransformPoint(Effect.HitPoints[i/PerSplash]);
                    float t = since/splash, a = Mathf.PI*2*(i%PerSplash+Scatter(i))/PerSplash;
                    var drop = Color.white;
                    drop.a = 1-t;
                    Particle(i,center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(.15f+.6f*t),1.1f-.5f*t,drop,false);
                    continue;
                }
                float run = Mathf.Repeat(Effect.Age/travel+Scatter(i),1);
                var color = Color.Lerp(data.tint,Color.white,.3f+.6f*Scatter(i,1));
                color.a = alpha*Mathf.Clamp01((1-run)*4);
                Particle(i,forward*(reach*run)+side*(data.beamWidth*.42f*(Scatter(i,2)*2-1)),.5f+.4f*Scatter(i,3),color,false);
            }
        }

        void Stream(LineRenderer line,Vector2 forward,Vector2 side,float reach,float sway,float width,Color color,float alpha)
        {
            color.a *= alpha;
            line.startColor = line.endColor = color;
            line.widthMultiplier = width*transform.lossyScale.x;
            for (int i=0;i<Points;i++)
            {
                float t = i/(Points-1f);
                line.SetPosition(i,forward*(reach*t)+side*(sway*Mathf.Sin(t*14-Effect.Age*30)));
            }
        }
    }
}
