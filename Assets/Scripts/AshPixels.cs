using UnityEngine;

// Each character is a palette index. Rows are written top to bottom.
public static class AshPixels
{
    static readonly string[][] Cast = {
        new[] { ".......rrrrrr", ".....rrllllllrr", "....rlllrrrrrrlr", "...rllrrrrdddddrr", "...rlrrrddsswwwws", "...rrrdddsbbbbbb", "..rrrdddsbbbyybb", "..rdddddsbbbyybb", "...dddddsbbsssb", "...rrrdddsbssb", "..rllrrrrrrrrr", ".rrddrrrrrrllrr", "rrdddswwwssdddr............w", "ddrdsssssaaasdd...........ww", "..rdsaasssaaas...........wws", ".rddsaswwwssaass........wws", ".rdddasaaassaaaass.....wws", "rrdddasaaassbbsaaas...wws", "rdddddaaooyooobaabb..wws", "dddrdddooyyoooob..yoows", "..drdddaaaaasss...yyy", ".rrdddaaasaaasss.oybyy", ".rrddaaassbaaaaaoo...y", "rrddaaass...aaass", "rd..aass.....aaas", "d..baaa......baaa", "...asss......assss", "..baaaaa.....baaaaa" },
        new[] { ".........ooooo", ".......oolllloo", "......ollllllooo", ".....ollroooooooo", "....olrooodddddooo", "...olroodghhhhhgggo", "...orooghhggggggggo...hh", "...roodgggggggggggghhhg", "...roodgbbbgggbbbbgggg", "..oroodggebbggebbgggg", "..rooodgggggghggggo", ".ooooddggbbbbbbggo", "oodddodgggwwwwggdo", "dd...doooggggggooo", ".....lrooooooooddoo", "....rooddllooooddgoo", "...oggdddddooddodgggo", "..oggggdoooddoodbbgggg", "..oggggbooooyooob.gghg", "...gghgyddooyoodo..gg", "..ygggyoooodddooo", ".ysssyogggooodgggo", ".ssww..gggg..ggggg", "..swww..ggg...gggg", "....sww.ooo....ooo", ".......ooo....ooooo", "......oooo....oooooo" },
        new[] { "..................s...s", "......a.......a..ss..ss", ".....sa......saasssasss...s", "....ssa.....assssaaasassss", "...assasssassssaaaassaaa", "...asssssaasssaaaaaassaass", "..assssssaaaaaasssaaaaaasas", "..aabbaaassaaaaassssaaaaaas", ".aaeeebbaaaaaaasssaaaaaa.aa", ".assssaaasaaaaaaasaaaaas..aa", "sswwsssaaaasaaaasaaabaaa...a", "aaabbaaassaasaaaabbbaaa", "..ww.baasassaaabba..aaaa", "......aaasaaaaa.....aass", "......aabaa.aaa.....aaass", ".....aab.aa..aa......aaas", "....aab..aaa..aa......aaa", "..ssaa...ass..aaa....ssa", "..aaa...aaaa...aaa..aaaa" },
        new[] { "...........s.......s", "...........ws.....sw", "...........sswaaawss", "............asssssa", "...........aswwwsssa", "..........aswwssssssa", "..........asssaaaaasa", "..........aabbeeeebaa", "...........asbababas", "...........asbababas", ".........rrraaaaaaarrr", "........sswwsrrrrrsswws", ".......asssssaarrasssssa", ".......aaaassaaaasaaassa", ".......asaaasssssssaaasa", ".......asaaaaaaaaaaaassa", "..s....asaoooyyyoooaaasa", ".ss....aaaasaaaaasaaassa", "sssa...aasssaaaaassaaaaa", "wssaooooooooooooooooooooo", "sssao..saaaassssaaaa", ".ss...asssaa.aaassssa", "..s....aaaa...aaaaaa", "......aaass....aaass", ".....assssa....assssa", "....aaaaaaa....aaaaaaa" },
        new[] { "..............y", ".........y...yyy...y", ".........yy.oyyyo.yy", ".........oyyyyyyyyyo", ".........oooyryyoooo", "..........swwwwwwss", "..........wwsssswws", "..........sbbbsbbbs", "..........weebsbees", "..........swssbssws", "...........wwwwwww", ".........rroowwwoolrr", ".......llryyrrrrooyyrr", "......lrrroddyyddoorrrr", ".....rrrooddswwsddoorrrr", "....rrrrooddswwsddoorrrrr", "....rrrsooddssssddoosdrrr", "..yyrrwwoooooyyooooowwdrrr", ".yyyyyyyodddoyyodddoowddrr", "...ssrrrodrrrrrrrrdodddrrr", "...wsrrrodrrrddrrrdodddrrrr", "...wsrroodrrrddrrrdoooddrrr", "...wsrrodrrddrrddrrddodddrr", "...wsrrordddrrrrdddrrordddrr", "...wsrrodddrrrrrrddddorddrdr", "...wsrrroyyooooooooyyorrd..r", "...ss...aaaa......aaaa", "...s...assaaa....aaassa" },
        new[] { ".........ppppp", "........ppggggp", ".......ppggggggp", "......ppgaaaaaggp", ".....ppgaabbbbaagp", ".....pggabbbbbbaagp", ".....pgaabbyybbaagp", ".....pgaabbyybbaagp", "....ppggaabbbbaaggp", "...ppggggaaaaaggggpp", "..pgggaggggggggaaggp", ".gggaaaggggggaaaaggpp", ".ggaaagagggaagagaaggp", ".ggagggagaaggaaggaggp", ".pgggggaaggggaagggaagg", "ppgg.ggaagggaaggga.aggg", "pgg..ggaagggagaagg...ggp", "gp...ggaagggaagggg....gp", "p....ggaaggaagggg.....p", "......gggggagggg", "......gggggggggp", ".....pggggggggp", "....pggggg.ggp", "....ggggg..gp", "...pggg....p", "...ggp", "..gp" }
    };

