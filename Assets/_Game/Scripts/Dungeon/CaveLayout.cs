using System;
using System.Collections.Generic;
using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy.Data
{
    [Flags] public enum CaveProp { Rock=1, Crystal=2, Pillar=4, Mushroom=8 }

    // 테마별 지형 특성. 수치는 각 테마 에셋의 Terrain 항목에서 조정한다.
    [Serializable] public sealed class CaveShapeData
    {
        [Tooltip("외곽선의 굴곡 수"),Range(3,9)] public int lobes=5;
        [Tooltip("외곽선의 거친 정도"),Range(.05f,.3f)] public float roughness=.18f;
        [Tooltip("본체에 덧붙이는 곁굴 수"),Range(0,5)] public int alcoves=3;
        [Tooltip("충돌이 없는 바닥 장식의 비율"),Range(0,.15f)] public float decorDensity=.05f;
        public CaveProp props=CaveProp.Rock|CaveProp.Crystal|CaveProp.Pillar|CaveProp.Mushroom;
        [Tooltip("수정과 버섯 등 장식의 강조색")] public Color accent=new(.45f,.75f,.85f);
    }
}

namespace DarkFantasy
{
    // 한 방과 연결 통로의 절반을 같은 정수 격자에 기록한다. 이웃의 접합면은 항상 중앙이다.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class CaveLayout
    {
        public readonly struct Prop
        {
            public readonly Vector2Int Cell,Size;
            public readonly CaveProp Kind;
            public Prop(Vector2Int cell,Vector2Int size,CaveProp kind) { Cell=cell;Size=size;Kind=kind; }
        }
        // 암벽 원본 무늬가 반복되는 크기. 방 격자의 크기와는 무관하다.
        public const int TileW=52,TileH=36;
        // 이 방이 차지하는 격자의 크기. 같은 열은 폭이, 같은 행은 높이가 같다.
        public readonly int W,H;
        // 확대 전 방의 내부 크기(14×9 유닛)
        public const float BaseWidth=14,BaseHeight=9;
        public readonly bool[,] open;
        // 충돌이 없는 바닥 장식. 방 안에는 이동을 막는 물체를 만들지 않는다.
        public readonly List<Prop> decor=new();
        // 문이 놓이는 벽 고리까지의 거리. 내부 바닥은 half-1 안쪽이다.
        public readonly Vector2Int half;
        public readonly int width;
        // 최대 크기 대비 본체의 크기(%). 가로와 세로 비율의 평균이며 88~104 사이다.
        public int SizePercent { get; private set; }
        readonly List<Vector2Int> exits=new();
        static readonly Vector2Int[] dirs={Vector2Int.left,Vector2Int.right,Vector2Int.up,Vector2Int.down};
        public Vector2 Center(int x,int y)=>new(x+.5f-W/2,y+.5f-H/2);
        public Vector2Int Cell(Vector2 local)=>Vector2Int.FloorToInt(local)+new Vector2Int(W/2,H/2);
        // 방 벽에서 접합면까지의 기본 거리. 이웃한 두 방의 값을 더하면 통로 길이가 된다.
        public static readonly Vector2Int Passage=new(4,4);
        public static Vector2Int Half(float scale)=>new(Mathf.RoundToInt(BaseWidth/2*scale+.01f)+1,Mathf.RoundToInt(BaseHeight/2*scale+.01f)+1);
        public static CaveLayout Generate(int seed,bool arena)=>new(seed,arena?3:2,4,null);

        // 열과 행마다 가장 큰 방에 맞춰 간격을 정한다. 방끼리 겹치지 않고, 이웃의 접합면은 항상 한 직선에서 만난다.
        public static void Arrange(List<RoomRuntimeData> rooms,Func<RoomType,float> scale,Vector2Int passage)
        {
            passage=Vector2Int.Max(passage,new Vector2Int(4,3));
            var columns=new SortedDictionary<int,int>();
            var lines=new SortedDictionary<int,int>();
            foreach(var room in rooms)
            {
                var reach=Half(scale(room.Type))+passage;
                columns.TryGetValue(room.Cell.x,out int x);
                lines.TryGetValue(room.Cell.y,out int y);
                columns[room.Cell.x]=Mathf.Max(x,reach.x);
                lines[room.Cell.y]=Mathf.Max(y,reach.y);
            }
            static Dictionary<int,int> Centers(SortedDictionary<int,int> reach)
            {
                var result=new Dictionary<int,int>();
                int edge=0;
                foreach(var pair in reach) { result[pair.Key]=edge+pair.Value;edge+=pair.Value*2; }
                return result;
            }
            var atX=Centers(columns);
            var atY=Centers(lines);
            foreach(var room in rooms)
            {
                room.Grid=new Vector2Int(columns[room.Cell.x],lines[room.Cell.y])*2;
                room.Center=new Vector2Int(atX[room.Cell.x],atY[room.Cell.y]);
            }
        }

        public CaveLayout(int seed,float scale,int width,RoomRuntimeData room,CaveShapeData shape=null)
        {
            shape??=new CaveShapeData();
            this.width=Mathf.Clamp(width,3,4);
            half=Half(scale);
            var grid=room!=null && room.Grid!=Vector2Int.zero?room.Grid:(half+Passage)*2;
            W=grid.x;
            H=grid.y;
            open=new bool[W,H];
            flow=new Vector2Int[W,H];
            // 검사에 실패한 지형은 같은 시드에서 파생한 다음 후보로 다시 만든다.
            for(int attempt=0;;attempt++)
            {
                var rng=new System.Random(unchecked(seed+attempt*7919));
                Carve(rng,shape,room,attempt>=6);
                if(Connected() && Sealed())
                {
                    PlaceDecor(rng,shape);
                    return;
                }
                if(attempt==8) throw new InvalidOperationException("동굴 출입구 연결 오류");
            }
        }

        void Carve(System.Random rng,CaveShapeData shape,RoomRuntimeData room,bool simple)
        {
            Array.Clear(open,0,open.Length);
            exits.Clear();
            int hw=half.x-1,hh=half.y-1;
            double phase=rng.NextDouble()*6.28,skew=rng.NextDouble()*6.28;
            double rx=hw*(.88+rng.NextDouble()*.16),ry=hh*(.88+rng.NextDouble()*.16);
            SizePercent=Mathf.RoundToInt((float)(rx/hw+ry/hh)*50);
            float rough=simple?0:shape.roughness;
            // 본체 외곽에 겹치는 곁굴로 방마다 윤곽을 바꾼다.
            var pockets=new Vector3[simple?0:shape.alcoves];
            for(int i=0;i<pockets.Length;i++)
            {
                double a=rng.NextDouble()*6.28;
                float r=2.2f+(float)rng.NextDouble()*2;
                pockets[i]=new Vector3((float)(Math.Cos(a)*(hw-r)),(float)(Math.Sin(a)*(hh-r)),r);
            }
            for(int y=0;y<H;y++) for(int x=0;x<W;x++)
            {
                var p=Center(x,y);
                if(Math.Abs(p.x)>hw || Math.Abs(p.y)>hh) continue;
                double a=Math.Atan2(p.y/ry,p.x/rx);
                double edge=1-rough*.4+rough*Math.Sin(shape.lobes*a+phase)+rough*.65*Math.Cos((shape.lobes*2-1)*a-skew)+
                    rough*(rng.NextDouble()-.5);
                bool inside=p.x*p.x/(rx*rx)+p.y*p.y/(ry*ry)<edge || p.x*p.x/42+p.y*p.y/20<1;
                foreach(var pocket in pockets) inside|=(p-(Vector2)pocket).sqrMagnitude<pocket.z*pocket.z;
                open[x,y]=inside;
            }
            Smooth();
            foreach(var d in dirs)
                if(room==null || room.Neighbor(d)!=null) Tunnel(rng,d,simple);
            // 캐릭터가 끼이는 한 칸 폭의 틈을 메우고, 떨어져 나온 바닥 조각을 암벽으로 되돌린다.
            Widen();
            var connected=Flood(new(W/2,H/2),null);
            for(int y=0;y<H;y++) for(int x=0;x<W;x++) open[x,y]=connected[x,y];
            foreach(var k in Islands()) open[k.x,k.y]=true;
        }

        // 바깥 암벽과 이어지지 않고 바닥 한가운데에 남은 바위 칸. 이동을 막는 기둥이 되므로 생성할 때 바닥으로 바꾼다.
        public List<Vector2Int> Islands()
        {
            var outer=new bool[W,H];
            var queue=new Queue<Vector2Int>();
            void Visit(int x,int y)
            {
                if(x<0 || y<0 || x>=W || y>=H || open[x,y] || outer[x,y]) return;
                outer[x,y]=true;
                queue.Enqueue(new(x,y));
            }
            for(int x=0;x<W;x++) { Visit(x,0);Visit(x,H-1); }
            for(int y=0;y<H;y++) { Visit(0,y);Visit(W-1,y); }
            while(queue.Count>0)
            {
                var p=queue.Dequeue();
                foreach(var d in dirs) Visit(p.x+d.x,p.y+d.y);
            }
            var result=new List<Vector2Int>();
            for(int y=0;y<H;y++) for(int x=0;x<W;x++) if(!open[x,y] && !outer[x,y]) result.Add(new(x,y));
            return result;
        }

        void Tunnel(System.Random rng,Vector2Int d,bool simple)
        {
            bool horizontal=d.x!=0;
            int end=horizontal?W/2:H/2,start=horizontal?half.x:half.y;
            int first=start+1,length=end-first;
            int bend=rng.Next(2,5)*(rng.Next(2)==0?1:-1);
            // 긴 통로에는 넓은 공간이나 막다른 갈림길을 하나 둔다.
            int feature=!simple && length>=7?rng.Next(3):0;
            int middle=first+length/2;
            int previous=0;
            void Open(int i,int j)
            {
                var k=Index(d,i,j);
                open[k.x,k.y]=true;
            }
            for(int i=0;i<end;i++)
            {
                int offset=0;
                if(!simple && i>=first)
                {
                    float t=(i-first)/(float)Mathf.Max(1,length-1);
                    int target=Mathf.RoundToInt(bend*Mathf.Sin(Mathf.PI*t));
                    int limit=Mathf.Min(i-first,end-1-i);
                    // 한 칸에 최대 한 칸만 휘어 어느 지점에서도 통로 폭을 유지한다.
                    offset=Mathf.Clamp(Mathf.Clamp(target,previous-1,previous+1),-limit,limit);
                }
                int low=Mathf.Min(offset,previous)-width/2,high=Mathf.Max(offset,previous)+width-width/2;
                for(int j=low;j<high;j++) Open(i,j);
                if(feature==1 && Mathf.Abs(i-middle)<=2)
                {
                    int extra=Mathf.Abs(i-middle)==2?1:2;
                    for(int j=low-extra;j<high+extra;j++) Open(i,j);
                }
                if(feature==2 && (i==middle || i==middle-1))
                {
                    int side=bend>0?-1:1,reach=width/2+4;
                    for(int j=0;j<=reach;j++) Open(i,offset+side*j);
                }
                previous=offset;
            }
            exits.Add(Index(d,end-1,0));
        }

        void Smooth()
        {
            var next=new bool[W,H];
            for(int y=1;y<H-1;y++) for(int x=1;x<W-1;x++)
            {
                int near=0;
                for(int b=-1;b<=1;b++) for(int a=-1;a<=1;a++) if(open[x+a,y+b]) near++;
                next[x,y]=near>=5;
            }
            Array.Copy(next,open,open.Length);
        }

        // 2×2 바닥에 속하지 않는 칸을 제거한다. 캐릭터 지름보다 좁은 틈이 남지 않는다.
        void Widen()
        {
            var keep=new bool[W,H];
            for(int y=0;y<H-1;y++) for(int x=0;x<W-1;x++)
                if(open[x,y] && open[x+1,y] && open[x,y+1] && open[x+1,y+1])
                    keep[x,y]=keep[x+1,y]=keep[x,y+1]=keep[x+1,y+1]=true;
            Array.Copy(keep,open,open.Length);
        }

        public bool OnLane(Vector2 p)=>Mathf.Abs(p.x)<width/2f+1 || Mathf.Abs(p.y)<width/2f+1;

        void PlaceDecor(System.Random rng,CaveShapeData shape)
        {
            var kinds=new List<CaveProp>();
            foreach(CaveProp kind in Enum.GetValues(typeof(CaveProp))) if((shape.props&kind)!=0) kinds.Add(kind);
            if(kinds.Count==0) return;

            for(int y=1;y<H-1;y++) for(int x=1;x<W-1;x++)
            {
                if(!open[x,y] || rng.NextDouble()>=shape.decorDensity || Center(x,y).sqrMagnitude<5) continue;
                decor.Add(new Prop(new(x,y),Vector2Int.one,kinds[rng.Next(kinds.Count)]));
            }
        }

        Vector2Int Index(Vector2Int d,int i,int j)=>new(W/2+(d.x==0?j:d.x>0?i:-i-1),
            H/2+(d.y==0?j:d.y>0?i:-i-1));
        public bool Walk(Vector2Int k)=>k.x>=0 && k.y>=0 && k.x<W && k.y<H && open[k.x,k.y];

        // 지정한 칸 수만큼 주변이 모두 바닥이며 방 내부인지 확인한다.
        public bool Clear(Vector2Int cell,int margin)
        {
            var p=Center(cell.x,cell.y);
            if(Mathf.Abs(p.x)>half.x-1 || Mathf.Abs(p.y)>half.y-1) return false;
            for(int a=-margin;a<=margin;a++) for(int b=-margin;b<=margin;b++)
                if(!Walk(cell+new Vector2Int(a,b))) return false;
            return true;
        }

        bool[,] Flood(Vector2Int start,Vector2Int[,] next,Func<Vector2Int,bool> blocked=null)
        {
            var seen=new bool[W,H];
            var q=new Queue<Vector2Int>();
            if(!Walk(start)) return seen;
            q.Enqueue(start);seen[start.x,start.y]=true;
            while(q.Count>0)
            {
                var p=q.Dequeue();
                foreach(var d in dirs)
                {
                    var k=p+d;
                    if(!Walk(k) || seen[k.x,k.y] || blocked?.Invoke(k)==true) continue;
                    if(next!=null) next[k.x,k.y]=p;
                    seen[k.x,k.y]=true;q.Enqueue(k);
                }
            }
            return seen;
        }

        // 모든 출입구와 바닥 칸에 방 중앙에서 걸어갈 수 있는지 검사한다.
        public bool Connected()
        {
            var seen=Flood(new(W/2,H/2),null);
            foreach(var k in exits) if(!seen[k.x,k.y]) return false;
            for(int y=0;y<H;y++) for(int x=0;x<W;x++) if(open[x,y]!=seen[x,y]) return false;
            return true;
        }

        // 문을 모두 닫았을 때 통로로 빠져나가는 우회로가 없는지 검사한다.
        public bool Sealed()
        {
            var seen=Flood(new(W/2,H/2),null,k=>
            {
                var p=Center(k.x,k.y);
                return Mathf.Abs(p.x)>half.x-1 || Mathf.Abs(p.y)>half.y-1;
            });
            foreach(var k in exits) if(seen[k.x,k.y]) return false;
            // 문이 놓이는 고리에는 문 폭만큼의 바닥만 있어야 한다.
            for(int y=0;y<H;y++) for(int x=0;x<W;x++)
            {
                if(!open[x,y]) continue;
                var p=Center(x,y);
                bool ringX=Mathf.Abs(Mathf.Abs(p.x)-half.x)<1 && Mathf.Abs(p.y)<=half.y;
                bool ringY=Mathf.Abs(Mathf.Abs(p.y)-half.y)<1 && Mathf.Abs(p.x)<=half.x;
                if(ringX && (y-H/2<-width/2 || y-H/2>=width-width/2)) return false;
                if(ringY && (x-W/2<-width/2 || x-W/2>=width-width/2)) return false;
            }
            return true;
        }

        Vector2Int goal=new(-1,-1);
        readonly Vector2Int[,] flow;
        public Vector2 Route(Vector2 start,Vector2 target)
        {
            var a=Cell(start);
            var b=Cell(target);
            if(!Walk(a)||!Walk(b)||a==b) return target-start;
            if(b!=goal) { goal=b; Flood(b,flow); }
            var p=flow[a.x,a.y];
            return (Center(p.x,p.y)-start).normalized*(target-start).magnitude;
        }

        // 한 칸 폭의 길을 지나지 못하는 큰 몬스터는 몸이 통째로 들어가는 칸만 이어서 다닌다.
        sealed class WideMap
        {
            // 방 중앙과 이어진 넓은 칸. 좁은 틈 너머에 따로 떨어진 자리는 넣지 않는다.
            public bool[,] open;
            public Vector2Int[,] flow;
            public Vector2Int goal=new(-1,-1),wanted=new(-1,-1);
        }
        readonly Dictionary<int,WideMap> wide=new();
        // 칸 중심에 섰을 때 주변으로 비어 있어야 하는 칸 수
        public static int Margin(float radius)=>radius<=.6f?0:Mathf.CeilToInt(radius-.5f);

        WideMap Wide(int margin)
        {
            if(wide.TryGetValue(margin,out var map)) return map;
            map=new WideMap{open=Flood(new(W/2,H/2),null,k=>!Clear(k,margin)),flow=new Vector2Int[W,H]};
            wide.Add(margin,map);
            return map;
        }

        // 큰 몬스터가 끼이지 않고 서 있을 수 있으며 방 중앙까지 걸어갈 수 있는 칸인지 확인한다.
        public bool Roomy(Vector2Int cell,int margin)=>Walk(cell) && Wide(margin).open[cell.x,cell.y];

        Vector2Int Closest(WideMap map,Vector2Int to)
        {
            var best=new Vector2Int(-1,-1);
            int least=int.MaxValue;
            for(int y=0;y<H;y++) for(int x=0;x<W;x++)
            {
                if(!map.open[x,y]) continue;
                int d=(new Vector2Int(x,y)-to).sqrMagnitude;
                if(d<least) { least=d;best=new Vector2Int(x,y); }
            }
            return best;
        }

        public Vector2 Route(Vector2 start,Vector2 target,float radius)
        {
            int margin=Margin(radius);
            if(margin==0) return Route(start,target);
            var map=Wide(margin);
            var a=Cell(start);
            var b=Cell(target);
            float length=(target-start).magnitude;
            Vector2 Toward(Vector2Int cell)=>(Center(cell.x,cell.y)-start).normalized*length;
            // 밀려나서 좁은 곳에 걸쳤다면 가장 가까운 넓은 칸으로 먼저 빠져나온다.
            if(!Walk(a) || !map.open[a.x,a.y]) return Toward(Closest(map,a));
            if(map.wanted!=b)
            {
                map.wanted=b;
                map.goal=Closest(map,b);
                Flood(map.goal,map.flow,k=>!Clear(k,margin));
            }
            // 플레이어가 좁은 틈에 있으면 갈 수 있는 가장 가까운 칸까지만 다가간다.
            return a==map.goal?target-start:Toward(map.flow[a.x,a.y]);
        }

        static PhysicsMaterial2D slippery;
        public void Build(Transform room,int seed,DungeonThemeData theme,CaveSurface rock,Vector2Int center)
        {
            var floor=room.Find("Floor").GetComponent<SpriteRenderer>();
            floor.color*=theme.lighting;
            // 바닥 타일이 지정되지 않은 테마는 CaveSurface가 암반 바닥을 직접 그린다.
            floor.enabled=theme.floorTile;
            if(theme.floorTile) floor.sprite=theme.floorTile;
            floor.drawMode=SpriteDrawMode.Tiled;
            floor.size=new Vector2(W,H);
            foreach(Transform child in room)
                if(child.name=="Wall" || child.name=="Threshold") child.gameObject.SetActive(false);
            room.gameObject.AddComponent<CaveSurface>().Draw(this,seed,theme,floor.sharedMaterial,rock,center);
            // 보이는 암벽과 같은 격자로 충돌을 만들고 하나로 합쳐 칸 경계의 걸림을 없앤다.
            var walls=new GameObject("Cave walls"){layer=room.gameObject.layer};
            walls.transform.SetParent(room,false);
            walls.AddComponent<Rigidbody2D>().bodyType=RigidbodyType2D.Static;
            var shape=walls.AddComponent<CompositeCollider2D>();
            shape.geometryType=CompositeCollider2D.GeometryType.Outlines;
            shape.generationType=CompositeCollider2D.GenerationType.Manual;
            if(!slippery) slippery=new PhysicsMaterial2D("Cave wall"){friction=0,bounciness=0,hideFlags=HideFlags.HideAndDontSave};
            shape.sharedMaterial=slippery;
            for(int y=0;y<H;y++) for(int x=0;x<W;)
            {
                if(open[x,y]) { x++;continue; }
                int end=x+1;
                while(end<W && !open[end,y]) end++;
                var box=walls.AddComponent<BoxCollider2D>();
                box.compositeOperation=Collider2D.CompositeOperation.Merge;
                box.offset=(Center(x,y)+Center(end-1,y))/2;
                box.size=new Vector2(end-x,1);
                x=end;
            }
            shape.GenerateGeometry();
        }
    }
}
