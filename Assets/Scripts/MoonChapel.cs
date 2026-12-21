using UnityEngine;

// Combat only. The 438 x 170 stage uses two UI units per texel.
public static class MoonChapel
{
    public static Texture2D Build()
    {
        const int W = 438, H = 170;
        var image = new Color32[W*H];
        var rng = new System.Random(1703);
        void Box(int x,int y,int w,int h,int rgb)
        {
            Color32 c = new((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            for(int j=Mathf.Max(0,y);j<Mathf.Min(H,y+h);j++)
                for(int i=Mathf.Max(0,x);i<Mathf.Min(W,x+w);i++)
                    image[(H-1-j)*W+i]=c;
        }

        const int black=0x100e10, rim=0x443336;
        int[] stones = {0x241e20,0x281f20,0x1c1819,0x201a1b};
        Box(0,0,W,H,black);
        for(int y=0;y<142;y+=13)
        for(int x=(y%2)*16-32;x<W;x+=32)
        {
            Box(x,y,31,12,stones[rng.Next(4)]);
            Box(x+2,y,12,1,0x34272a);
        }

        void Window(int center,int radius,int top,int bottom)
        {
            for(int dx=-radius-6;dx<=radius+6;dx++)
            {
                int x=center+dx;
                float u=Mathf.Abs(dx)/(float)radius;
                int y=top+(int)(radius*(.6f*u+.6f*u*u));
                Box(x,y-10,1,bottom-y+10,rim);
                Box(x,y-8,1,bottom-y+8,black);
                if (u>1) continue;
                for(int j=y;j<bottom;j++)
                {
                    int distance=(dx-9)*(dx-9)+(j-37)*(j-37);
                    int color=distance<214 ? 0xe69270 : distance<450 ? 0xb55947 :
                        j<27 ? 0x512830 : j<58 ? 0x873d39 : j<74 ? 0x733332 : 0x462329;
                    if(j>bottom-13+Mathf.Sin(x*.22f)*6+rng.Next(3)) color=0x2f1b1c;
                    if(Mathf.Abs(dx)==radius/2 || dx==0 || (j-top)%23<2) color=black;
                    Box(x,j,1,1,color);
                }
            }
            Box(center-radius-9,bottom,2*radius+19,6,black);
            Box(center-radius-9,bottom,2*radius+19,1,0x815043);
        }
        Window(61,22,-9,84);
        Window(377,22,-9,84);
        Window(219,33,5,106);

        foreach(int x in new[]{12,105,164,274,333,426})
        {
            Box(x-10,0,21,145,black);
            for(int y=-5;y<140;y+=18)
            {
                Box(x-8,y,17,17,0x302426);
                Box(x-7,y,6,16,0x211a1b);
                Box(x+7,y,2,17,rim);
            }
            foreach(int y in new[]{11,118,131})
            {
                Box(x-13,y,27,8,black);
                Box(x-13,y,27,2,rim);
                Box(x-10,y+2,21,4,0x2a2021);
            }
        }
        for(int side=0;side<2;side++)
        for(int i=0;i<24;i++)
        {
            int x=side==0 ? i*5 : W-1-i*5;
            int y=31-(i-7)*(i-7)/4;
            Box(x-4,y-2,9,5,black);
            Box(x-2,y-1,5,2,rim);
            Box(x-3,y-2,4,1,0x90624a);
        }
        Box(0,141,W,29,black);
        for(int y=141;y<H;y+=7)
        for(int x=-40+rng.Next(40);x<W;x+=40)
        {
            Box(x,y,39,6,y<155 ? 0x453235 : 0x291f22);
            Box(x,y,39,1,y<155 ? 0x875448 : rim);
            Box(x+3,y+2,rng.Next(3,20),1,0x342329);
        }
        for(int i=0;i<62;i++) Box(rng.Next(W),rng.Next(141),1,1,0xc67046);
        var result=new Texture2D(W,H,TextureFormat.RGBA32,false)
            {filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp};
        result.SetPixels32(image);
        result.Apply(false,true);
        return result;
    }
}
