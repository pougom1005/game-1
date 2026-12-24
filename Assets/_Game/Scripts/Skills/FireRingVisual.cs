using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    // 화염고리: 공격 반경을 따라 도는 불꽃. 타격하는 순간 잠깐 밝아진다.
    public sealed class FireRingVisual : SkillParticleVisual
    {
        [Tooltip("1초에 도는 각도")] public float turn = 55;
        [Min(.01f)] public float fade = .3f;

        protected override void Draw(CommonSkillData data)
        {
            float alpha = Mathf.Clamp01(Mathf.Min(Effect.Age,Effect.Left)/fade);
            float sinceTick = Effect.Age < data.tickInterval ? 1 : Mathf.Repeat(Effect.Age,data.tickInterval);
            float flash = Mathf.Clamp01(1-sinceTick/.25f);
            EdgeColor(Color.Lerp(data.tint,Color.white,flash*.5f),alpha*(.45f+.55f*flash),.06f+.08f*flash);
            for (int i=0;i<count;i++)
            {
                float a = (360f*i/count+turn*Effect.Age)*Mathf.Deg2Rad;
                // 불꽃의 바깥쪽이 공격 반경을 넘지 않게 안쪽에 둔다.
                float r = data.radius-.25f-.2f*Scatter(i);
                var color = Color.Lerp(data.tint,Color.white,.55f+.45f*flash);
                color.a = alpha;
                Particle(i,new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r,.8f+.35f*Scatter(i,1)+.2f*flash,color);
            }
        }
    }
}
