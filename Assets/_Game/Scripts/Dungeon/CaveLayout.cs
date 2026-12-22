using System;
using UnityEngine;

namespace DarkFantasy
{
    // 기존 문의 좌표와 물리 경계를 고정하고 내부를 반 유닛 격자로 나눈다.
    public sealed class CaveLayout
    {
        public const int W=28,H=18;
        public readonly bool[,] open=new bool[W,H];
        public static Vector2 Center(int x,int y)=>new((x+.5f-W/2)*.5f,(y+.5f-H/2)*.5f);
        public static CaveLayout Generate(int seed,bool arena)
        {
            var random=new System.Random(seed);
            for(int attempt=0;attempt<5;attempt++)
            {
                var map=new CaveLayout();
                double rx=arena?7:5.1+random.NextDouble()*2;
                double ry=arena?4.5:3+random.NextDouble()*1.5;
                double angle=random.NextDouble()*6.28;
                double width=.95+random.NextDouble()*.4;
                for(int x=0;x<W;x++)
                    for(int y=0;y<H;y++)
                    {
                        var p=Center(x,y);
                        double a=Math.Atan2(p.y,p.x);
                        double edge=1+.14*Math.Sin(5*a+angle)+.08*Math.Cos(9*a-angle)+.13*(random.NextDouble()-.5);
                        map.open[x,y]=Math.Abs(p.x)<5 && Math.Abs(p.y)<2.75 ||
                            Math.Abs(p.y-.24*Math.Sin(p.x+angle))<width ||
                            Math.Abs(p.x-.24*Math.Cos(p.y+angle))<width ||
                            p.x*p.x/(rx*rx)+p.y*p.y/(ry*ry)<edge;
                    }
                if(map.Connected()) return map;
            }
            var safe=new CaveLayout();
            for(int x=0;x<W;x++) for(int y=0;y<H;y++) safe.open[x,y]=true;
            return safe;
        }
        public bool Connected()
        {
            var seen=new bool[W,H];
            var q=new System.Collections.Generic.Queue<Vector2Int>();
            void Push(int x,int y)
            {
                if(x<0 || y<0 || x>=W || y>=H || seen[x,y] || !open[x,y]) return;
                q.Enqueue(new(x,y)); seen[x,y]=true;
            }
            Push(W/2,H/2);
            while(q.Count>0)
            {
                var p=q.Dequeue();
                Push(p.x+1,p.y); Push(p.x-1,p.y); Push(p.x,p.y+1); Push(p.x,p.y-1);
            }
            for(int x=0;x<W;x++) for(int y=0;y<H;y++) if(open[x,y]!=seen[x,y]) return false;
            return seen[0,9] && seen[27,9] && seen[14,0] && seen[14,17];
        }

        public void Build(Transform room,int seed,Data.DungeonThemeData theme)
        {
            var floor=room.Find("Floor").GetComponent<SpriteRenderer>();
            var wall=room.Find("Wall").GetComponent<SpriteRenderer>();
            floor.color*=theme.lighting;
            if (theme.floorTile) floor.sprite=theme.floorTile;
            foreach(Transform child in room)
                if (child.name=="Wall")
                {
                    var renderer=child.GetComponent<SpriteRenderer>();
                    renderer.enabled=theme.wallTile!=null;
                    renderer.color*=theme.lighting;
                    if (theme.wallTile) renderer.sprite=theme.wallTile;
                }
            if(!theme.wallTile) room.gameObject.AddComponent<CaveSurface>().Draw(this,seed,theme.lighting,wall.sharedMaterial);
            var rng=new System.Random(seed);
            // 같은 줄의 연속 암벽을 한 충돌체로 합친다. 작은 돌 장식에는 충돌체가 없다.
            for(int y=0;y<H;y++)
                for(int x=0;x<W;)
                {
                    bool rock=!open[x,y];
                    int end=x+1;
                    if(rock) while(end<W && !open[end,y]) end++;
                    if(rock || rng.Next(35)==0)
                    {
                        var tile=new GameObject(rock?"Cliff":"Pebble").AddComponent<SpriteRenderer>();
                        tile.transform.SetParent(room,false);
                        tile.transform.localPosition=(Center(x,y)+Center(end-1,y))*.5f;
                        tile.enabled=!rock || theme.wallTile;
                        tile.sprite=!rock && theme.decoration?theme.decoration:wall.sprite;
                        tile.sharedMaterial=wall.sharedMaterial;
                        tile.sortingOrder=rock?-3:-8;
                        tile.color=Color.Lerp(floor.color,wall.color,(float)rng.NextDouble()*.4f+.5f);
                        Vector2 size=rock?new Vector2(.5f*(end-x),.5f):new Vector2(.13f,.08f);
                        var original=tile.sprite.bounds.size;
                        tile.transform.localScale=new Vector3(size.x/original.x,size.y/original.y,1);
                        if(rock) tile.gameObject.AddComponent<BoxCollider2D>().size=original;
                    }
                    x=end;
                }
        }
    }
}
