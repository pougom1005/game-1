using UnityEngine;

namespace DarkFantasy
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class TownOccluder : MonoBehaviour
    {
        public Sprite source;
        public Rect region;
        public Vector2[] outline;
        [Tooltip("물체마다 다른 번호를 빨강에 적은 그림. 있으면 윤곽 대신 이 번호의 자리만 남긴다.")] public Texture2D parts;
        public int part;
        [Tooltip("조각의 아래 끝에서 물체의 발밑까지(원화 픽셀). 공중에 걸린 깃발처럼 발밑이 더 아래일 때 쓴다.")] public int foot;
        Sprite slice;
        Texture2D masked;

        // 각 높이의 좌우 윤곽 사이만 남겨 원화의 지붕과 소품을 독립적으로 정렬한다.
        void Awake()
        {
            int w=(int)region.width,h=(int)region.height;
            var pixels=source.texture.GetPixels((int)region.x,(int)region.y,w,h);
            if(parts)
            {
                var ids=parts.GetPixels((int)region.x,(int)region.y,w,h);
                for(int i=0;i<ids.Length;i++) if(Mathf.RoundToInt(ids[i].r*255)!=part) pixels[i].a=0;
            }
            else for(int i=0;i<outline.Length-2;i+=2)
            {
                int top=(int)outline[i].y,bottom=(int)outline[i+2].y;
                for(int y=bottom;y<top;y++)
                {
                    float t=(top-y-.5f)/(top-bottom);
                    float left=Mathf.Lerp(outline[i].x,outline[i+2].x,t);
                    float right=Mathf.Lerp(outline[i+1].x,outline[i+3].x,t);
                    for(int x=0;x<w;x++) if(x<left || x>=right) pixels[y*w+x].a=0;
                }
            }
            masked=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=source.texture.filterMode,wrapMode=TextureWrapMode.Clamp};
            masked.SetPixels(pixels);masked.Apply(false,true);
            slice=Sprite.Create(masked,new Rect(0,0,w,h),Vector2.one*.5f,source.pixelsPerUnit,0,SpriteMeshType.FullRect);
            GetComponent<SpriteRenderer>().sprite=slice;
        }
        void OnDestroy()
        {
            if(slice) Destroy(slice);
            if(masked) Destroy(masked);
        }
    }
}
