using UnityEngine;

namespace DarkFantasy
{
    // 폭발 순간의 판정과 별개로, 중심에서 실제 공격 반경까지 퍼지는 고리를 그린다.
    // 크기 보너스는 SkillEffect가 오브젝트 배율로 적용하므로 여기서는 데이터의 반경만 쓴다.
    [RequireComponent(typeof(SkillEffect), typeof(LineRenderer))]
    public sealed class SkillBurstVisual : MonoBehaviour
    {
        const int Segments = 64;
        [Tooltip("반경 끝까지 퍼지는 시간(초). Skill Data의 Duration보다 길면 Duration에 맞춘다."), Min(.05f)] public float spread = .3f;
        [Min(.01f)] public float width = .45f;
        [Tooltip("뒤따르는 고리의 간격. 반경에 대한 비율이다."), Range(0,.9f)] public float gap = .3f;
        SkillEffect effect;
        LineRenderer front, back;

        void Start()
        {
            effect = GetComponent<SkillEffect>();
            front = GetComponent<LineRenderer>();
            var child = new GameObject("Trailing ring");
            child.transform.SetParent(transform,false);
            back = child.AddComponent<LineRenderer>();
            back.sharedMaterial = front.sharedMaterial;
            back.sortingLayerID = front.sortingLayerID;
            back.sortingOrder = front.sortingOrder-1;
            foreach (var ring in new[]{front,back})
            {
                ring.useWorldSpace = false;
                ring.loop = true;
                ring.positionCount = Segments;
            }
            Draw();
        }

        void LateUpdate() => Draw();

        void Draw()
        {
            var data = effect.Source.Data;
            float life = Mathf.Max(.18f,data.duration);
            float t = Mathf.Clamp01(effect.Age/Mathf.Min(spread,life));
            float reach = 1-(1-t)*(1-t);
            float fade = 1-Mathf.Clamp01(effect.Age/life);
            Ring(front,data.radius*reach,width*(.35f+.65f*fade),data.tint,fade);
            Ring(back,data.radius*Mathf.Max(0,reach-gap),width*.6f*fade,Color.Lerp(data.tint,Color.white,.5f),fade*.6f);
        }

        static void Ring(LineRenderer ring,float radius,float thick,Color color,float alpha)
        {
            // 선의 바깥 가장자리가 공격 반경과 일치하게 두께의 절반만큼 안쪽에 그린다.
            float middle = Mathf.Max(0,radius-thick*.5f);
            // 이펙트를 다시 쓸 때 SkillEffect가 점 개수를 바꾸므로 매번 맞춘다.
            ring.positionCount = Segments;
            ring.widthMultiplier = thick*ring.transform.lossyScale.x;
            color.a *= alpha;
            ring.startColor = ring.endColor = color;
            for (int i=0;i<Segments;i++)
            {
                float a = Mathf.PI*2*i/Segments;
                ring.SetPosition(i,new Vector3(Mathf.Cos(a),Mathf.Sin(a))*middle);
            }
        }
    }
}
