using UnityEngine;

namespace DarkFantasy
{
    // 전투 격자와 같은 경계를 사용하며 방마다 작은 픽셀 텍스처 한 장만 만든다.
    public sealed class CaveSurface:MonoBehaviour
    {
        Texture2D texture;
        Sprite sprite;
        public void Draw(CaveLayout layout,int seed,Color tint,Material material)
        {
            const int width=256,height=176;
            var pixels=new Color32[width*height];
            var rng=new System.Random(seed);
            var centers=new Vector2Int[28,20];
            for(int i=0;i<28;i++)
                for(int j=0;j<20;j++) centers[i,j]=new Vector2Int((i-1)*10+rng.Next(2,9),(j-1)*10+rng.Next(2,9));
            bool Solid(int x,int y)
            {
                if(x<0 || x>=width || y<0 || y>=height) return false;
                int a=x-128,b=y-88;
                if((Mathf.Abs(a)>=112 && b>=-16 && b<16) || (Mathf.Abs(b)>=72 && a>=-16 && a<16)) return false;
                if(x<16 || x>=240 || y<16 || y>=160) return true;
                return !layout.open[(x-16)/8,(y-16)/8];
            }
            for(int y=0;y<height;y++)
                for(int x=0;x<width;x++)
                {
                    if(!Solid(x,y)) continue;
                    int best=9999,second=9999;
                    Vector2Int delta=default,center=default;
                    for(int i=x/10;i<=x/10+2;i++)
                        for(int j=y/10;j<=y/10+2;j++)
                        {
                            var v=new Vector2Int(x,y)-centers[i,j];
                            int dist=v.sqrMagnitude;
                            if(dist<best)
                            {
                                second=best;best=dist;delta=v;center=centers[i,j];
                            }
                            else if(dist<second) second=dist;
                        }
                    float value=42+((center.x*373+center.y*137)&31)+delta.y*4-delta.x*2;
                    if(second-best<12) value*=.39f;
                    else if(second-best<27 && delta.y>0) value+=34;
                    if(!Solid(x,y-3)) value*=.58f;
                    if(!Solid(x,y+1)) value+=25;
                    if(!Solid(x,y-1)) value=15;
                    float edge=Mathf.Min(Mathf.Min(x,width-1-x),Mathf.Min(y,height-1-y));
                    value*=Mathf.Clamp01((edge+rng.Next(4))/12f);
                    pixels[y*width+x]=new Color(value/255f,value/255f,(value+11)/255f,1)*tint;
                }
            texture=new Texture2D(width,height,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            texture.SetPixels32(pixels);texture.Apply(false,true);
            sprite=Sprite.Create(texture,new Rect(0,0,width,height),Vector2.one*.5f,16,0,SpriteMeshType.FullRect);
            var layer=new GameObject("Cave rock").AddComponent<SpriteRenderer>();
            layer.transform.SetParent(transform,false);
            layer.sprite=sprite;layer.sharedMaterial=material;layer.sortingOrder=-3;
        }
        void OnDestroy()
        {
            if(sprite) Destroy(sprite);
            if(texture) Destroy(texture);
        }
    }
}
