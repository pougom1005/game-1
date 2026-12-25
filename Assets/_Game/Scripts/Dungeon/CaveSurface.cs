using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    // 충돌 격자와 같은 칸을 기준으로 암벽과 바닥 장식을 픽셀 텍스처 한 장에 그린다.
    public sealed class CaveSurface:MonoBehaviour
    {
        // 바닥 1픽셀이 화면 2픽셀이 되어 전사 그림과 픽셀 크기가 같다.
        const int Unit=26,PW=CaveLayout.TileW*Unit,PH=CaveLayout.TileH*Unit;
        Texture2D texture;
        Sprite sprite;
        // 상하좌우가 이어지는 암벽 원본. 방과 바깥 영역이 같은 픽셀을 써서 경계가 드러나지 않는다.
        Color32[] rock;
        // 같은 방식으로 이어지는 암반 바닥 원본. 테마에 바닥 타일이 지정되면 쓰지 않는다.
        Color32[] ground;

        static Color32 Shade(Color32 c,float k)=>new((byte)Mathf.Clamp(c.r*k,0,255),(byte)Mathf.Clamp(c.g*k,0,255),(byte)Mathf.Clamp(c.b*k,0,255),255);

        void Show(Color32[] pixels,int width,int height,string label,int order,Material material,Vector2 size)
        {
            texture=new Texture2D(width,height,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            sprite=Sprite.Create(texture,new Rect(0,0,width,height),Vector2.one*.5f,Unit,0,SpriteMeshType.FullRect);
            var layer=new GameObject(label).AddComponent<SpriteRenderer>();
            layer.transform.SetParent(transform,false);
            layer.sprite=sprite;
            layer.sharedMaterial=material;
            layer.sortingOrder=order;
            if(size==Vector2.zero) return;
            layer.drawMode=SpriteDrawMode.Tiled;
            layer.size=size;
        }

        // 길이 없는 바깥 영역 전체를 테마 암벽으로 채운다. 크기는 원본 무늬의 홀수 배로 맞춘다.
        public void FillOutside(DungeonThemeData theme,Material material,Vector2Int cells)
        {
            const int cell=Unit,gx=PW/cell,gy=CaveLayout.TileH*5/4;
            static int Line(int j)=>j*PH/gy;
            var rng=new System.Random(theme.id.Length*7717+theme.id[0]*131+theme.id[^1]);
            var points=new Vector2Int[gx,gy];
            var tone=new int[gx,gy];
            for(int j=0;j<gy;j++) for(int i=0;i<gx;i++)
            {
                points[i,j]=new Vector2Int(i*cell+rng.Next(4,22),Line(j)+rng.Next(4,17));
                tone[i,j]=rng.Next(100)<7?-1:rng.Next(52,86);
            }
            rock=new Color32[PW*PH];
            Color light=theme.lighting,accent=theme.terrain.accent;
            for(int y=0;y<PH;y++) for(int x=0;x<PW;x++)
            {
                int best=int.MaxValue,second=int.MaxValue,shade=0;
                Vector2Int delta=default;
                int cx=x/cell,cy=y*gy/PH;
                for(int b=-1;b<=1;b++) for(int a=-1;a<=1;a++)
                {
                    int i=cx+a,j=cy+b;
                    int wi=(i+gx)%gx,wj=(j+gy)%gy;
                    var v=new Vector2Int(x,y)-points[wi,wj]-new Vector2Int(i<0?-PW:i>=gx?PW:0,j<0?-PH:j>=gy?PH:0);
                    int d=v.sqrMagnitude;
                    if(d<best) { second=best;best=d;delta=v;shade=tone[wi,wj]; }
                    else if(d<second) second=d;
                }
                bool vein=shade<0;
                float value=(vein?74:shade)+delta.y*1.6f-delta.x*.8f;
                if(second-best<40) value*=.45f;
                else if(second-best<90 && delta.y>0) value+=20;
                var c=new Color(value/255f,value/258f,value/240f)*light;
                if(vein && best<12) c=Color.Lerp(c,accent,.65f);
                c.a=1;
                rock[y*PW+x]=c;
            }
            if(!theme.floorTile) PaintGround(light);
            if(theme.wallTile)
            {
                var layer=new GameObject("Outer rock").AddComponent<SpriteRenderer>();
                layer.transform.SetParent(transform,false);
                layer.sprite=theme.wallTile;
                layer.sharedMaterial=material;
                layer.color=light*new Color(.4f,.4f,.4f);
                layer.sortingOrder=-15;
                layer.drawMode=SpriteDrawMode.Tiled;
                layer.size=new Vector2(cells.x*CaveLayout.TileW,cells.y*CaveLayout.TileH);
                return;
            }
            var deep=new Color32[rock.Length];
            for(int i=0;i<deep.Length;i++) deep[i]=Shade(rock[i],Deep);
            Show(deep,PW,PH,"Outer rock",-15,material,new Vector2(cells.x*CaveLayout.TileW,cells.y*CaveLayout.TileH));
        }
        const float Deep=.42f;

        // 크고 낮은 대비의 암반 조각과 균열, 잔돌로 자연 동굴 바닥을 만든다.
        void PaintGround(Color light)
        {
            const int cell=Unit*2,gx=PW/cell,gy=PH/cell;
            var rng=new System.Random(4021);
            var points=new Vector2Int[gx,gy];
            var tone=new int[gx,gy];
            for(int j=0;j<gy;j++) for(int i=0;i<gx;i++)
            {
                points[i,j]=new Vector2Int(i*cell+rng.Next(4,48),j*cell+rng.Next(4,48));
                tone[i,j]=rng.Next(27,37);
            }
            ground=new Color32[PW*PH];
            for(int y=0;y<PH;y++) for(int x=0;x<PW;x++)
            {
                int best=int.MaxValue,second=int.MaxValue,value=0;
                int cx=x/cell,cy=y/cell;
                for(int b=-1;b<=1;b++) for(int a=-1;a<=1;a++)
                {
                    int i=cx+a,j=cy+b,wi=(i+gx)%gx,wj=(j+gy)%gy;
                    int dx=x-points[wi,wj].x-(i<0?-PW:i>=gx?PW:0),dy=y-points[wi,wj].y-(j<0?-PH:j>=gy?PH:0);
                    // 가로로 납작한 조각이 바닥처럼 보인다.
                    int d=dx*dx+dy*dy*2;
                    if(d<best) { second=best;best=d;value=tone[wi,wj]; }
                    else if(d<second) second=d;
                }
                int speck=rng.Next(100);
                if(second-best<64) value-=9;
                else if(second-best<186) value+=3;
                value+=speck<4?8:speck<10?-6:speck%3-1;
                ground[y*PW+x]=new Color(value/255f,value/250f,value/232f)*light;
                ground[y*PW+x].a=255;
            }
        }

        public void Draw(CaveLayout map,int seed,DungeonThemeData theme,Material material,CaveSurface source,Vector2Int center)
        {
            int width=map.W*Unit,height=map.H*Unit;
            var pixels=new Color32[width*height];
            // 방마다 크기가 달라도 월드 좌표로 원본을 읽어 방과 바깥 암벽의 무늬가 이어진다.
            static int Wrap(int value,int size) { value%=size;return value<0?value+size:value; }
            var columns=new int[width];
            var lines=new int[height];
            for(int x=0;x<width;x++) columns[x]=Wrap(x+(center.x-map.W/2+CaveLayout.TileW/2)*Unit,PW);
            for(int y=0;y<height;y++) lines[y]=Wrap(y+(center.y-map.H/2+CaveLayout.TileH/2)*Unit,PH)*PW;
            var rng=new System.Random(seed);
            var ground=source.ground;
            bool Wall(int x,int y)=>!map.open[Mathf.Clamp(x,0,map.W-1),Mathf.Clamp(y,0,map.H-1)];
            for(int j=0;j<map.H;j++) for(int i=0;i<map.W;i++)
            {
                bool up=Wall(i,j+1),down=Wall(i,j-1),left=Wall(i-1,j),right=Wall(i+1,j);
                if(ground!=null)
                    for(int y=j*Unit;y<(j+1)*Unit;y++) for(int x=i*Unit;x<(i+1)*Unit;x++)
                        pixels[y*width+x]=ground[lines[y]+columns[x]];
                if(map.open[i,j])
                {
                    // 벽 아래 바닥에 접지 그림자를 넣고 안쪽 모서리를 둥글게 채운다.
                    if(!up && !down && !left && !right) continue;
                    for(int y=0;y<Unit;y++) for(int x=0;x<Unit;x++)
                    {
                        int dx=left?x:right?Unit-1-x:99,dy=up?Unit-1-y:down?y:99;
                        int k=(j*Unit+y)*width+i*Unit+x,from=lines[j*Unit+y]+columns[i*Unit+x];
                        if(dx+dy<5) { pixels[k]=Shade(source.rock[from],up?.55f:.95f);continue; }
                        int shadow=up?Mathf.Max(0,10-(Unit-1-y)):0;
                        if(left) shadow=Mathf.Max(shadow,5-x);
                        if(right) shadow=Mathf.Max(shadow,5-(Unit-1-x));
                        if(shadow<=0) continue;
                        pixels[k]=ground!=null?Shade(ground[from],1-shadow*14/255f):new Color32(0,0,0,(byte)(14*shadow));
                    }
                    continue;
                }
                if(theme.wallTile) continue;
                // 바닥에서 멀어질수록 어둡게 처리해 바깥 영역의 밝기와 맞춘다.
                int distance=4;
                for(int b=-3;b<=3;b++) for(int a=-3;a<=3;a++)
                    if(!Wall(i+a,j+b)) distance=Mathf.Min(distance,Mathf.Max(Mathf.Abs(a),Mathf.Abs(b)));
                float level=distance switch { 1=>1.12f,2=>.8f,3=>.57f,_=>Deep };
                for(int y=0;y<Unit;y++) for(int x=0;x<Unit;x++)
                {
                    int k=(j*Unit+y)*width+i*Unit+x,from=lines[j*Unit+y]+columns[i*Unit+x];
                    int dx=!left?x:!right?Unit-1-x:99,dy=!up?Unit-1-y:!down?y:99;
                    if(dx+dy<4) continue;
                    float value=level;
                    if(!down && y<14) value*=y<4?.32f:.62f;
                    else if(!down && y<18) value*=1.5f;
                    if(!up && y>=Unit-4) value*=1.45f;
                    if(!left && x<1 || !right && x>=Unit-1) value*=.45f;
                    pixels[k]=Shade(source.rock[from],value);
                }
            }
            if(theme.wallTile) Tile(map,theme,material);

            foreach(var prop in map.decor)
            {
                if(theme.decoration) { Decorate(map,prop,theme,material);continue; }
                var size=new Vector2Int(rng.Next(9,16),rng.Next(8,15));
                Paint(pixels,width,prop.Kind,prop.Cell*Unit+new Vector2Int(rng.Next(0,Unit-size.x),rng.Next(0,Unit-size.y)),size,theme,rng);
            }
            Show(pixels,width,height,"Cave rock",-3,material,Vector2.zero);
        }

        // 테마에 완성된 벽 타일이 지정되면 같은 격자에 그 타일을 깐다.
        void Tile(CaveLayout map,DungeonThemeData theme,Material material)
        {
            for(int y=0;y<map.H;y++) for(int x=0;x<map.W;)
            {
                if(map.open[x,y]) { x++;continue; }
                int end=x+1;
                while(end<map.W && !map.open[end,y]) end++;
                var tile=new GameObject("Wall tile").AddComponent<SpriteRenderer>();
                tile.transform.SetParent(transform,false);
                tile.transform.localPosition=(map.Center(x,y)+map.Center(end-1,y))/2;
                tile.sprite=theme.wallTile;
                tile.sharedMaterial=material;
                tile.color=theme.lighting;
                tile.sortingOrder=-4;
                tile.drawMode=SpriteDrawMode.Tiled;
                tile.size=new Vector2(end-x,1);
                x=end;
            }
        }

        void Decorate(CaveLayout map,CaveLayout.Prop prop,DungeonThemeData theme,Material material)
        {
            var item=new GameObject("Decoration").AddComponent<SpriteRenderer>();
            item.transform.SetParent(transform,false);
            item.transform.localPosition=map.Center(prop.Cell.x,prop.Cell.y);
            item.sprite=theme.decoration;
            item.sharedMaterial=material;
            item.color=theme.lighting;
            item.sortingOrder=-3;
        }

        // 작은 장식을 충돌 없이 바닥에만 그린다.
        static void Paint(Color32[] pixels,int stride,CaveProp kind,Vector2Int at,Vector2Int size,DungeonThemeData theme,System.Random rng)
        {
            Color stone=new Color(.44f,.42f,.44f)*theme.lighting,accent=theme.terrain.accent;
            int w=size.x,h=size.y,salt=rng.Next(1000);
            float cx=(w-1)/2f;
            void Put(int x,int y,Color c,float k)
            {
                if(x<0 || y<0 || x>=w || y>=h) return;
                c.a=1;
                pixels[(at.y+y)*stride+at.x+x]=Shade(c,k);
            }
            for(int y=0;y<h;y++) for(int x=0;x<w;x++)
            {
                float u=(x-cx)/(w*.5f),v=y/(float)(h-1);
                float grain=((x*31+y*17+salt)%7-3)*.025f;

                switch(kind)
                {
                    case CaveProp.Rock:
                        float r=u*u+(v-.45f)*(v-.45f)*3.4f;
                        if(r<1) Put(x,y,stone,(r>.82f?.5f:.75f+v*.6f-u*.18f)+grain);
                        break;
                    case CaveProp.Pillar:
                        bool cap=v>.82f || v<.16f;
                        if(Mathf.Abs(u)<(cap?.96f:.74f))
                            Put(x,y,stone,(cap?1.35f:1.05f)-Mathf.Abs(u+.25f)*.55f+(!cap && x%4==0?-.22f:0)+(y%7==0?-.15f:0)+grain);
                        break;
                    case CaveProp.Crystal:
                        // 높이가 다른 세 줄기의 결정
                        for(int s=0;s<3;s++)
                        {
                            float offset=(s-1)*.55f,height=s==1?1f:.62f+(salt+s)%3*.08f,half=.36f*(1-v/height);
                            if(v>=height || Mathf.Abs(u-offset)>half+.06f) continue;
                            Put(x,y,accent,(u-offset<-.02f?1.25f:.72f)*(Mathf.Abs(u-offset)>half-.05f?.7f:1)+grain);
                        }
                        break;
                    case CaveProp.Mushroom:
                        if(v<.55f && Mathf.Abs(u)<.24f) Put(x,y,new Color(.78f,.72f,.62f)*theme.lighting,.95f-u*.8f+grain);
                        float dome=(v-.42f)/.58f;
                        if(dome>=0 && u*u+dome*dome<1)
                            Put(x,y,accent,(dome<.18f?.55f:.8f+dome*.4f)+((x*5+y*3+salt)%11==0?.45f:0));
                        break;
                }
            }
        }

        void OnDestroy()
        {
            if(sprite) Destroy(sprite);
            if(texture) Destroy(texture);
        }
    }
}
