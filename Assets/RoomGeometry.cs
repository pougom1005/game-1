using UnityEngine;

public partial class TideGarden
{
    // Columns share an open east-west passage. Their north and south edges
    // grow independently into bays, with deep stone spurs between them.
    const int Cell=64, PlayerRadius=16;
    [System.Serializable]
    sealed class FloorPlan
    {
        public int width,height;
        public int[] top,bottom;
        public int Column(float x) => Mathf.Clamp(Mathf.FloorToInt((x+width)/Cell),0,top.Length-1);
        public int Depth(float x,bool south) => (south?bottom:top)[Column(x)];
        public void Limits(float x,float radius,out float low,out float high)
        {
            int a=Column(x-radius+.01f), b=Column(x+radius-.01f);
            low=-top[a]; high=bottom[a];
            for(int i=a+1;i<=b;i++)
            {
                low=Mathf.Max(low,-top[i]);
                high=Mathf.Min(high,bottom[i]);
            }
            low+=radius;
            high-=radius;
        }
    }

    FloorPlan[] floors=new FloorPlan[RoomCount];
    FloorPlan Floor => floors[room];
    Texture2D outline;
    Color32[] wallPixels;
    int drawnRoom=-1;

    void RollFloors()
    {
        drawnRoom=-1;
        for(int i=0;i<floors.Length;i++)
        {
            bool large=rooms[i]==Room.Boss || rooms[i]==Room.Elite;
            int half=Random.Range(large?15:11,18);
            var f=new FloorPlan { width=half*Cell, height=Random.Range(large?13:10,16)*32,
                top=new int[2*half], bottom=new int[2*half] };
            int wing=Random.Range(0,4);
            int quadrant=0;
            foreach(var edge in new[]{f.top,f.bottom})
            for(int side=-1;side<=1;side+=2)
            {
                int At(int j) => side<0 ? half-1-j : half+j;
                int notch=Random.Range(3,half-4);
                int span=Random.Range(2,Mathf.Min(half-notch-1,6));
                int throat=Random.Range(large?5:3,8)*32;
                int bay=Random.Range(10,16)*32;
                int tip=Random.Range(5,14)*32;
                bool broad=quadrant++==wing;
                for(int j=0;j<half;j++)
                {
                    int depth=j<3 ? f.height : broad ? (j<half-3?bay:tip) : j<notch ? Random.Range(7,14)*32 :
                        j<notch+span ? throat : j<half-2 ? bay : tip;
                    if(!broad && j==half-3 && j>=notch+span) depth=bay;
                    if(j>=3 && j<half-2 && Random.value<.42f) depth+=Random.Range(-1,2)*32;
                    edge[At(j)]=Mathf.Clamp(depth,96,480);
                }
            }
            floors[i]=f;
        }
    }

    float Wall(bool side) => side ? Floor.width : Floor.height;

    Vector2 Constrain(Vector2 position,float radius)
    {
        Vector2 p=position-Center;
        p.x=Mathf.Clamp(p.x,radius-Floor.width,Floor.width-radius);
        Floor.Limits(p.x,radius,out float low,out float high);
        p.y=Mathf.Clamp(p.y,low,high);
        return Center+p;
    }

    Vector2 Slide(Vector2 from,Vector2 to,float radius)
    {
        // Do not teleport to the top of a step when pushing into its side.
        int steps=Mathf.Max(1,Mathf.CeilToInt((to-from).magnitude/7));
        Vector2 step=(to-from)/steps;
        for(int i=0;i<steps;i++)
        {
            Vector2 p=Constrain(from+new Vector2(step.x,0),radius);
            if(Mathf.Abs(p.y-from.y)<.01f) from=p;
            from=Constrain(from+new Vector2(0,step.y),radius);
        }
        return from;
    }

    bool Inside(Vector2 p)
    {
        p-=Center;
        return Mathf.Abs(p.x)<=Floor.width && Mathf.Abs(p.y)<=Floor.Depth(p.x,p.y>0);
    }

