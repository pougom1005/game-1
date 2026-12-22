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
        bool reveal;
        readonly Vector2[] cells = new Vector2[9];
        float pitch;
        Vector2 position;
        public void Track(Vector2 local)
        {
            if ((position-local).sqrMagnitude<.025f) return;
            position=local; SetVerticesDirty();
        }
        static readonly Color32 gold = new(247,194,100,255), pale = new(255,235,174,255),
            ink = new(13,12,19,249), bronze = new(151,104,52,255), stone = new(101,98,112,255);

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

        public void Refresh(StageRuntimeData stage, RoomRuntimeData room, bool showLayout)
        {
            if (graph != stage)
            {
                graph = stage;
                var low = stage.Rooms[0].Cell;
                var high = low;
                foreach (var r in stage.Rooms)
                {
                    low = Vector2Int.Min(low,r.Cell);
                    high = Vector2Int.Max(high,r.Cell);
                }
                pitch = Mathf.Floor(Mathf.Min(51,300f/Mathf.Max(1,high.x-low.x),238f/Mathf.Max(1,high.y-low.y)));
                // 오른쪽 위 모서리에서 일정한 여백을 둔다.
                for (int i=0;i<stage.Rooms.Count;i++)
                    cells[i] = (Vector2)(stage.Rooms[i].Cell-high)*pitch - new Vector2(22,22);
            }
            current = room;
            reveal = showLayout;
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

        static void Glyph(VertexHelper v,Vector2 p,RoomType type,Color32 tint,int size)
        {
            var rows=glyphs[(int)type];
            for (int row=0;row<9;row++)
                for (int col=0;col<9;col++)
                    if ((rows[row] & (256>>col))!=0)
                        RectPixel(v,p.x+(col-4.5f)*size,p.y+(3.5f-row)*size,size,size,tint);
        }

        bool Visible(RoomRuntimeData room) => reveal || room.Visited;

        void DrawMap(VertexHelper v)
        {
            if (graph==null) return;
            for (int i=0;i<graph.Rooms.Count;i++)
            {
                var r=graph.Rooms[i];
                if (!Visible(r)) continue;
                foreach (var n in r.Links)
                {
                    if (!Visible(n) || n.Cell.x<r.Cell.x || n.Cell.y<r.Cell.y) continue;
                    bool across = n.Cell.y==r.Cell.y;
                    var p=cells[i];
                    RectPixel(v,p.x-4,p.y-4,across?pitch+8:8,across?8:pitch+8,ink);
                    RectPixel(v,p.x-2,p.y-2,across?pitch+4:4,across?4:pitch+4,r.Visited&&n.Visited?bronze:stone);
                }
            }
            for (int i=0;i<graph.Rooms.Count;i++)
            {
                var r=graph.Rooms[i];
                if (!Visible(r)) continue;
                var p=cells[i];
                bool active=r==current;
                int half=Mathf.Min((int)pitch/2-2,active?19:r.Visited?16:12);
                Color32 edge=active?gold:r.Visited?new Color32(199,186,151,255):stone;
                void Square(int h,Color32 c) => RectPixel(v,p.x-h,p.y-h,2*h,2*h,c);
                if (r.Visited && r.Cave!=null)
                {
                    float unit=half/14f;
                    for(int y=0;y<CaveLayout.H;y++)
                        for(int x=0;x<CaveLayout.W;)
                        {
                            if (!r.Cave.open[x,y]) { x++; continue; }
                            int end=x+1;
                            while(end<CaveLayout.W && r.Cave.open[end,y]) end++;
                            RectPixel(v,p.x+(x-14)*unit,p.y+(y-9)*unit,(end-x)*unit,unit+.2f,edge);
                            x=end;
                        }
                    Glyph(v,p,r.HasExit?RoomType.Exit:r.Type,ink,1);
                    if(active)
                    {
                        var dot=p+position*(2*unit);
                        RectPixel(v,dot.x-3,dot.y-3,6,6,ink);
                        RectPixel(v,dot.x-2,dot.y-2,4,4,new Color32(83,255,231,255));
                    }
                }
                else { Square(half,stone); Square(half-2,ink); Square(2,stone); }
                if (active)
                {
                    RectPixel(v,p.x-6,p.y+half+4,12,3,gold);
                    RectPixel(v,p.x-3,p.y+half+1,6,3,pale);
                }
                if (r.Cleared) RectPixel(v,p.x-5,p.y-half,10,4,new Color32(127,216,185,255));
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