    static readonly string[][] Props = {
        new[] { "...o..........o", "....o........o", "....oo...o..oo", ".o...o..o..oo..o", "..o..oo.o.oo.oo", "...oooo.ooooo", "......oooo", ".......ooo..o", "..oo...ooooo", "....oooooo", ".......ooo", "......oooo", "......ofoo", ".....ooffoo", "..ooooffffooo" },
        new[] { "......wws", "......wss", "......wss", "...wwwwsssss", "...wsssssssa", "...wsssssssa", "......wss", "......wss", "......wss", "......wss", ".....wwsss", "....wwssssa", "...wssssssaa", "...aaaaaaaaa" },
        new[] { "...........ssss", "..........ssssa", "..........gggga", "........sssaasa", "....sssssaaassa", "....ggggasssssa", "..ssssaassaaaag", "..sssaaaassssag", ".saaaassassssaa", ".sssssassaaaaaa", ".aaaaaaaaaaaaaa" },
        new[] { "..oooooooooo", ".oyrrrrrryro", ".oyrrrrrryro", ".oyddddddydo", ".ooooooooooo", ".odddyyydddo", ".oyddybddydo", ".oyddyyddydo", ".oyddddddydo", ".ooooooooooo" },
        new[] { ".....sswss", "...ssawwwass", "..ssagggggass", ".ssaagpppgaass", ".saagpppppgaas", ".sagppgggppgas", ".aggpgggggpgga", ".saggggppgggas", ".sagggpppgggas", ".saggpppggggas", ".saggppgggggas", ".aaagggggggaaa", ".sssssssssssss", "aaaaaaaaaaaaaaa" },
        new[] { "...yyyyyyyy", "...o.....o", "...o....ooo", "...o...ooooo", "...o...oyyyo", "...o...oywyo", "...o...oyyyo", "...o...ooooo", "...o.....o", "...o", "...o", "...o", "..ooo", ".ooooo" },
        new[] { "......l...s", ".....lrr..s", "....lrrrrss", "...lrrrrrrr", "..lrrrdrrrrr", ".lrrrdddrrrrr", ".dddddddddddd", "..owwwoowwwo", "..oyyooodoyo", "..oyyooodoyo", "..owwooodowo", "..owwooodowo", "..oooooodooo" },
        new[] { "..........sss", "..........sas", "..........sas", "..oooooooooao", ".orrrrrrrrrro", "oddddddddddddo", "..o.......as", "..o....aaassa", "..o....arryya", "..o.o..aryyya", "..o.oo.aaaaaa", "..ooooooooooo" },
        new[] { ".......w", "......www", ".......w", ".......s", "......sas", ".....ssass", "....sssaass", "...ssaaayass", "..ssaaayyaass", ".ssaaayyyyaass", "..sssaaaaasss", "..syysooooyys", "..syysodooyys", "..ssssoooosss", "..aaaaaaaaaaa" }
    };

    static Color32 Ink(char c) => c switch
    {
        'b' => new(16,13,20,255), 'a' => new(54,48,60,255),
        's' => new(118,113,124,255), 'w' => new(223,215,191,255),
        'd' => new(62,30,42,255), 'r' => new(132,48,58,255),
        'l' => new(192,86,72,255), 'e' => new(255,58,42,255),
        'o' => new(111,76,59,255), 'f' => new(64,46,45,255),
        'y' => new(238,178,83,255), 'h' => new(166,165,112,255),
        'g' => new(92,108,81,255), 'p' => new(141,205,173,255),
        _ => default
    };

