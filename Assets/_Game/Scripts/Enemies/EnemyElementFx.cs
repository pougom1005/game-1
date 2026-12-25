using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    public static class ElementColors
    {
        public static Color Of(ElementTag element)=>element switch
        {
            ElementTag.Fire=>new(1,.52f,.14f), ElementTag.Water=>new(.3f,.62f,1), ElementTag.Ice=>new(.68f,.93f,1),
            ElementTag.Lightning=>new(1,.93f,.35f), ElementTag.Wind=>new(.68f,1,.82f), ElementTag.Earth=>new(.78f,.58f,.34f),
            ElementTag.Nature=>new(.62f,.9f,.25f), ElementTag.Light=>new(1,.96f,.7f), ElementTag.Darkness=>new(.62f,.32f,.95f),
            _=>Color.white
        };
    }

    // 속성 변이 몬스터의 몸 주위 입자, 타격 지점에 튀는 속성 파편, 연쇄 번개의 줄기.
    // 판정에는 관여하지 않는다. 위험 범위는 빨간 예고가 알려 준다.
    [DefaultExecutionOrder(45),RequireComponent(typeof(EnemyAI),typeof(EnemyController))]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class EnemyElementFx : MonoBehaviour
    {
        const int Motes=5,Shards=14;
        const float BurstSeconds=.4f,BoltSeconds=.28f,BoltStep=.045f;
        static Sprite dot;
        struct Shard { public Vector2 at,way; }
        EnemyController owner;
        EnemyAI ai;
        SpriteRenderer body;
        readonly SpriteRenderer[] motes=new SpriteRenderer[Motes],shards=new SpriteRenderer[Shards];
        readonly Shard[] flight=new Shard[Shards];
        // 하얀 심지와 그 둘레의 넓은 빛
        LineRenderer bolt,shine;
        Vector2 boltFrom,boltEnd;
        float forkAt;
        float burstAt=-10,boltAt=-10;
        public bool Shown => motes[0] && motes[0].enabled;
        public bool Bursting => Time.time<burstAt+BurstSeconds;
        public bool Bolting => bolt && bolt.enabled;

        void Awake()
        {
            owner=GetComponent<EnemyController>();
            ai=GetComponent<EnemyAI>();
            body=GetComponentInChildren<SpriteRenderer>();
            if(!dot)
            {
                var texture=new Texture2D(2,2,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,hideFlags=HideFlags.HideAndDontSave};
                texture.SetPixels(new[]{Color.white,Color.white,Color.white,Color.white});
                texture.Apply(false,true);
                dot=Sprite.Create(texture,new Rect(0,0,2,2),Vector2.one*.5f,16,0,SpriteMeshType.FullRect);
                dot.hideFlags=HideFlags.HideAndDontSave;
            }
            for(int i=0;i<Motes;i++) motes[i]=Part("Element mote");
            for(int i=0;i<Shards;i++) shards[i]=Part("Element shard");
            ai.Landed+=Land;
        }

        SpriteRenderer Part(string title)
        {
            var part=new GameObject(title).AddComponent<SpriteRenderer>();
            part.transform.SetParent(transform,false);
            part.sharedMaterial=EnemySparks.Glow;
            part.sortingLayerID=body.sortingLayerID;
            part.sortingOrder=5;
            part.sprite=dot;
            part.enabled=false;
            return part;
        }

        void Land(EnemyStrike strike)
        {
            if(strike.Harmless) return;
            burstAt=Time.time;
            for(int i=0;i<Shards;i++)
            {
                int branch=i%strike.Spread;
                Vector2 way=EnemyStrike.Turned(Vector2.up,i*360f/Shards+Random.Range(-12f,12f));
                var center=strike.Center(ai.Origin,branch);
                if(strike.shape==StrikeShape.Line) center+=strike.Heading(ai.Aim,branch)*(strike.range*(.25f+.75f*i/Shards));
                else if(strike.shape==StrikeShape.Arc) center+=ai.Aim*(strike.range*.6f);
                flight[i]=new Shard{at=center,way=way*(strike.shape==StrikeShape.Line?.5f:Mathf.Min(1.4f,strike.range*.7f))};
            }
            if(!strike.bolt) return;
            if(!bolt)
            {
                var color=ElementColors.Of(owner.Data.Element);
                shine=Line("Element bolt glow",6,.42f,new Color(color.r,color.g,color.b,.45f));
                bolt=Line("Element bolt",7,.1f,Color.Lerp(color,Color.white,.75f));
            }
            boltAt=Time.time;
            // 앞선 타격 지점에서 다음 지점으로 이어 연쇄처럼 보이게 한다.
            boltFrom=ai.Blow>0?boltEnd:(Vector2)transform.position;
            boltEnd=strike.Placed?ai.Origin:ai.Origin+ai.Aim*strike.range;
            Fork();
            bolt.enabled=shine.enabled=true;
        }

        LineRenderer Line(string title,int order,float width,Color color)
        {
            var line=new GameObject(title).AddComponent<LineRenderer>();
            line.transform.SetParent(transform,false);
            line.sharedMaterial=EnemySparks.Glow;
            line.sortingLayerID=body.sortingLayerID;
            line.sortingOrder=order;
            line.useWorldSpace=true;
            line.widthMultiplier=width;
            line.startColor=line.endColor=color;
            return line;
        }

        // 번개가 사라질 때까지 줄기를 여러 번 새로 꺾어 지직거리게 한다.
        void Fork()
        {
            forkAt=Time.time;
            int n=Mathf.Clamp(Mathf.CeilToInt((boltEnd-boltFrom).magnitude*2.5f),3,24);
            bolt.positionCount=shine.positionCount=n+1;
            var side=Vector2.Perpendicular((boltEnd-boltFrom).normalized);
            for(int i=0;i<=n;i++)
            {
                var p=Vector2.Lerp(boltFrom,boltEnd,i/(float)n)+(i==0 || i==n?Vector2.zero:side*Random.Range(-.28f,.28f));
                var at=new Vector3(Mathf.Round(p.x*16)/16,Mathf.Round(p.y*16)/16);
                bolt.SetPosition(i,at);
                shine.SetPosition(i,at);
            }
        }

        void LateUpdate()
        {
            var element=owner.Data.Element;
            bool alive=ai.State!=EnemyState.Dead && !owner.Summoning && element!=ElementTag.NonElemental;
            var color=ElementColors.Of(element);
            float scale=owner.VisualScale;
            for(int i=0;i<Motes;i++)
            {
                motes[i].enabled=alive;
                if(!alive) continue;
                float seed=i/(float)Motes,t=Mathf.Repeat(Time.time*.6f+seed,1),x=Mathf.Sin(i*2.4f+Mathf.Floor(Time.time*.6f+seed)*1.9f)*.55f;
                var at=element switch
                {
                    // 떨어지는 물방울, 독, 냉기, 돌가루
                    ElementTag.Water or ElementTag.Nature or ElementTag.Ice or ElementTag.Earth=>new Vector2(x,.35f-t*.9f),
                    // 제자리에서 번쩍이는 전기
                    ElementTag.Lightning=>new Vector2(Mathf.Sin(Mathf.Floor(Time.time*9+i)*5.1f+i)*.65f,Mathf.Cos(Mathf.Floor(Time.time*9+i)*3.7f)*.5f),
                    // 몸을 감싸고 도는 바람, 빛, 어둠
                    ElementTag.Wind or ElementTag.Light or ElementTag.Darkness=>new Vector2(Mathf.Cos((Time.time*.45f+seed)*Mathf.PI*2)*.72f,Mathf.Sin((Time.time*.45f+seed)*Mathf.PI*2)*.42f),
                    _=>new Vector2(x*(1-t*.5f),-.3f+t*1.1f)
                };
                motes[i].transform.localPosition=new Vector3(Mathf.Round(at.x*16)/16,Mathf.Round(at.y*16)/16)*scale;
                motes[i].transform.localScale=Vector3.one*scale;
                var c=color;
                c.a=element is ElementTag.Wind or ElementTag.Light or ElementTag.Darkness?.8f:1-t*t;
                motes[i].color=c;
            }
            float b=(Time.time-burstAt)/BurstSeconds;
            for(int i=0;i<Shards;i++)
            {
                shards[i].enabled=b<1;
                if(b>=1) continue;
                shards[i].transform.position=flight[i].at+flight[i].way*(1-(1-b)*(1-b));
                shards[i].transform.localScale=Vector3.one*(b<.5f?.75f:.5f);
                var c=color;
                c.a=1-b*b;
                shards[i].color=c;
            }
            if(!bolt) return;
            bolt.enabled=shine.enabled=Time.time<boltAt+BoltSeconds;
            if(!bolt.enabled) return;
            if(Time.time>=forkAt+BoltStep) Fork();
            float left=1-(Time.time-boltAt)/BoltSeconds;
            bolt.widthMultiplier=.1f*left+.03f;
            shine.widthMultiplier=.42f*left;
        }

        void OnDestroy() => ai.Landed-=Land;
    }
}
