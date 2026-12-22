using UnityEngine;

public partial class TideGarden
{
    Texture2D village;

    // Draw the square in a 480 x 270 pixel grid once, with animated lights above it.
    void PaintVillage()
    {
        var rng=new System.Random(528);
        var data=new Color32[480*270];
        void R(int x,int y,int w,int h,int rgb)
        {
            Color32 c=Hex(rgb);
            for(int j=Mathf.Max(0,y);j<Mathf.Min(270,y+h);j++)
            for(int i=Mathf.Max(0,x);i<Mathf.Min(480,x+w);i++)
                data[(269-j)*480+i]=c;
        }
        void Disk(int x,int y,int w,int h,int c)
        {
            for(int j=-h;j<=h;j++)
            {
                int q=(int)(w*Mathf.Sqrt(1f-(float)(j*j)/(h*h)));
                R(x-q,y+j,2*q+1,1,c);
            }
        }
        void Line(int x,int y,int u,int v,int size,int c)
        {
            int length=Mathf.Max(1,Mathf.Max(Mathf.Abs(u-x),Mathf.Abs(v-y)));
            for(int j=0;j<=length;j++) R(x+(u-x)*j/length,y+(v-y)*j/length,size,size,c);
        }
        void Pine(int x,int y,int height,int color)
        {
            R(x-1,y-height,3,height,color);
            for(int j=0;j<5;j++)
            {
                int width=height*(j+3)/36;
                for(int n=0;n<=width;n++)
                    R(x-n,y-height+j*height/7+n,1+n*2,3,color);
            }
        }
        const int dark=0x141323,metal=0x896147,sun=0xffcc79;
        for(int y=0;y<130;y++)
        {
            Color32 c=Color.Lerp(Hex(0x11152d),Hex(0x946382),y/130f);
            for(int i=0;i<480;i++) data[(269-y)*480+i]=c;
        }
        for(int i=0;i<180;i++) R(rng.Next(480),rng.Next(98),1,1,0xb1a7bd);
        Disk(310,51,16,16,0xf6d8a0);
        Disk(316,47,14,14,0x463751);
        for(int layer=0;layer<3;layer++)
        {
            int c=layer==0?0x453b59:layer==1?0x2b2a44:0x1a2335;
            for(int i=0;i<480;i++)
            {
                int y=80+layer*15+(int)(11*Mathf.Sin(i*.042f+layer*3)+6*Mathf.Sin(i*.11f));
                R(i,y,1,70,c);
                if(i%4==0) Pine(i,y+6,rng.Next(9,27),c);
            }
        }
        R(0,121,480,149,0x192630);
        for(int i=0;i<900;i++) R(rng.Next(480),rng.Next(122,270),rng.Next(1,6),2,
            rng.Next(2)==0?0x243b3c:0x16202b);
        // Three cobbled paths meeting in a circular plaza.
        for(int y=112;y<270;y+=5)
        for(int x=-8;x<480;x+=11)
        {
            int px=x+(y%2)*5;
            int dy=y-193;
            bool path=Mathf.Abs(px-240)<36+dy/6 ||
                (Mathf.Abs(y-197+Mathf.Abs(px-240)/6)<28 && Mathf.Abs(px-240)<197) ||
                (px-240)*(px-240)+dy*dy*2<94*94;
            if(!path) continue;
            int tone=rng.Next(3);
            R(px,y,10,4,tone==0?0x393544:tone==1?0x453c49:0x343343);
            R(px+1,y,7,1,0x534957);
        }
        Disk(240,193,69,42,0x242030);
        Disk(240,193,67,40,0x78604c);
        Disk(240,193,65,39,0x343040);
        for(int i=0;i<32;i++)
        {
            float t=i*Mathf.PI/16;
            R(239+(int)(61*Mathf.Cos(t)),192+(int)(36*Mathf.Sin(t)),3,2,metal);
        }
        void Window(int x,int y)
        {
            R(x-10,y-12,21,26,dark);
            R(x-8,y-10,17,20,0xe58845);
            for(int j=-1;j<=1;j+=2)
                for(int k=-1;k<=1;k+=2) R(x+j*4-3,y+k*5-4,7,9,k<0?sun:0xffaf50);
            R(x-1,y-10,2,21,0x633533); R(x-9,y,19,2,0x633533);
            R(x-12,y+12,25,2,metal);
        }
        void Roof(int x,int y,int w,int h,bool blue)
        {
            for(int j=0;j<h;j+=3)
            {
                int span=5+(int)(w*Mathf.Pow((float)(j+3)/h,.84f));
                R(x-span-2,y+j,span*2+5,5,dark);
                for(int k=-span;k<span;k+=7)
                {
                    bool bright=rng.Next(3)>0;
                    int c=blue ? (bright?0x39617b:0x314963) : (bright?0x9e4141:0x783445);
                    R(x+k,y+j,Mathf.Min(6,span-k),3,c);
                    R(x+k,y+j,Mathf.Min(6,span-k),1,blue?0x638598:0xc3644c);
                }
            }
            R(x-w-6,y+h+1,2*w+13,3,dark);
            R(x-w-3,y+h+1,2*w+7,1,metal);
        }
        void BannerAt(int x,int y,int color)
        {
            R(x-6,y,13,25,color);
            for(int n=0;n<7;n++) R(x-6+n,y+25+n,13-n*2,1,color);
            R(x-7,y,15,2,sun);
            R(x-1,y+6,3,14,sun); R(x-4,y+10,9,2,sun);
        }
        // Central gate, flanking towers and iron portcullis.
        int gate=(int)square.gate.x/2, top=(int)square.gate.y/2;
        Disk(gate,top,67,11,dark);
        for(int j=0;j<12;j++)
        for(int k=0;k<9;k++)
            R(gate-47+k*11+j%2*4,top-71+j*6,10,5,rng.Next(2)==0?0x504858:0x423948);
        Disk(gate,top-27,29,35,0x796052);
        Disk(gate,top-27,26,32,dark);
        R(gate-26,top-27,53,28,dark);
        for(int j=-3;j<=3;j++) R(gate+j*6,top-48,2,6+Mathf.Abs(j)*3,0x423549);
        for(int j=0;j<4;j++) R(gate-28-j*4,top+j*3,56+j*8,2,0x70616a);
        for(int sign=-1;sign<=1;sign+=2)
        {
            int x=gate+sign*45;
            R(x-14,top-74,29,77,dark);
            for(int j=0;j<11;j++)
            {
                R(x-12,top-73+j*7,25,6,0x494457);
                R(x-9+j%2*9,top-73+j*7,2,6,0x332d40);
            }
            for(int j=-1;j<=1;j++) R(x+j*10-4,top-80,8,10,0x65596a);
            R(x-16,top-71,33,3,metal);
            BannerAt(x,top-59,0x8b2845);
        }
        for(int sign=-1;sign<=1;sign+=2)
        {
            bool blue=sign>0;
            Vector2 door=blue?square.guild:square.tavern;
            int x=(int)door.x/2,y=(int)door.y/2;
            Disk(x,y,78,14,dark);
            R(x-60,y-56,121,57,dark);
            R(x-57,y-54,115,50,blue?0x605264:0x9a6046);
            for(int j=-2;j<=2;j++) R(x+j*28-2,y-50,5,51,0x392433);
            R(x-60,y-39,120,4,0x402935);
            R(x-60,y-8,120,3,0x402935);
            Roof(x,y-85,63,39,blue);
            for(int j=-1;j<=1;j+=2)
            {
                Window(x+j*42,y-23);
                Line(x+j*17,y-35,x+j*27,y-23,3,dark);
                R(x+j*21-3,y-24,7,10,metal);
                R(x+j*21-2,y-23,5,7,sun);
            }
            R(x-17,y-37,35,38,dark);
            R(x-13,y-33,27,33,0x653a36);
            for(int j=-2;j<=2;j++) R(x+j*5,y-33,1,33,0x362331);
            R(x-14,y-27,29,3,metal); R(x-14,y-6,29,3,metal);
            R(x+7,y-16,3,3,sun);
            for(int j=0;j<3;j++) R(x-20-j*3,y+j*3,40+j*6,2,metal);
            if(blue)
            {
                R(x+27,y-86,30,40,0x393549);
                Roof(x+42,y-113,19,30,true);
                Disk(x+42,y-67,11,11,metal); Disk(x+42,y-67,9,9,0xfad78d);
                Line(x+42,y-67,x+42,y-74,2,dark); Line(x+42,y-67,x+47,y-64,2,dark);
                BannerAt(x-55,y-49,0x245271);
            }
            else
            {
                R(x-46,y-89,13,28,0x563239); R(x-49,y-90,19,5,0x985340);
                Roof(x+14,y-73,23,24,false);
                for(int j=0;j<7;j++)
                    R(x-56+j*5,y-42,5,10-j%2*2,j%2==0?0xbd4f3e:0xf0b773);
            }
        }
        for(int side=0;side<2;side++)
        {
            int x=side==0?12:466;
            for(int j=0;j<8;j++) Pine(x+rng.Next(-9,10),135+j*15,rng.Next(38,94),j%2==0?0x121c29:0x21343a);
            for(int j=0;j<15;j++)
            {
                int px=side==0?j*12:480-j*12;
                int py=255+rng.Next(-14,12);
                Disk(px,py,14,9,0x202e31);
                Disk(px,py-4,10,6,0x304440);
                for(int k=0;k<5;k++) R(px+rng.Next(-8,9),py-rng.Next(8),2,2,k%2==0?0x98516a:0xd59264);
            }
        }
        village=new Texture2D(480,270,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
        village.SetPixels32(data);
        village.Apply(false,true);
    }
}
