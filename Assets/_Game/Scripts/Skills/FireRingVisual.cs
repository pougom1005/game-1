using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    // 화염고리: 공격 반경을 따라 도는 불꽃. 타격할 때마다 번쩍이지 않고 천천히 일렁인다.
    public sealed class FireRingVisual : SkillParticleVisual
    {
        [Tooltip("1초에 도는 각도")] public float turn = 55;
        [Min(.01f)] public float fade = .3f;

        protected override void Draw(CommonSkillData data)
        {
            float alpha = Mathf.Clamp01(Mathf.Min(Effect.Age,Effect.Left)/fade);
            float swell = .5f+.5f*Mathf.Sin(Effect.Age*2.5f);
            EdgeColor(data.tint,alpha*(.5f+.15f*swell),.07f+.03f*swell);
            for (int i=0;i<count;i++)
            {
                float a = (360f*i/count+turn*Effect.Age)*Mathf.Deg2Rad;
                // 불꽃의 바깥쪽이 공격 반경을 넘지 않게 안쪽에 둔다.
                float r = data.radius-.25f-.2f*Scatter(i);
                var color = Color.Lerp(data.tint,Color.white,.4f);
                color.a = alpha;
                Particle(i,new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r,.85f+.35f*Scatter(i,1)+.1f*swell,color);
            }
        }
    }
}
