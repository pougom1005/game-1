using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    // 화염 브래스: 시전자 앞에서 부채꼴 끝까지 뿜어져 나가는 불꽃
    public sealed class FireBreathVisual : SkillParticleVisual
    {
        [Tooltip("불꽃 하나가 사거리 끝까지 가는 시간(초)"), Min(.05f)] public float travel = .5f;
        [Min(.01f)] public float fade = .2f;

        protected override void Draw(CommonSkillData data)
        {
            float alpha = Mathf.Clamp01(Mathf.Min(Effect.Age,Effect.Left)/fade);
            EdgeColor(data.tint,alpha*.5f,.05f);
            Vector2 forward = Effect.Direction;
            for (int i=0;i<count;i++)
            {
                float run = Effect.Age/travel-Scatter(i);
                // 첫 불꽃이 차례대로 나온다. 한 번 끝까지 간 불꽃은 다른 각도로 다시 나온다.
                if (run < 0) { Particle(i,Vector2.zero,0,Color.clear); continue; }
                int lap = Mathf.FloorToInt(run);
                float t = run-lap;
                float angle = data.angle*(Scatter(i+lap%64*count,2)-.5f)*.92f;
                Vector2 at = (Vector2)(Quaternion.Euler(0,0,angle)*forward)*Mathf.Lerp(.35f,data.radius-.2f,t);
                var color = Color.Lerp(Color.white,data.tint,t);
                color.a = alpha*Mathf.Clamp01((1-t)*3);
                Particle(i,at,Mathf.Lerp(.45f,1.35f,t),color);
            }
        }
    }
}
