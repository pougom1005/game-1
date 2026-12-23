using UnityEngine;
using UnityEngine.UI;
using DarkFantasy.Data;

namespace DarkFantasy
{
    // 작은 픽셀 도형을 하나의 UI 메시로 그려 방마다 별도 오브젝트를 만들지 않는다.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HudGraphic : MaskableGraphic
    {
        public enum Kind { Map, Coin, Ruby, Ornament, Interaction }
        public Kind kind;
        StageRuntimeData graph;
        RoomRuntimeData current;
        readonly Vector2[] cells = new Vector2[9];
        // 1유닛을 그리는 픽셀 수
        float unit;
        Vector2 position;
        // 큰 지도에서만 이동 가능 여부와 가려진 이웃 방을 표시한다.
        internal bool full;
        internal System.Func<RoomRuntimeData,bool> CanEnter;
        RoomRuntimeData hovered;
        public static readonly Color32 CurrentTint=new(247,194,100,255), ReachableTint=new(104,190,166,255), UnknownTint=new(62,58,72,255);

        internal void Hover(RoomRuntimeData room)
        {
            if(hovered==room) return;
            hovered=room;
            SetVerticesDirty();
        }

        // 방문한 방과 바로 이어진 방만 지도에 나타난다.
        static bool Shown(RoomRuntimeData room)
        {
            if(room.Visited) return true;
            foreach(var other in room.Links) if(other.Visited) return true;
            return false;
        }

        // 지도 좌표를 스테이지 유닛으로 바꾼 뒤 방 본체 안인지 확인한다.
        public Vector2 Spot(RoomRuntimeData room)=>cells[graph.Rooms.IndexOf(room)];
        public RoomRuntimeData Pick(Vector2 local)
        {
            if(graph==null) return null;
            for(int i=0;i<graph.Rooms.Count;i++)
            {
                var room=graph.Rooms[i];
                if(!Shown(room)) continue;
                var offset=local-cells[i];
                var reach=room.Visited && room.Cave!=null ? (Vector2)room.Cave.half : Hidden;
                if(Mathf.Abs(offset.x)<=reach.x*unit && Mathf.Abs(offset.y)<=reach.y*unit) return room;
            }
            return null;
        }
        static readonly Vector2 Hidden=new(9,6);
        public void Track(Vector2 local)
        {
            if ((position-local).sqrMagnitude<.025f) return;
            position=local; SetVerticesDirty();
        }
        static readonly Color32 gold = new(247,194,100,255), pale = new(255,235,174,255),
            ink = new(13,12,19,249), bronze = new(151,104,52,255);

        // 9칸 문양. 입구, 출구, 교차 검, 두루마리, 모닥불, 주머니, 해골, 뿔, 왕관 순서.
        static readonly int[][] glyphs = {
            new[]{124,198,130,130,130,130,130,130,455},
            new[]{124,198,130,136,156,510,156,136,448},
            new[]{257,387,198,108,56,238,68,170,257},
            new[]{254,273,274,144,188,144,156,144,240},
            new[]{16,24,56,122,254,238,68,0,254},
            new[]{108,56,124,198,387,403,387,198,124},
            new[]{124,254,511,307,307,511,238,124,84},
            new[]{257,387,455,254,146,254,124,84,56},
            new[]{16,273,313,511,443,254,124,0,254}
        };

        public void Refresh(StageRuntimeData stage, RoomRuntimeData room)
        {
            if (graph != stage)
            {
                graph = stage;
                var low = stage.Rooms[0].Center;
                var high = low;
                foreach (var r in stage.Rooms)
                {
                    low = Vector2Int.Min(low,r.Center-r.Grid/2);
                    high = Vector2Int.Max(high,r.Center+r.Grid/2);
                }
                var size=(Vector2)(high-low);
                var area=rectTransform.rect.size-(full?new Vector2(20,20):new Vector2(22,28));
                unit = Mathf.Min(full?7:2,area.x/size.x,area.y/size.y);
                // 미니맵은 오른쪽 위 모서리에, 큰 지도는 가운데에 맞춘다.
                for (int i=0;i<stage.Rooms.Count;i++)
                    cells[i] = full ? ((Vector2)stage.Rooms[i].Center-(Vector2)(low+high)*.5f)*unit :
                        (Vector2)(stage.Rooms[i].Center-high)*unit - Vector2.one*8;
            }
            current = room;

            SetVerticesDirty();
        }

        static void RectPixel(VertexHelper vh, float x,float y,float w,float h,Color32 c)
        {
            int n = vh.currentVertCount;
            vh.AddVert(new Vector3(x,y),c,Vector2.zero);
            vh.AddVert(new Vector3(x,y+h),c,Vector2.zero);
            vh.AddVert(new Vector3(x+w,y+h),c,Vector2.zero);
            vh.AddVert(new Vector3(x+w,y),c,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2);
            vh.AddTriangle(n+2,n+3,n);
        }

        static readonly int[] question={124,198,6,12,56,48,0,48,48};
        static void Glyph(VertexHelper v,Vector2 p,RoomType type,Color32 tint,int size)=>Bits(v,p,glyphs[(int)type],tint,size);
        static void Bits(VertexHelper v,Vector2 p,int[] rows,Color32 tint,int size)
        {
            for (int row=0;row<9;row++)
                for (int col=0;col<9;col++)
                    if ((rows[row] & (256>>col))!=0)
                        RectPixel(v,p.x+(col-4.5f)*size,p.y+(3.5f-row)*size,size,size,tint);
        }

        void DrawMap(VertexHelper v)
        {
            if (graph==null) return;
            int scale=full?3:1;
            for (int i=0;i<graph.Rooms.Count;i++)
            {
                var r=graph.Rooms[i];
                // 발견하지 않은 방은 위치와 연결을 모두 숨긴다. 큰 지도에서만 바로 이웃한 방을 물음표로 알린다.
                if (!r.Visited || r.Cave==null)
                {
                    if(!full || !Shown(r)) continue;
                    var box=Hidden*unit;
                    RectPixel(v,cells[i].x-box.x,cells[i].y-box.y,box.x*2,box.y*2,r==hovered?new Color32(96,72,84,255):UnknownTint);
                    Bits(v,cells[i],question,new Color32(150,142,160,255),2);
                    continue;
                }
                var p=cells[i];
                bool active=r==current;
                bool reachable=full && CanEnter!=null && CanEnter(r);
                if(reachable && r==hovered)
                {
                    var frame=(Vector2)r.Cave.half*unit+Vector2.one*5;
                    RectPixel(v,p.x-frame.x,p.y-frame.y,frame.x*2,frame.y*2,pale);
                    RectPixel(v,p.x-frame.x+4,p.y-frame.y+4,frame.x*2-8,frame.y*2-8,ink);
                }
                Color32 tint=active?gold:reachable?ReachableTint:full?new Color32(120,112,120,255):r.Cleared?new Color32(127,176,160,255):new Color32(199,186,151,255);
                // 충돌 격자의 바닥만 그리므로 막힌 영역이 통로로 보이지 않는다.
                for(int y=0;y<r.Cave.H;y++)
                    for(int x=0;x<r.Cave.W;)
                    {
                        if (!r.Cave.open[x,y]) { x++; continue; }
                        int end=x+1;
                        while(end<r.Cave.W && r.Cave.open[end,y]) end++;
                        RectPixel(v,p.x+(x-r.Cave.W/2)*unit,p.y+(y-r.Cave.H/2)*unit,(end-x)*unit,unit+.05f,tint);
                        x=end;
                    }
                Glyph(v,p,r.HasExit?RoomType.Exit:r.Type,ink,scale);
                if (r.Cleared) RectPixel(v,p.x-6*scale,p.y-10*scale,12*scale,3*scale,new Color32(36,122,92,255));
            }
            for (int i=0;i<graph.Rooms.Count;i++)
            {
                if(graph.Rooms[i]!=current) continue;
                var dot=cells[i]+position*unit;
                RectPixel(v,dot.x-4,dot.y-4,8,8,ink);
                RectPixel(v,dot.x-3,dot.y-3,6,6,new Color32(83,255,231,255));
            }
        }

        public RoomType marker;
        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            if (kind==Kind.Map) { DrawMap(v); return; }
            if (kind==Kind.Interaction)
            {
                RectPixel(v,-17,-17,34,34,ink);
                Glyph(v,Vector2.zero,marker,gold,3);
                return;
            }
            if (kind==Kind.Coin)
            {
                for (int row=-5;row<=5;row++)
                {
                    int half=Mathf.Abs(row) switch { 5=>2,4=>4,3=>5,_=>6 };
                    RectPixel(v,-half*3-2,row*3-2,half*6+4,5,ink);
                    RectPixel(v,-half*3,row*3-1,half*6,3,row>=2?pale:row<=-3?bronze:gold);
                }
                RectPixel(v,-9,-8,18,18,bronze);
                RectPixel(v,-6,-8,12,15,gold);
                RectPixel(v,-2,-5,4,10,pale);
                return;
            }
            bool ruby=kind==Kind.Ruby;
            int step=ruby?4:2;
            for (int i=-6;i<=6;i++)
            {
                int w=7-Mathf.Abs(i);
                RectPixel(v,-w*step,i*step-step/2,2*w*step,step,ink);
                if (w>1) RectPixel(v,(1-w)*step,i*step-step/2,(2*w-2)*step,step,i>0?pale:bronze);
                if (w>2) RectPixel(v,(2-w)*step,i*step-step/2,(2*w-4)*step,step,ruby?new Color32(126,13,34,255):ink);
                if (w>3) RectPixel(v,(3-w)*step,i*step-step/2,(2*w-6)*step,step,ruby?new Color32(232,51,60,255):gold);
            }
            if (ruby) RectPixel(v,-6,2,6,6,pale);
        }
    }
}
