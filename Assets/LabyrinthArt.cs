using UnityEngine;

public partial class TideGarden
{
    Texture2D masonry, lightFalloff, crest;
    readonly Color gold = Hex(0xe9bf78), bronze = Hex(0x856344);

    // Bake the stonework once at half resolution to keep the pixel grid consistent.
    void BuildStone()
    {
        var rng = new System.Random(71);
        const int w=480, h=212;
        var pixels=new Color32[w*h];
        void Fill(int x,int y,int width,int height,Color c)
        {
            Color32 value=c;
            for(int j=Mathf.Max(0,y);j<Mathf.Min(h,y+height);j++)
                for(int i=Mathf.Max(0,x);i<Mathf.Min(w,x+width);i++)
                    pixels[(h-1-j)*w+i]=value;
        }
        Fill(0,0,w,h,Hex(0x080810));
        for(int row=0;row<13;row++)
        for(int col=0;col<17;col++)
        {
            int x=col*30-(row%2)*15, y=row*17;
            float tone=.72f+(float)rng.NextDouble()*.28f;
            Color stone=Hex(0x302f40)*tone;
            stone.a=1;
            Fill(x,y,29,16,stone);
            Fill(x+1,y,27,1,stone*1.26f);
            Fill(x,y+15,29,1,Hex(0x151521));
            for(int i=0;i<9;i++)
                Fill(x+rng.Next(26),y+rng.Next(1,15),rng.Next(1,4),1,Hex(0x21212d));
            if(rng.Next(3)==0)
            {
                int start=x+rng.Next(4,22);
                for(int k=0;k<8;k++) Fill(start+k/2-(k>4?3:0),y+k,1,1,Hex(0x161621));
            }
        }
        // Recessed brass key pattern along the four edges.
        for(int side=0;side<2;side++)
        {
            int y=side==0?19:181;
            for(int x=21;x<456;x+=18)
            {
                Color metal=Hex(0x574737);
                Fill(x,y,14,2,metal); Fill(x+12,y,2,8,metal);
                Fill(x+5,y+6,8,2,metal); Fill(x+5,y+4,2,3,metal);
                Fill(x,y,2,12,metal); Fill(x,y+10,18,2,metal);
            }
            Fill(side==0?19:459,19,2,174,Hex(0x574737));
        }
        for(int y=0;y<h;y++)
        for(int x=0;x<w;x++)
        {
            int idx=(h-1-y)*w+x;
            float edge=Mathf.Min(Mathf.Min(x,w-x),Mathf.Min(y,h-y));
            Color c=(Color)pixels[idx]*Mathf.Lerp(.08f,.82f,Mathf.Clamp01((edge-10)/39));
            c.a=1; pixels[idx]=c;
        }
        void Brick(int x,int y,int a,int b)
        {
            Fill(x,y,a,b,Hex(0x090910));
            Fill(x+1,y+1,a-2,b-3,Hex(0x272532));
            Fill(x+1,y+1,a-2,2,Hex(0x494354));
            Fill(x+2,y+3,a-4,2,Hex(0x373240));
            Fill(x+2,y+b-4,a-4,2,Hex(0x191822));
            Fill(x+3,y+2,rng.Next(2,7),1,Hex(0x635962));
        }
        for(int side=0;side<2;side++)
        {
            for(int x=0;x<w;x+=24) Brick(x,side==0?0:196,24,16);
            for(int y=16;y<196;y+=20) Brick(side==0?0:464,y,16,20);
            foreach(int x in new[]{0,72,188,272,388,460})
            {
                int y=side==0?0:190;
                Brick(x,y,20,22);
                Brick(x+3,y+3,14,15);
                Fill(x+7,y+7,6,5,Hex(0x806244));
            }
        }
        masonry=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
        masonry.SetPixels32(pixels);
        masonry.Apply(false,true);
        lightFalloff=new Texture2D(128,128,TextureFormat.RGBA32,false);
        for(int y=0;y<128;y++)
        for(int x=0;x<128;x++)
        {
            float v=Mathf.Clamp01(1-new Vector2(x-63.5f,y-63.5f).magnitude/63);
            lightFalloff.SetPixel(x,y,new Color(1,1,1,v*v));
        }
        lightFalloff.Apply(false,true);

        crest=new Texture2D(129,129,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
        for(int y=-64;y<=64;y++)
        for(int x=-64;x<=64;x++)
        {
            float radius=Mathf.Sqrt(x*x+y*y);
            float angle=Mathf.Atan2(y,x);
            int d=Mathf.Abs(x)+Mathf.Abs(y);
            bool mark=Mathf.Abs(radius-60)<1 || Mathf.Abs(radius-47)<1 ||
                (radius>51 && radius<57 && Mathf.Cos(angle*32)>.84f) ||
                (radius<47 && (d==44 || d==43 || d==26 || d==25 ||
                Mathf.Abs(x)<=1 || Mathf.Abs(y)<=1 || Mathf.Abs(x*y)<23));
            crest.SetPixel(x+64,y+64,mark?Color.white:Color.clear);
        }
        crest.Apply(false,true);
    }

    static void Tint(Texture2D texture,Rect rect,Color c)
    {
        GUI.color=c;
        GUI.DrawTexture(rect,texture);
        GUI.color=Color.white;
    }

    void Glow(Vector2 p,float radius,Color color,float strength)
    {
        color.a=strength;
        Tint(lightFalloff,new Rect(p.x-radius,p.y-radius,2*radius,2*radius),color);
    }

    void Torch(float x,float y,float scale=1)
    {
        float t=Time.time*7+x;
        float pulse=Mathf.Sin(t)*.06f+Mathf.Sin(t*2.31f)*.04f;
        Vector2 p=new(x,y);
        Glow(p,153*scale,Hex(0xff7424),.34f+pulse);
        Box(x-4*scale,y,8*scale,21*scale,ink);
        Box(x-9*scale,y,18*scale,6*scale,bronze);
        Box(x-8*scale,y,16*scale,2*scale,gold);
        Glow(p,44*scale,colors[2],.62f);
        Icon(5,p+Vector2.up*11*scale,(26+40*pulse)*scale);
        for(int i=0;i<4;i++)
        {
            float rise=Mathf.Repeat(t*4+i*13,45);
            Box(x+Mathf.Sin(t+i*5)*6*scale,y-(rise+10)*scale,2,2,gold);
        }
    }

    void Chamber()
    {
        // Repeat the interior stones without stretching the bricks or tiling the frame.
        for(int row=-2;row<=2;row++)
        for(int col=-1;col<=1;col++)
        {
            Rect tile=new Rect(Center.x-420+col*840,Center.y-136+row*272,840,272);
            if(tile.xMax<cameraOffset.x || tile.xMin>cameraOffset.x+960 ||
               tile.yMax<cameraOffset.y || tile.yMin>cameraOffset.y+540) continue;
            GUI.DrawTextureWithTexCoords(tile,masonry,new Rect(30f/480,38f/212,420f/480,136f/212));
        }
        Color rune=Current==Room.Elite || Current==Room.Boss ? colors[3] :
            Current==Room.Spring ? colors[0] : gold;
        rune.a=.19f;
        Tint(crest,new Rect(344,145,272,272),rune);
        Glow(player,245,Hex(0xffbd70),.17f);
        Glow(player,86,Hex(0xffd688),.16f);
        DrawBoundary();
        Box(Center.x-1260,Center.y-680,108,1360,ink);
        Box(Center.x+1152,Center.y-680,108,1360,ink);
        Box(Center.x-1152,Center.y-680,2304,168,ink);
        Box(Center.x-1152,Center.y+512,2304,168,ink);
        for(int side=-1;side<=1;side+=2)
        for(int distance=160;distance<Floor.width;distance+=320)
        {
            float dx=side*distance;
            Torch(Center.x+dx,Center.y-Floor.Depth(dx,false)+10,.8f);
            Torch(Center.x+dx,Center.y+Floor.Depth(dx,true)+8,.8f);
        }
        for(int i=0;i<34;i++)
        {
            float t=Time.time+i;
            Vector2 p=Center+new Vector2(Mathf.Repeat(i*157+9*Mathf.Sin(t),2*Floor.width)-Floor.width,400-Mathf.Repeat(i*57+t*6,800));
            if(Inside(p)) Box(p.x,p.y,2,2,
                new Color(1,.74f,.4f,.24f+.2f*Mathf.Sin(t)));
        }
    }

    void Jewel(float x,float y,Color c,int size=4)
    {
        for(int i=-size;i<=size;i++) Box(x-size+Mathf.Abs(i),y+i,(size-Mathf.Abs(i))*2+1,1,c);
    }

    void Rule(float x,float y,float w)
    {
        Box(x,y,w,1,bronze);
        Jewel(x,y,gold,3);
        Jewel(x+w,y,gold,3);
        Jewel(x+w/2,y,gold,5);
    }

    void Hall()
    {
        Box(0,0,960,540,ink);
        Glow(new Vector2(480,188),470,Hex(0x594565),.65f);
        Tint(crest,new Rect(284,5,392,392),new Color(.92f,.69f,.37f,.24f));
        for(int i=0;i<10;i++)
        {
            float x=235-i*27;
            Box(x,395+i*16,960-2*x,14,Hex(0x17151f));
            Box(x,395+i*16,960-2*x,2,Hex(0x302937));
        }
        for(int side=0;side<2;side++)
        {
            float x=side==0?190:770;
            for(int i=0;i<10;i++)
            {
                float y=i*41;
                Box(x-55,y,110,39,Hex(0x201d29));
                Box(x-52,y,104,3,Hex(0x39323f));
                Box(x-42,y+4,5,34,Hex(0x302b39));
                Box(x+37,y+4,5,34,Hex(0x302b39));
            }
            for(int i=0;i<5;i++)
            {
                Box(x-58-i*7,380+i*14,116+i*14,12,Hex(0x2d2630));
                Box(x-58-i*7,380+i*14,116+i*14,2,bronze);
            }
            Box(x-30,0,60,194,Hex(0x5e2030));
            for(int i=0;i<30;i++) Box(x-30+i,194+i,60-i*2,1,Hex(0x5e2030));
            Box(x-26,0,1,194,bronze); Box(x+25,0,1,194,bronze);
            Tint(crest,new Rect(x-25,114,50,50),gold);
            Torch(x,295,1.8f);
        }
        for(int i=0;i<65;i++)
            Box(40+i*127%880+Mathf.Sin(Time.time+i)*7,510-Mathf.Repeat(Time.time*10+i*67,500),2,2,bronze);
    }
}