    bool ClearPath(Vector2 a,Vector2 b,float radius=0)
    {
        a-=Center; b-=Center;
        if(a.x>b.x) (a,b)=(b,a);
        if(a.x<radius-Floor.width || b.x>Floor.width-radius) return false;
        int first=Floor.Column(a.x-radius+.01f),last=Mathf.Max(first,Floor.Column(b.x+radius-.01f));
        float dx=Mathf.Max(.0001f,b.x-a.x);
        for(int i=first;i<=last;i++)
        {
            float x=i*Cell-Floor.width;
            float y1=Mathf.Lerp(a.y,b.y,(x-radius-a.x)/dx);
            float y2=dx<.001f ? b.y : Mathf.Lerp(a.y,b.y,(x+Cell+radius-a.x)/dx);
            if(Mathf.Min(y1,y2)<-Floor.top[i]+radius || Mathf.Max(y1,y2)>Floor.bottom[i]-radius) return false;
        }
        return true;
    }

    // Move out of a side bay, follow the central aisle, then approach the target.
    Vector2 Pursue(Vector2 from,float radius)
    {
        Vector2 destination=Constrain(player,radius);
        if(ClearPath(from,destination,radius)) return (destination-from).normalized;
        if(Mathf.Abs(from.y-Center.y)>5) return new Vector2(0,Mathf.Sign(Center.y-from.y));
        return new Vector2(Mathf.Sign(destination.x-from.x),0);
    }

    void DrawBoundary()
    {
        // Four world units per texel. Include a border beyond the largest room.
        const int w=576,h=256;
        if(!outline)
        {
            outline=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
            wallPixels=new Color32[w*h];
            drawnRoom=-1;
        }
        if(drawnRoom!=room)
        {
            // Signed distance to the nearest edge of the column union.
            var f=Floor;
            for(int x=0;x<w;x++)
            {
                int px=4*x-2*w+2;
                int column=f.Column(px);
                for(int y=0;y<h;y++)
                {
                    int py=4*y-2*h+2;
                    var edge=py>0 ? f.bottom : f.top;
                    int d=edge[column]-Mathf.Abs(py);
                    int side=f.width-Mathf.Abs(px);
                    // Cap both corners of each protrusion, including the part
                    // extending past the last column of a short neighbouring wall.
                    if(side>=0)
                    {
                        int left=px+f.width-column*Cell;
                        for(int sign=-1;sign<=1;sign+=2)
                        {
                            int across=column+sign;
                            if(across<0 || across>=edge.Length) continue;
                            int gap=sign<0?left:Cell-left;
                            int other=edge[across]-Mathf.Abs(py);
                            if(d>=0) side=Mathf.Min(side,Mathf.Max(gap,other));
                            else d=Mathf.Max(d,Mathf.Min(-gap,other));
                        }
                    }
                    bool vertical=side<d;
                    d=Mathf.Min(d,side);
                    int stone=vertical?y:x;
                    Color32 c;
                    if(d>24) c=Color.clear;
                    else if(d>0) c=new Color32(4,3,10,(byte)(170-7*d));
                    else if(d< -25) c=ink;
                    else if(stone%9==0 || d> -2) c=Hex(0x0a0911);
                    else if(d< -21) c=Hex(0x62596a);
                    else if(d< -17) c=Hex(0x443e50);
                    else if(d> -6) c=Hex(0x1c1825);
                    else c=(stone/16)%3==0 ? Hex(0x393342) : Hex(0x302c3b);
                    wallPixels[(h-1-y)*w+x]=c;
                }
            }
            outline.SetPixels32(wallPixels);
            outline.Apply(false);
            drawnRoom=room;
        }
        GUI.DrawTexture(new Rect(Center.x-w*2,Center.y-h*2,w*4,h*4),outline);
    }
}
