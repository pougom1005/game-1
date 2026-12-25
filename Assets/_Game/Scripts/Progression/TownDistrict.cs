using UnityEngine;
using System.Collections.Generic;

namespace DarkFantasy
{
    public sealed partial class TownController
    {
        [Header("마을 확장")]
        [Tooltip("마을의 넓이. 1이면 원화의 배치를 그대로 쓰고, 2 이상이면 건물 사이를 그만큼 벌려 다시 배치한다."),Range(1,3)] public float districtScale=1;
        [Tooltip("원화 대비 중앙 광장의 가로·세로 배율"),Range(2,2.6f)] public float squareScale=2.5f;
        [Tooltip("광장과 시설을 잇는 큰길의 폭(유닛)"),Range(3,6)] public float roadWidth=4.4f;
        [Tooltip("외곽을 도는 길의 폭(유닛)"),Range(2,5)] public float laneWidth=2.8f;
        readonly List<Object> paving=new();
        Vector2 districtSize;

        // 원화에서 잘라 낸 소품 하나와 그 충돌 상자.
        sealed class Piece
        {
            public string label;
            public Transform art,block;
            public Vector2 extent,foot;
            public void Shift(Vector2 d) { art.position+=(Vector3)d;if(block) block.position+=(Vector3)d; }
            public Rect Area=>new((Vector2)art.position-extent/2,extent);
            // 바닥에 닿는 부분
            public Rect Base
            {
                get
                {
                    Vector2 size=block?foot:new Vector2(extent.x,.6f);
                    Vector2 center=block?block.position:art.position+Vector3.down*(extent.y-.6f)/2;
                    return new Rect(center-size/2,size);
                }
            }
        }

        readonly struct Path
        {
            public readonly Vector2 a,b;
            public readonly float half;
            public Path(Vector2 a,Vector2 b,float half) { this.a=a;this.b=b;this.half=half; }
            public Vector2 Nearest(Vector2 p)
            {
                var d=b-a;
                return d.sqrMagnitude<.0001f?a:a+d*Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude);
            }
        }

