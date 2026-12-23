using UnityEngine;

namespace DarkFantasy
{
    // 무기 고유 스킬의 참격 파동. 판정은 SkillEffect가 처리하고 이 컴포넌트는 초승달 모양만 그린다.
    [RequireComponent(typeof(SkillEffect), typeof(LineRenderer))]
    public sealed class SlashWave : MonoBehaviour
    {
        const int Segments = 28;
        public Color core = new(1,.95f,.78f), edge = new(.95f,.32f,.1f), ember = new(.35f,.05f,.1f);
        [Range(.2f,1)] public float startRadius = .45f;
        [Range(.1f,.9f)] public float thickness = .42f;
        SkillEffect effect;
        // 바깥부터 어두운 불씨, 붉은 날, 밝은 중심 순서로 겹친다.
        readonly LineRenderer[] bands = new LineRenderer[3];
        float age;

        void Start()
        {
            effect = GetComponent<SkillEffect>();
            var source = GetComponent<LineRenderer>();
            // 양끝이 뾰족한 초승달
            var taper = new AnimationCurve();
            for (int i=0;i<=8;i++) taper.AddKey(i/8f,Mathf.Sin(Mathf.PI*i/8f));
            for (int i=0;i<bands.Length;i++)
            {
                var line = i==0 ? source : new GameObject("Band").AddComponent<LineRenderer>();
                if (i>0)
                {
                    line.transform.SetParent(transform,false);
                    line.sharedMaterial = source.sharedMaterial;
                    line.sortingLayerID = source.sortingLayerID;
                    line.sortingOrder = source.sortingOrder+i;
                }
                line.useWorldSpace = false;
                line.widthCurve = taper;
                line.positionCount = Segments+1;
                bands[i] = line;
            }
            Shape();
        }

        void Update()
        {
            age += Time.deltaTime;
            Shape();
        }

        void Shape()
        {
            var data = effect.Source.Data;
            float t = Mathf.Clamp01(age/Mathf.Max(.18f,data.duration));
            // 빠르게 퍼진 뒤 최대 사거리에서 얇아지며 사라진다.
            float grow = 1-(1-t)*(1-t);
            float outer = data.radius*Mathf.Lerp(startRadius,1,grow);
            float alpha = t<.55f ? 1 : 1-(t-.55f)/.45f;
            float half = data.angle*.5f*Mathf.Lerp(.75f,1,grow);
            float middle = Mathf.Atan2(effect.Direction.y,effect.Direction.x)*Mathf.Rad2Deg;
            float body = thickness*outer*(1-.55f*t);
            for (int n=0;n<bands.Length;n++)
            {
                float width = body*(n switch { 0=>1f, 1=>.62f, _=>.26f });
                float inset = n==2 ? body*.1f : 0;
                var color = n switch { 0=>ember, 1=>edge, _=>core };
                color.a = alpha*(n==0 ? .7f : 1);
                bands[n].startColor = bands[n].endColor = color;
                bands[n].widthMultiplier = width*transform.lossyScale.x;
                for (int i=0;i<=Segments;i++)
                {
                    float u = i/(float)Segments;
                    float angle = (middle+(u*2-1)*half)*Mathf.Deg2Rad;
                    float radius = outer-inset-width*.5f*Mathf.Sin(Mathf.PI*u);
                    bands[n].SetPosition(i,new Vector3(Mathf.Cos(angle),Mathf.Sin(angle))*radius);
                }
            }
        }
    }
}