    static Texture2D Make(int width, int height, Color32[] pixels)
    {
        var texture = new Texture2D(width,height,TextureFormat.RGBA32,false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        texture.SetPixels32(pixels);
        texture.Apply(false,true);
        return texture;
    }

    public static Texture2D Figures(bool terrain)
    {
        var art = terrain ? Props : Cast;
        int size = terrain ? 18 : 32;
        int width = size*3, height = size*(art.Length/3);
        var pixels = new Color32[width*height];
        for (int n=0;n<art.Length;n++)
        {
            var rows = art[n];
            int span = 0;
            foreach (string row in rows) span = Mathf.Max(span,row.Length);
            int x0 = n%3*size + (size-span)/2;
            int y0 = height - (n/3+1)*size + (terrain ? 1 : 2);
            for (int j=0;j<rows.Length;j++)
            for (int i=0;i<rows[j].Length;i++)
            {
                if (rows[j][i]=='.') continue;
                int p = (y0+rows.Length-1-j)*width+x0+i;
                pixels[p] = Ink(rows[j][i]);
                if (pixels[p-1].a==0) pixels[p-1]=Ink('b');
                if (pixels[p+1].a==0) pixels[p+1]=Ink('b');
                if (pixels[p-width].a==0) pixels[p-width]=Ink('b');
                if (pixels[p+width].a==0) pixels[p+width]=Ink('b');
            }
        }
        return Make(width,height,pixels);
    }

    public static Texture2D Court()
    {
        const int width=240, height=160;
        var pixels = new Color32[width*height];
        void Box(int x,int y,int w,int h,int rgb)
        {
            var color = new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            for (int j=Mathf.Max(y,0);j<Mathf.Min(height,y+h);j++)
            for (int i=Mathf.Max(x,0);i<Mathf.Min(width,x+w);i++) pixels[j*width+i]=color;
        }
        Box(0,0,width,height,0x221e30);
        Box(0,0,width,135,0x35283c);
        Box(0,0,width,113,0x513448);
        Box(0,0,width,93,0x754350);
        Box(0,0,width,77,0x934e52);
        var rng = new System.Random(65);
        for(int i=0;i<54;i++) Box(rng.Next(width),rng.Next(100,height),1,1,0xa58078);
        for(int j=-15;j<=15;j++)
        {
            int r = Mathf.RoundToInt(Mathf.Sqrt(231-j*j));
            Box(67-r,122+j,2*r+1,1,j>0 ? 0xe69270 : 0xd16a5a);
        }
        for(int i=0;i<20;i++)
        {
            int x=rng.Next(width), y=rng.Next(86,125);
            Box(x,y,rng.Next(15,51),1,0x493043);
            Box(x+8,y+1,rng.Next(3,19),1,0x493043);
        }
        for(int x=0;x<width;x++)
        {
            int ridge = 63+(int)(7*Mathf.Sin(x*.09f)+3*Mathf.Sin(x*.22f));
            Box(x,0,1,ridge,0x523244);
        }
        const int stone=0x302236, black=0x191623;
        void Tower(int x,int y,int w)
        {
            Box(x-w,45,2*w+1,y-45,stone);
            Box(x-w-1,y-2,2*w+3,2,black);
            for(int j=0;j<=w;j++) Box(x-w+j,y+j*3,2*(w-j)+1,3,black);
            for(int j=58;j<y-6;j+=9)
                for(int i=x-w+2;i<x+w;i+=4) Box(i,j,1,3,rng.Next(4)==1 ? 0xe8955e : black);
        }
        Tower(157,89,5); Tower(182,94,6); Tower(169,109,7); Tower(161,79,4);
        Tower(41,79,4); Tower(55,86,5);
        for(int x=0;x<width;x++)
        {
            int hill=48+(int)(6*Mathf.Cos(x*.072f));
            Box(x,0,1,hill,stone);
            if(x%4!=0) continue;
            int tip = hill+rng.Next(6,22);
            for(int y=tip;y>hill-4;y--)
            {
                int w=(tip-y)/4;
                Box(x-w,y,2*w+1,1,stone);
            }
        }
        Box(0,0,width,40,black);
        Box(0,39,width,2,0x89605c);
        Box(0,35,width,4,0x513c46);
        for(int i=0;i<width;i+=12) Box(i,35,1,5,black);
        for(int i=0;i<55;i++) Box(rng.Next(width),rng.Next(5,35),rng.Next(2,11),1,0x332637);
        for(int side=0;side<2;side++)
        {
            int x=side==0 ? 17 : 209;
            Box(x,41,14,119,black);
            Box(x+2,45,2,110,0x332637);
            Box(x-4,41,22,7,black);
            Box(x-3,49,20,2,black);
            Box(x-4,115,22,6,black);
            for(int i=0;i<21;i++)
            {
                int span = 38+i*i/6;
                Box(side==0?0:width-span,136+i,span,1,black);
            }
        }
        Box(0,157,width,3,black);
        return Make(width,height,pixels);
    }
}