        static void Road(List<Path> roads,float width,params Vector2[] p)
        {
            // 꺾인 점을 곡선으로 이어 자연스러운 길을 만든다.
            Vector2 At(int i)=>p[Mathf.Clamp(i,0,p.Length-1)];
            var last=p[0];
            for(int i=0;i<p.Length-1;i++) for(int k=1;k<=8;k++)
            {
                float t=k/8f;
                Vector2 a=At(i-1),b=At(i),c=At(i+1),d=At(i+2);
                var next=.5f*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t*t*t);
                roads.Add(new Path(last,next,width/2));
                last=next;
            }
        }

        // 원화의 몇 픽셀을 1유닛으로 볼지 정한다. 건물과 전사의 크기 비율이 이 값으로 정해진다.
        public const float PaintDensity=40;

        // 화면 해상도와 관계없이 마을 전체를 같은 유닛 크기로 맞춘다.
        void FitDistrict(float ppu)
        {
            float k=ppu/PaintDensity;
            Vector3 center=district.transform.position;
            var points=new List<Transform>{startPoint,returnPoint};
            foreach(var f in facilities) if(f.onMap) points.Add(f.transform);
            district.transform.localScale*=k;
            foreach(var p in points)
                if(p && !p.IsChildOf(district.transform)) p.position=center+(p.position-center)*k;
            districtSize=district.sprite.rect.size/PaintDensity;
            foreach(var o in district.GetComponentsInChildren<TownOccluder>())
                o.GetComponent<SpriteRenderer>().sortingOrder=Depth(o.transform.position.y-(o.region.height/2+o.foot)/PaintDensity);
            Physics2D.SyncTransforms();
        }

        // 원화의 건물과 소품은 원래 해상도 그대로 옮기고 지면만 새로 깐다.
        void ExpandDistrict()
        {
            var art=district.sprite;
            float ppu=art.pixelsPerUnit;
            if(districtScale<2) { FitDistrict(ppu);return; }
            var size=districtSize=art.rect.size/ppu*districtScale;
            Vector2 Snap(Vector2 p) => new(Mathf.Round(p.x*ppu)/ppu,Mathf.Round(p.y*ppu)/ppu);
            // 건물과 충돌체의 부모인 원화 렌더러는 바꾸지 않고 끈다. 스프라이트를 교체하면 자식 배율까지 변한다.
            district.enabled=false;

            var offsets=new Dictionary<string,Vector2>();
            var pieces=new List<Piece>();
            foreach(var o in district.GetComponentsInChildren<TownOccluder>())
            {
                Vector2 p=o.transform.position;
                var piece=new Piece{label=o.name.Replace(" foreground",""),art=o.transform,extent=o.region.size/ppu};
                var delta=Snap(p*districtScale)-p;
                switch(piece.label)
                {
                    case "Gate": case "Forge": case "Library": break;
                    case "Guild": delta+=Vector2.down*1.6f;break;
                    case "Wardrobe": case "Shop": delta+=Vector2.down*1.2f;break;
                    case "Crystal": delta=Vector2.zero;break;
                    case "Banner": delta=Snap(p*squareScale)-p;goto default;
                    default:
                        // 원본에서 같은 지면을 쓰던 충돌 상자를 함께 옮긴다.
                        int index=o.transform.GetSiblingIndex();
                        var prev=index>0?o.transform.parent.GetChild(index-1):null;
                        if(prev && prev.name==piece.label && prev.TryGetComponent(out BoxCollider2D box)) { piece.block=prev;piece.foot=box.size; }
                        piece.Shift(delta);
                        pieces.Add(piece);
                        continue;
                }
                offsets[piece.label]=delta;
                o.transform.position+=(Vector3)delta;
            }
            foreach(var b in district.GetComponentsInChildren<BoxCollider2D>())
            {
                var key=b.name.StartsWith("Gate ")? "Gate":b.name;
                if(offsets.TryGetValue(key,out var shift)) b.transform.position+=(Vector3)shift;
                else if(key is "North" or "South" or "West" or "East")
                {
                    // 보이는 성벽 두께와 같은 크기로 외곽을 막는다.
                    bool side=key is "West" or "East";
                    b.size=side?new Vector2(1,size.y):new Vector2(size.x,2);
                    b.transform.position=side?Vector3.right*Mathf.Sign(b.transform.position.x)*(size.x-1)/2:
                        Vector3.up*Mathf.Sign(b.transform.position.y)*(size.y/2-1);
                }
                else if(key.Contains("wall") || key.Contains("bastion") || key.Contains("bridge") || key=="Chapel steps")
                    b.enabled=false;
            }
            foreach(var f in facilities)
                if(f.onMap && offsets.TryGetValue(f.kind.ToString(),out var d)) f.transform.position+=(Vector3)d;

            Fill(pieces);
            var roads=PlanRoads();
            Arrange(pieces,roads,size);
            foreach(var o in district.GetComponentsInChildren<TownOccluder>())
                o.GetComponent<SpriteRenderer>().sortingOrder=Depth(o.transform.position.y-o.region.height/(2*ppu));

            void Layer(string label,Sprite sprite,Vector2 pos,Vector2 extent,int order,bool tiled)
            {
                var r=new GameObject(label).AddComponent<SpriteRenderer>();
                r.transform.SetParent(district.transform,false);
                r.transform.localPosition=pos;
                r.sprite=sprite;r.sortingOrder=order;
                if(!tiled) return;
                r.drawMode=SpriteDrawMode.Tiled;r.size=extent;
            }
            Layer("Ground",Ground(pieces,roads,ppu),Vector2.zero,size,-5000,false);
            Layer("Square",Square(ppu),new Vector2(0,.55f),Vector2.zero,-4997,false);
            var wall=Sprite.Create(art.texture,new Rect(383,941-898,32,72),Vector2.one*.5f,ppu,0,SpriteMeshType.FullRect);
            paving.Add(wall);
            foreach(int sign in new[]{-1,1})
            {
                Layer("Rampart",wall,Vector2.right*sign*(size.x/2-.5f),new Vector2(1,size.y),-4801,true);
                Layer("Rampart",wall,Vector2.up*sign*(size.y/2-1),new Vector2(size.x,2),-4800,true);
            }
            Physics2D.SyncTransforms();
        }

        // 넓어진 남쪽 외곽을 원화의 집, 나무, 가로등으로 채운다.
        void Fill(List<Piece> pieces)
        {
            var source=pieces.ToArray();
            void Copy(string label,int index,float x,float y)
            {
                var all=System.Array.FindAll(source,p=>p.label==label);
                if(all.Length==0) return;
                var from=all[index%all.Length];
                var copy=new Piece{label=label,extent=from.extent,foot=from.foot};
                if(from.block)
                {
                    copy.block=Instantiate(from.block.gameObject,from.block.parent).transform;
                    copy.block.name=label;
                }
                copy.art=Instantiate(from.art.gameObject,from.art.parent).transform;
                copy.art.name=from.art.name;
                copy.Shift(new Vector2(x,y)-(Vector2)from.art.position);
                pieces.Add(copy);
            }
            float[] homes={-41.5f,-33,-23.5f,-13.5f,11.5f,21.5f,31,40.5f};
            for(int i=0;i<homes.Length;i++) Copy("House",new[]{25,9,20,12,27,22,16,3}[i],homes[i],-22.4f+(i*5%3-1)*.5f);
            float[] trees={-37.5f,-28,-18.4f,-7,6,16.4f,26.4f,36};
            for(int i=0;i<trees.Length;i++) Copy("Tree",i*3+1,trees[i],-22.7f+(i*7%3-1)*.6f);
            foreach(var p in new Vector2[]{new(-13,5.2f),new(13,5.2f),new(-25,8.4f),new(25,8),new(-2.9f,11.5f),new(2.9f,11.5f),
                new(-26,-17.4f),new(-14,-20.4f),new(13,-20.4f),new(25,-17.6f),new(-36,-7),new(36.5f,-7),new(-39,9),new(39,9)})
                Copy("Lantern",0,p.x,p.y);
        }

        List<Path> PlanRoads()
        {
            var roads=new List<Path>();
            Vector2 Door(FacilityKind kind)=>System.Array.Find(facilities,f=>f.onMap && f.kind==kind).Point+Vector2.down*.8f;
            Vector2 forge=Door(FacilityKind.Forge),library=Door(FacilityKind.Library),
                wardrobe=Door(FacilityKind.Wardrobe),shop=Door(FacilityKind.Shop),guild=Door(FacilityKind.Guild);
            Road(roads,roadWidth,Vector2.zero,new(0,8),Door(FacilityKind.Gate));
            Road(roads,roadWidth,new(-8,2),new(-15,5.6f),new(-22,8.8f),forge+new Vector2(4,-.8f),forge);
            Road(roads,roadWidth,new(8,2),new(15,5.4f),new(22,8.4f),library+new Vector2(-4,-1),library);
            Road(roads,roadWidth,new(-8,-1),new(-17,-2.8f),wardrobe);
            Road(roads,roadWidth,new(8,-1),new(17,-3.2f),shop);
            // 길드 건물 양쪽을 돌아 남쪽 정문으로 이어진다.
            foreach(int s in new[]{-1,1})
                Road(roads,roadWidth*.8f,new(0,-6),new(s*4,-9),new(s*7.4f,-12.5f),new(s*5.5f,-16.8f),guild);
            Road(roads,laneWidth,forge,forge+new Vector2(-6,-3.5f),new(-35,0),new(-34,-8),new(-29.5f,-15),new(-19,-19),new(-8,-19.4f),guild);
            Road(roads,laneWidth,library,library+new Vector2(6,-4),new(35.5f,0),new(34.5f,-8),new(30,-15),new(19,-19),new(8,-19.4f),guild);
            Road(roads,laneWidth,wardrobe,new(-29,-3),new(-34.8f,-2.4f));
            Road(roads,laneWidth,shop,new(30,-4),new(35.2f,-3));
            foreach(var f in facilities) if(f.onMap && f.kind!=FacilityKind.Plaza) roads.Add(new Path(f.Point,f.Point,2.4f));
            return roads;
        }

        // 길을 막거나 성벽에 잘리거나 서로 겹친 소품을 옆으로 옮긴다.
        void Arrange(List<Piece> pieces,List<Path> roads,Vector2 size)
        {
            Vector2 limit=size/2-new Vector2(1.4f,2.2f);
            var solid=new List<Rect>();
            foreach(var o in district.GetComponentsInChildren<TownOccluder>())
                if(!pieces.Exists(p=>p.art==o.transform)) solid.Add(new Rect((Vector2)o.transform.position-o.region.size/(2*o.source.pixelsPerUnit),o.region.size/o.source.pixelsPerUnit));
            bool Large(Piece p)=>p.label is "House" or "Tree";
            // 큰 건물을 먼저 확정하고 작은 소품을 그 주변에 맞춘다.
            var order=new List<Piece>(pieces.FindAll(Large));
            order.AddRange(pieces.FindAll(p=>!Large(p)));
            for(int n=0;n<order.Count;n++)
            {
                var p=order[n];
                if(p.label=="Banner") continue;
                Vector2 origin=p.art.position;
                bool settled=false;
                for(int pass=0;pass<160;pass++)
                {
                    // 건물과 길 사이에 끼어 밀리기만 하면 원래 자리 주변을 나선형으로 넓혀 빈 곳을 찾는다.
                    if(pass>=24) p.Shift(origin+new Vector2(Mathf.Cos(pass*2.4f),Mathf.Sin(pass*2.4f))*(pass-23)*.1f-(Vector2)p.art.position);
                    var area=p.Area;
                    Vector2 push=new(Mathf.Max(0,-limit.x-area.xMin)-Mathf.Max(0,area.xMax-limit.x),
                        Mathf.Max(0,-limit.y-area.yMin)-Mathf.Max(0,area.yMax-limit.y));
                    var foot=p.Base;
                    // 광장 안쪽은 비운다.
                    var ring=new Vector2(foot.center.x/(12.5f+foot.width/2),(foot.center.y-.55f)/(8.2f+foot.height/2));
                    if(ring.magnitude<1.02f) push+=foot.center.normalized*.5f;
                    foreach(var road in roads)
                    {
                        var near=road.Nearest(foot.center);
                        var edge=new Vector2(Mathf.Clamp(near.x,foot.xMin,foot.xMax),Mathf.Clamp(near.y,foot.yMin,foot.yMax));
                        float gap=(edge-near).magnitude-road.half-.25f;
                        if(gap>=0) continue;
                        var away=foot.center-near;
                        push+=(away.sqrMagnitude<.01f?Vector2.right:away.normalized)*Mathf.Min(.5f,.05f-gap);
                        break;
                    }
                    void Avoid(Rect other,float overlap)
                    {
                        if(!area.Overlaps(other)) return;
                        float x=Mathf.Min(area.xMax,other.xMax)-Mathf.Max(area.xMin,other.xMin);
                        float y=Mathf.Min(area.yMax,other.yMax)-Mathf.Max(area.yMin,other.yMin);
                        if(x<=overlap || y<=overlap) return;
                        if(x<y) push.x+=(x-overlap+.1f)*(area.center.x<other.center.x?-1:1);
                        else push.y+=(y-overlap+.1f)*(area.center.y<other.center.y?-1:1);
                    }
                    foreach(var r in solid) Avoid(r,.05f);
                    for(int k=0;k<n;k++) if(order[k].label!="Banner") Avoid(order[k].Area,.05f);
                    if(push==Vector2.zero) { settled=true;break; }
                    if(pass<24) p.Shift(Vector2.ClampMagnitude(push,1.5f));
                }
                if(!settled) Debug.LogWarning($"마을 소품을 놓을 빈 자리가 부족합니다: {p.label} {origin}",this);
                float ppu=district.sprite.pixelsPerUnit;
                Vector2 at=p.art.position;
                p.Shift(new Vector2(Mathf.Round(at.x*ppu)/ppu,Mathf.Round(at.y*ppu)/ppu)-at);
            }
        }

        static int Hash(int x,int y)
        {
            unchecked
            {
                int h=x*374761393+y*668265263;
                h=(h^(h>>13))*1274126177;
                return (h^(h>>16))&0x7fffffff;
            }
        }

        // 도로까지의 거리로 돌길과 풀밭을 나눈다. 벽돌 하나를 단위로 결정해 경계가 자연스럽게 흩어진다.
        Sprite Ground(List<Piece> pieces,List<Path> roads,float ppu)
        {
            const int cell=4;
            int w=Mathf.RoundToInt(districtSize.x*ppu),h=Mathf.RoundToInt(districtSize.y*ppu);
            int gw=w/cell+2,gh=h/cell+2;
            var field=new float[gw*gh];
            System.Array.Fill(field,9);
            void Stamp(Path s)
            {
                float reach=s.half+1.4f;
                Vector2Int Grid(Vector2 p)=>new(Mathf.FloorToInt((p.x*ppu+w*.5f)/cell),Mathf.FloorToInt((p.y*ppu+h*.5f)/cell));
                var low=Vector2Int.Max(Grid(Vector2.Min(s.a,s.b)-Vector2.one*reach),Vector2Int.zero);
                var high=Vector2Int.Min(Grid(Vector2.Max(s.a,s.b)+Vector2.one*reach),new Vector2Int(gw-1,gh-1));
                for(int y=low.y;y<=high.y;y++) for(int x=low.x;x<=high.x;x++)
                {
                    var p=new Vector2(((x+.5f)*cell-w*.5f)/ppu,((y+.5f)*cell-h*.5f)/ppu);
                    float d=(p-s.Nearest(p)).magnitude-s.half;
                    if(d<field[y*gw+x]) field[y*gw+x]=d;
                }
            }
            foreach(var r in roads) Stamp(r);
            foreach(var p in pieces)
            {
                var foot=p.Base;
                Vector2 left=new(foot.xMin+.3f,foot.yMin+.25f),right=new(foot.xMax-.3f,foot.yMin+.25f);
                Stamp(new Path(left,right,p.label=="House"?.9f:p.label=="Tree"?.2f:.45f));
                if(p.label!="House") continue;
                // 집 앞에서 가장 가까운 길까지 골목을 낸다.
                Vector2 door=new(foot.center.x,foot.yMin-.4f),best=door;
                float distance=float.MaxValue;
                foreach(var r in roads)
                {
                    var near=r.Nearest(door);
                    if((near-door).sqrMagnitude<distance) { distance=(near-door).sqrMagnitude;best=near; }
                }
                var bend=(door+best)/2+Vector2.Perpendicular(best-door)*.16f;
                Stamp(new Path(door,bend,.75f));
                Stamp(new Path(bend,best,.75f));
            }
            var pixels=new Color32[w*h];
            for(int y=0;y<h;y++)
            {
                int row=y/12,line=y%12;
                for(int x=0;x<w;x++)
                {
                    int shift=x+(row&1)*8,col=shift/16,edge=shift&15;
                    int noise=Hash(col,row);
                    int gx=Mathf.Clamp((col*16+8-(row&1)*8)/cell,0,gw-1),gy=(row*12+6)/cell;
                    float d=field[gy*gw+gx]+(noise%100)*.0075f-.35f;
                    int grain=(x*7+y*13)%5;
                    Color32 c;
                    if(d<0)
                    {
                        int light=noise/100%13+grain;
                        if(line<2 || edge==0) light-=24;
                        else if(line==2) light+=14;
                        c=new Color32((byte)(114+light),(byte)(82+light),(byte)(102+light),255);
                    }
                    else
                    {
                        // 큰 얼룩, 풀잎, 작은 돌을 겹친 어두운 풀밭
                        int patch=(Hash(x>>5,y>>5)%7+Hash((x+16)>>6,(y+16)>>6)%9)/2;
                        int tuft=Hash(x>>1,y>>2)%23;
                        int light=patch+grain-(tuft==0?14:0)+(tuft==1?16:0);
                        c=new Color32((byte)(50+light),(byte)(57+light),(byte)(56+light),255);
                        if(field[gy*gw+gx]<.45f) c=new Color32((byte)(66+light),(byte)(56+light),(byte)(62+light),255);
                    }
                    pixels[y*w+x]=c;
                }
            }
            return Bake(pixels,w,h,ppu);
        }

        Sprite Square(float ppu)
        {
            int w=Mathf.RoundToInt(350*squareScale),h=Mathf.RoundToInt(230*squareScale);
            var pixels=new Color32[w*h];
            for(int y=0;y<h;y++) for(int x=0;x<w;x++)
            {
                float dx=x-w*.5f,dy=(y-h*.5f)*w/h;
                float v=Mathf.Sqrt(dx*dx+dy*dy);
                if(v>w*.5f) continue;
                float u=(Mathf.Atan2(dy,dx)+Mathf.PI)*Mathf.Round((int)(v/12)*.79f)*16/(2*Mathf.PI);
                int row=(int)v/12,col=((int)u+row%2*8)/16;
                int light=(col*17+row*31)%13+((x*7+y*13)%5);
                if((int)v%12<2 || ((int)u+row%2*8)%16==0) light-=24;
                else if((int)v%12==2) light+=14;
                light+=row%6==0?-12:10;
                pixels[y*w+x]=new Color32((byte)(112+light),(byte)(78+light),(byte)(99+light),255);
            }
            return Bake(pixels,w,h,ppu);
        }

        Sprite Bake(Color32[] pixels,int w,int h,float ppu)
        {
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            tex.SetPixels32(pixels);tex.Apply(false,true);
            var sprite=Sprite.Create(tex,new Rect(0,0,w,h),Vector2.one*.5f,ppu,0,SpriteMeshType.FullRect);
            paving.Add(tex);paving.Add(sprite);
            return sprite;
        }
    }
}
