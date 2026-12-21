using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

public static class DungeonLayout
{
    public const int Columns = 23, Rows = 15;
    const int Rooms = 6;

    public static int NewSeed() => new Random(Guid.NewGuid().GetHashCode()).Next(100000,1000000);

    // Recreate any stage without consuming the combat or loot random stream.
    public static void Generate(Expedition run)
    {
        if (run.seed == 0) run.seed = NewSeed();
        int first = (run.Floor-1)*3;
        if (run.Room == 1)
            run.theme = first + new Random(run.seed*31 + run.Floor).Next(3);
        var rng = new Random(run.seed*101 + run.stage);
        run.eventId = rng.Next(Expedition.Events.Length);
        run.monster = (run.theme + run.Room) % 3;

        var tiles = new string('#', Columns*Rows).ToCharArray();
        var centers = new Vector2Int[Rooms];
        run.chambers = new RectInt[Rooms];
        int Index(Vector2Int p) => p.y*Columns+p.x;
        void Carve(Vector2Int p) => tiles[Index(p)] = '.';

        // One chamber per sector with a wall between adjacent chambers.
        for (int id=0;id<Rooms;id++)
        {
            int w = rng.Next(3,7), h = rng.Next(3,7);
            int x = id%3*7 + 1 + rng.Next(7-w);
            int y = id/3*7 + 1 + rng.Next(7-h);
            run.chambers[id] = new RectInt(x,y,w,h);
            for (int j=y;j<y+h;j++)
                for (int i=x;i<x+w;i++) tiles[j*Columns+i]='.';
            centers[id] = new Vector2Int(x+w/2,y+h/2);
        }

        void Link(int a,int b)
        {
            var p=centers[a];
            var dest=centers[b];
            bool across=rng.Next(2)==0;
            while (p!=dest)
            {
                if (p.y==dest.y || (across && p.x!=dest.x)) p.x+=Math.Sign(dest.x-p.x);
                else p.y+=Math.Sign(dest.y-p.y);
                Carve(p);
            }
        }

        // Random spanning tree, then optionally open a second route.
        var edges = new List<(int a,int b)> { (0,1),(1,2),(3,4),(4,5),(0,3),(1,4),(2,5) };
        int[] group = {0,1,2,3,4,5};
        for(int i=edges.Count-1;i>=0;i--)
        {
            int k=rng.Next(i+1);
            var edge=edges[k];
            edges[k]=edges[i];
            edges[i]=edge;
            int from=group[edge.a], to=group[edge.b];
            if(from==to)
            {
                if(rng.Next(3)==0) Link(edge.a,edge.b);
                continue;
            }
            Link(edge.a,edge.b);
            for(int j=0;j<Rooms;j++) if(group[j]==from) group[j]=to;
        }

        // Measure actual walking distances, including shortcuts across corridors.
        int start = rng.Next(Rooms);
        run.x=centers[start].x;
        run.y=centers[start].y;
        var distance=new int[tiles.Length];
        var queue=new Queue<int>();
        int origin=Index(centers[start]);
        distance[origin]=1;
        queue.Enqueue(origin);
        int[] steps={-1,1,-Columns,Columns};
        while(queue.Count>0)
        {
            int pos=queue.Dequeue();
            foreach(int d in steps)
            {
                int next=pos+d;
                if(tiles[next]=='#' || distance[next]!=0) continue;
                distance[next]=distance[pos]+1;
                queue.Enqueue(next);
            }
        }
        var sites=new List<int>();
        foreach(var p in centers) if(Index(p)!=origin) sites.Add(Index(p));
        sites.Sort((a,b)=> distance[a]!=distance[b] ? distance[b].CompareTo(distance[a]) : a.CompareTo(b));
        tiles[sites[0]]='G';
        tiles[sites[1]]='M';
        int treasure=rng.Next(2,5);
        tiles[sites[treasure]]='T';
        tiles[sites[treasure==4?2:treasure+1]]='E';
        run.map=new string(tiles);
        run.explored=new bool[tiles.Length];
        run.Reveal(run.x,run.y);
    }
}
