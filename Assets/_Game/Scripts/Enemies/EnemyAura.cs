using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    // 정예의 발밑 문양과 피어오르는 불티. 광폭화한 몬스터에는 붉은 몸 색과 불티를 더한다.
    // 공격 예고와 헷갈리지 않도록 문양은 몸보다 작고 빨간색을 쓰지 않는다.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class EnemyAura : MonoBehaviour
    {
        static readonly Color fury=new(1,.55f,.15f,1), flush=new(1,.62f,.5f);
        const int Sparks=6;
        static Sprite ringSprite,dotSprite;
        EnemyController owner;
        EnemyAI ai;
        SpriteRenderer ring;
        readonly SpriteRenderer[] sparks=new SpriteRenderer[Sparks];
        bool raged;
        // 보스의 상태 변화처럼 데이터에 없는 기운의 색. 알파가 0이면 쓰지 않는다.
        internal Color Extra;
        public bool Shown => ring && ring.enabled || sparks[0] && sparks[0].enabled;

        void Awake()
        {
            owner=GetComponent<EnemyController>();
            ai=GetComponent<EnemyAI>();
        }

        SpriteRenderer Part(string title,Sprite sprite,int order)
        {
            var body=GetComponentInChildren<SpriteRenderer>();
            var part=new GameObject(title).AddComponent<SpriteRenderer>();
            part.transform.SetParent(transform,false);
            part.sharedMaterial=body.sharedMaterial;
            part.sortingLayerID=body.sortingLayerID;
            part.sortingOrder=order;
            part.sprite=sprite;
            return part;
        }

        void LateUpdate()
        {
            var data=owner.Data;
            if (!data) return;
            bool elite=data.aura.a>0,alive=ai.State!=EnemyState.Dead && !owner.Summoning;
            if (ai.Raged && !raged)
            {
                raged=true;
                if (TryGetComponent<CombatFeedback>(out var feedback)) feedback.BaseTint*=flush;
            }
            bool glow=alive && (elite || raged || Extra.a>0);
            if (glow && !sparks[0])
            {
                if (!ringSprite) Draw();
                ring=Part("Aura ring",ringSprite,3);
                for (int i=0;i<Sparks;i++) sparks[i]=Part("Aura spark",dotSprite,5);
            }
            if (!sparks[0]) return;
            ring.enabled=glow && elite;
            float scale=owner.VisualScale,feet=data.sprite?data.sprite.bounds.min.y*scale:-.6f*scale;
            float pulse=.5f+.5f*Mathf.Sin(Time.time*4);
            var color=data.aura;
            color.a=Mathf.Lerp(.55f,.95f,pulse);
            ring.color=color;
            ring.transform.localPosition=new Vector3(0,feet+.1f*scale);
            ring.transform.localScale=Vector3.one*scale;
            for (int i=0;i<Sparks;i++)
            {
                sparks[i].enabled=glow;
                if (!glow) continue;
                float t=Mathf.Repeat(Time.time*(raged?1.3f:.7f)+i/(float)Sparks,1);
                float x=Mathf.Sin(i*2.4f+Mathf.Floor(Time.time*.7f+i/(float)Sparks)*1.7f)*.55f;
                sparks[i].transform.localPosition=new Vector3(Mathf.Round(x*16)/16,Mathf.Round(t*20)/16)*scale+new Vector3(0,feet);
                sparks[i].transform.localScale=Vector3.one*scale;
                var spark=Extra.a>0?Extra:raged?fury:data.aura;
                spark.a=1-t;
                sparks[i].color=spark;
            }
        }

        // 16픽셀 격자에 맞춘 납작한 문양과 점
        static void Draw()
        {
            ringSprite=Pixels(26,12,(x,y)=>
            {
                float dx=(x-12.5f)/13,dy=(y-5.5f)/6,r=dx*dx+dy*dy;
                return r>1?0:r>.72f?((x+y)%5==0?.5f:1):r>.5f?0:r>.4f?.6f:.12f;
            });
            dotSprite=Pixels(2,2,(_,_)=>1);
        }

        static Sprite Pixels(int w,int h,System.Func<int,int,float> alpha)
        {
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
            for (int y=0;y<h;y++) for (int x=0;x<w;x++) texture.SetPixel(x,y,new Color(1,1,1,alpha(x,y)));
            texture.Apply(false,true);
            var sprite=Sprite.Create(texture,new Rect(0,0,w,h),Vector2.one*.5f,16,0,SpriteMeshType.FullRect);
            sprite.hideFlags=HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
