using System.Collections.Generic;
using System.Linq;
using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    // 층을 시작하기 전에 들르는 석조 방. 위쪽 벽의 문 하나가 테마 하나이며, 이 방에는 몬스터가 없다.
    public sealed class ThemeHall:MonoBehaviour
    {
        public sealed class Door
        {
            public DungeonThemeData Theme;
            public Vector2 Point;
            public string Monsters,MiniBoss,Boss;
            internal SpriteRenderer glow;
        }
        // 방의 크기(유닛). 바닥은 Bottom부터 Wall까지, 문이 있는 벽면은 Wall부터 Top까지다.
        const float Side=5.9f,Bottom=-2.6f,Wall=.5f,Top=3.7f,Gap=3.7f,Arch=1,Spring=2.1f;
        const float Reach=1.5f;
        // 카메라가 비추는 범위. PixelScreen의 화면 하나에 방 전체가 들어온다.
        internal static readonly Bounds View=new(new Vector3(0,(Bottom+Top)*.5f),new Vector3(12.3f,6.92f,1));
        const int Unit=26,Width=40,Height=18,Left=-20,Low=-10;

        readonly List<Object> assets=new();
        public IReadOnlyList<Door> Doors { get; private set; }
        public Vector2 Spawn=>(Vector2)transform.position+new Vector2(0,Bottom+.6f);
        Door lit;

        internal static ThemeHall Create(Transform parent,Vector2 position,Material material,LabyrinthRunState run,int floor,List<DungeonThemeData> themes)
        {
            var hall=new GameObject("Theme hall").AddComponent<ThemeHall>();
            hall.transform.SetParent(parent,false);
            hall.transform.position=position;
            // 문의 순서는 층마다 섞는다. 이어서 할 때도 같은 순서가 되도록 시드로 정한다.
            var rng=new System.Random(unchecked(run.Seed*31+floor*7919));
            var order=new List<DungeonThemeData>(themes);
            for(int i=order.Count-1;i>0;i--) { int k=rng.Next(i+1);(order[i],order[k])=(order[k],order[i]); }
            var doors=new List<Door>();
            for(int i=0;i<order.Count;i++)
            {
                var theme=order[i];
                string Names(RoomType type)=>string.Join(" / ",theme.Guardians(run.Data,run.Balance,floor,type).Select(x=>x.displayName));
                var residents=theme.monsters==null || theme.monsters.Length==0?run.Balance.monsters:theme.monsters;
                var kinds=residents.Where(x=>x).Select(x=>x.displayName).Distinct().ToArray();
                doors.Add(new Door
                {
                    Theme=theme, Point=position+new Vector2((i-(order.Count-1)*.5f)*Gap,Wall-.6f),
                    Monsters=string.Join(", ",kinds.Take(3))+(kinds.Length>3?$" 외 {kinds.Length-3}종":""),
                    MiniBoss=Names(RoomType.MiniBoss), Boss=Names(RoomType.Boss)
                });
            }
            hall.Doors=doors;
            hall.Build(material);
            return hall;
        }

        // 가까이 있는 문 가운데 가장 가까운 하나. 범위 밖이면 없다.
        public Door Near(Vector2 position)
        {
            Door best=null;
            float distance=Reach*Reach;
            foreach(var door in Doors)
            {
                float d=(door.Point-position).sqrMagnitude;
                if(d>distance) continue;
                best=door;
                distance=d;
            }
            return best;
        }

        internal void Light(Door door)
        {
            if(lit!=null && lit!=door) lit.glow.enabled=false;
            lit=door;
            if(door==null) return;
            door.glow.enabled=true;
            var c=Color.Lerp(door.Theme.doorColor,Color.white,.25f);
            c.a=.7f+.3f*Mathf.Sin(Time.unscaledTime*5);
            door.glow.color=c;
        }

        static float Hash(int x,int y) { unchecked { uint h=(uint)(x*374761393+y*668265263);h=(h^h>>13)*1274126177;return ((h^h>>16)&1023)/1023f; } }

        // 문의 안쪽은 음수, 바깥은 문까지의 거리
        static float ToArch(float dx,float v)=>v<Spring?Mathf.Abs(dx)-Arch:new Vector2(dx,v-Spring).magnitude-Arch;

        void Build(Material material)
        {
            float X(Door d)=>d.Point.x-transform.position.x;
            int w=Width*Unit,h=Height*Unit;
            var pixels=new Color[w*h];
            for(int y=0;y<h;y++) for(int x=0;x<w;x++)
            {
                float u=(x+.5f)/Unit+Left,v=(y+.5f)/Unit+Low;
                bool floor=Mathf.Abs(u)<Side && v>Bottom && v<Wall,face=Mathf.Abs(u)<Side && v>=Wall && v<Top;
                float grain=(Hash(x,y)-.5f)*.02f,value;
                if(floor)
                {
                    int row=y/36,shift=row%2*26,column=(x+shift)/52;
                    value=.17f+Hash(column,row)*.05f+grain;
                    if(y%36==0 || (x+shift)%52==0) value*=.5f;
                    else if(y%36==35) value+=.025f;
                    float edge=Mathf.Min(Mathf.Min(Side-Mathf.Abs(u),v-Bottom),(Wall-v)*.8f);
                    value*=Mathf.Lerp(.45f,1,Mathf.Clamp01(edge/.9f));
                }
                else if(face)
                {
                    int row=y/18,shift=row%2*18,column=(x+shift)/36;
                    value=.2f+Hash(column+91,row)*.07f+grain;
                    if(y%18==0 || (x+shift)%36==0) value*=.45f;
                    else if(y%18==17) value+=.04f;
                    value*=Mathf.Lerp(.75f,1.1f,(v-Wall)/(Top-Wall));
                    if(v-Wall<.15f) value*=.5f;
                }
                else
                {
                    // 벽 위쪽 면. 방에서 멀어질수록 어둠에 잠긴다.
                    float away=Mathf.Max(Mathf.Abs(u)-Side,Mathf.Max(Bottom-v,v-Top));
                    int row=y/28,shift=row%2*22,column=(x+shift)/44;
                    value=.13f+Hash(column+17,row+53)*.03f+grain;
                    if(y%28==0 || (x+shift)%44==0) value*=.6f;
                    if(away<.16f) value=.3f+grain;
                    value*=Mathf.Clamp01(1-away/3.2f);
                }
                var c=new Color(value,value*.96f,value*1.08f);
                foreach(var door in Doors)
                {
                    float dx=u-X(door),ring=v>=Wall && v<Top?ToArch(dx,v):99;
                    var tint=door.Theme.doorColor;
                    if(ring<0)
                    {
                        float depth=Mathf.Clamp01((v-Wall)/(Spring+Arch-Wall));
                        c=Color.Lerp(tint*.34f,new Color(.015f,.012f,.025f),depth*.75f)+tint*(Mathf.Clamp01(1+ring*4)*.12f);
                        if(v<Wall+.5f && y%5==0) c*=.6f;
                    }
                    else if(ring<.32f)
                    {
                        bool joint=v<Spring?y%16==0:Mathf.Repeat(Mathf.Atan2(v-Spring,dx)*6,1)<.12f;
                        c=Color.Lerp(new Color(.36f,.34f,.38f),tint,.45f)*(joint?.4f:ring<.07f || ring>.26f?.6f:.85f+grain*4);
                    }
                    else if(floor)
                    {
                        float spill=1-new Vector2(dx/1.7f,(Wall-v)/2.2f).magnitude;
                        if(spill>0) c+=tint*(Mathf.Floor(spill*6)/6*.2f);
                    }
                }
                c.a=1;
                pixels[y*w+x]=c;
            }
            Torches(pixels,w);
            Show("Stone hall",Paint(pixels,w,h,new Vector2(-(float)Left/Width,-(float)Low/Height)),Vector2.zero,-10,material);

            int gw=3*Unit,gh=Mathf.CeilToInt((Top-Wall)*Unit);
            var rim=new Color[gw*gh];
            for(int y=0;y<gh;y++) for(int x=0;x<gw;x++)
            {
                float ring=ToArch((x+.5f)/Unit-1.5f,Wall+(y+.5f)/Unit);
                rim[y*gw+x]=new Color(1,1,1,ring<0?0:ring<.12f?.9f:Mathf.Clamp01(1-(ring-.12f)/.38f)*.45f);
            }
            var glow=Paint(rim,gw,gh,new Vector2(.5f,0));
            foreach(var door in Doors)
            {
                var symbol=door.Theme.Symbol;
                if(symbol)
                {
                    var mark=Show("Symbol",symbol,new Vector2(X(door),1.75f),-8,material);
                    var size=symbol.bounds.size;
                    float scale=1.35f/Mathf.Max(.01f,Mathf.Max(size.x,size.y));
                    mark.transform.localScale=new Vector3(scale,scale,1);
                    mark.transform.localPosition-=symbol.bounds.center*scale;
                }
                door.glow=Show("Glow",glow,new Vector2(X(door),Wall),-7,material);
                door.glow.enabled=false;
            }
            var walls=new GameObject("Hall walls");
            walls.transform.SetParent(transform,false);
            walls.AddComponent<Rigidbody2D>().bodyType=RigidbodyType2D.Static;
            void Block(float x,float y,float width,float height)
            {
                var box=walls.AddComponent<BoxCollider2D>();
                box.offset=new Vector2(x,y);
                box.size=new Vector2(width,height);
            }
            Block(0,Wall+2,Side*2+8,4);
            Block(0,Bottom-2,Side*2+8,4);
            Block(-Side-2,0,4,16);
            Block(Side+2,0,4,16);
        }

        // 문 사이와 양쪽 끝의 벽에 횃불을 건다.
        void Torches(Color[] pixels,int stride)
        {
            for(int i=0;i<=Doors.Count;i++)
            {
                float at=(i-Doors.Count*.5f)*Gap;
                int cx=Mathf.RoundToInt((at-Left)*Unit),cy=Mathf.RoundToInt((2.2f-Low)*Unit);
                for(int y=-60;y<=60;y++) for(int x=-60;x<=60;x++)
                {
                    float fade=1-new Vector2(x,y).magnitude/60;
                    if(fade>0) pixels[(cy+y)*stride+cx+x]+=new Color(1,.52f,.2f)*(Mathf.Floor(fade*5)/5*.13f);
                }
                for(int y=-13;y<=12;y++) for(int x=-4;x<=4;x++)
                {
                    int k=(cy+y)*stride+cx+x;
                    if(y<0) { if(Mathf.Abs(x)<=(y>-5?4:1)) pixels[k]=new Color(.2f,.15f,.12f); }
                    else if(Mathf.Abs(x)<=4-y/3) pixels[k]=y<5 && Mathf.Abs(x)<3?new Color(1,.86f,.45f):new Color(.95f,.45f,.14f);
                }
            }
        }

        Sprite Paint(Color[] pixels,int width,int height,Vector2 pivot)
        {
            var texture=new Texture2D(width,height,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            texture.SetPixels(pixels);
            texture.Apply(false,true);
            var sprite=Sprite.Create(texture,new Rect(0,0,width,height),pivot,Unit,0,SpriteMeshType.FullRect);
            assets.Add(sprite);
            assets.Add(texture);
            return sprite;
        }

        SpriteRenderer Show(string label,Sprite sprite,Vector2 local,int order,Material material)
        {
            var view=new GameObject(label).AddComponent<SpriteRenderer>();
            view.transform.SetParent(transform,false);
            view.transform.localPosition=local;
            view.sprite=sprite;
            view.sharedMaterial=material;
            view.sortingOrder=order;
            return view;
        }

        void OnDestroy() { foreach(var asset in assets) if(asset) Destroy(asset); }
    }
}
