using UnityEngine;
using UnityEngine.Serialization;

namespace DarkFantasy
{
    // 불과 물 스킬 연출의 공통 부분. 입자 스프라이트를 한 번만 만들어 두고 위치만 바꾼다. 판정은 SkillEffect가 처리한다.
    // 크기 보너스는 SkillEffect가 오브젝트 배율로 적용하므로 하위 연출은 데이터의 반경만 쓴다.
    [DefaultExecutionOrder(140), RequireComponent(typeof(SkillEffect), typeof(LineRenderer))]
    public abstract class SkillParticleVisual : MonoBehaviour
    {
        const int Segments = 48;
        [Tooltip("불꽃이나 물방울 그림"), FormerlySerializedAs("flame")] public Sprite particle;
        [Min(1)] public int count = 24;
        [FormerlySerializedAs("flameSize"), Min(.1f)] public float particleSize = 1;
        protected SkillEffect Effect { get; private set; }
        protected LineRenderer Edge { get; private set; }
        SpriteRenderer[] particles;

        protected virtual void Awake()
        {
            Effect = GetComponent<SkillEffect>();
            Edge = GetComponent<LineRenderer>();
            particles = new SpriteRenderer[count];
            for (int i=0;i<count;i++) particles[i] = Part("Particle",particle,1);
        }

        protected SpriteRenderer Part(string label,Sprite sprite,int order)
        {
            var part = new GameObject(label).AddComponent<SpriteRenderer>();
            part.transform.SetParent(transform,false);
            part.sprite = sprite;
            part.sharedMaterial = Edge.sharedMaterial;
            part.sortingLayerID = Edge.sortingLayerID;
            part.sortingOrder = Edge.sortingOrder+order;
            part.enabled = false;
            return part;
        }

        protected LineRenderer Line(string label)
        {
            var line = new GameObject(label).AddComponent<LineRenderer>();
            line.transform.SetParent(transform,false);
            line.useWorldSpace = false;
            line.sharedMaterial = Edge.sharedMaterial;
            line.sortingLayerID = Edge.sortingLayerID;
            line.sortingOrder = Edge.sortingOrder;
            return line;
        }

        // SkillEffect가 위치를 옮긴 뒤에 그린다.
        void LateUpdate()
        {
            if (Effect.Source != null) Draw(Effect.Source.Data);
        }

        protected abstract void Draw(Data.CommonSkillData data);

        // 입자마다 고정된 0~1 값. 매번 같은 모양이 반복되어 보이지 않게 흩어 놓는다.
        protected static float Scatter(int i,int kind=0) => Mathf.Repeat(Mathf.Sin((i+1)*12.9898f+kind*78.233f)*4375.8547f,1);

        protected void Hide(int i) => particles[i].enabled = false;

        // flicker가 참이면 흔들리는 불길처럼 세로 길이와 좌우를 바꾼다.
        protected void Particle(int i,Vector2 at,float size,Color color,bool flicker=true)
        {
            var part = particles[i];
            part.enabled = color.a > .01f && size > .01f;
            if (!part.enabled) return;
            part.transform.localPosition = at;
            float tall = flicker ? .85f+.3f*Mathf.PingPong(Effect.Age*5+Scatter(i)*2,1) : 1;
            part.transform.localScale = new Vector3(size,size*tall,1)*particleSize;
            part.flipX = flicker && Mathf.Repeat(Effect.Age*6+Scatter(i),1) > .5f;
            part.color = color;
        }

        protected void EdgeColor(Color color,float alpha,float width)
        {
            color.a *= alpha;
            Edge.startColor = Edge.endColor = color;
            Edge.widthMultiplier = width*transform.lossyScale.x;
        }

        // 선의 바깥 가장자리가 반경을 넘지 않게 두께의 절반만큼 안쪽에 원을 그린다.
        protected static void Ring(LineRenderer line,float radius,float width,Color color,float alpha)
        {
            radius = Mathf.Max(0,radius-width*.5f);
            color.a *= alpha;
            line.loop = true;
            line.positionCount = Segments;
            line.startColor = line.endColor = color;
            line.widthMultiplier = width*line.transform.lossyScale.x;
            for (int i=0;i<Segments;i++)
            {
                float a = Mathf.PI*2*i/Segments;
                line.SetPosition(i,new Vector3(Mathf.Cos(a),Mathf.Sin(a))*radius);
            }
        }
    }
}
