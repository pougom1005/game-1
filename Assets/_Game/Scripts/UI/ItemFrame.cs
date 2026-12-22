using UnityEngine;
using UnityEngine.UI;
using DarkFantasy.Data;

namespace DarkFantasy
{
    // 카드 장식과 유물 테두리는 선택·호버용 외곽선과 별도 메시로 그린다.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ItemFrame : MaskableGraphic
    {
        ItemStyleData style;
        bool skill, glow;
        public void Bind(ItemStyleData palette,SharedItemData item)
        {
            style=palette;
            skill=item is CommonSkillData;
            var relic=item as RelicData;
            glow=relic && relic.rarity==RelicRarity.Legendary && style.legendaryGlow;
            color=item is CommonSkillData data ? style.Tint(data.CardElement) :
                relic ? style.Tint(relic.rarity) : Color.clear;
            enabled=item;
            SetVerticesDirty();
        }

        static void Quad(VertexHelper v,float x,float y,float w,float h,Color c)
        {
            int n=v.currentVertCount;
            v.AddVert(new Vector3(x,y),c,Vector2.zero);
            v.AddVert(new Vector3(x,y+h),c,Vector2.zero);
            v.AddVert(new Vector3(x+w,y+h),c,Vector2.zero);
            v.AddVert(new Vector3(x+w,y),c,Vector2.zero);
            v.AddTriangle(n,n+1,n+2);
            v.AddTriangle(n,n+2,n+3);
        }

        static void Edge(VertexHelper v, Rect r,float t,Color c)
        {
            Quad(v,r.x,r.y,r.width,t,c);
            Quad(v,r.x,r.yMax-t,r.width,t,c);
            Quad(v,r.x,r.y+t,t,r.height-2*t,c);
            Quad(v,r.xMax-t,r.y+t,t,r.height-2*t,c);
        }

        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            if (!style) return;
            var r=rectTransform.rect;
            if (!skill)
            {
                float size=Mathf.Min(r.width,r.height)-14;
                var box=new Rect(r.center-Vector2.one*size*.5f,Vector2.one*size);
                if (glow)
                    for (int i=1;i<=5;i++)
                    {
                        Color light=color;
                        light.a=style.glowStrength*(6-i)/5f;
                        Edge(v,new Rect(box.position-Vector2.one*i,box.size+Vector2.one*(2*i)),1,light);
                    }
                Edge(v,box,style.relicBorder,color);
                return;
            }

            var card=new Rect(r.position+Vector2.one*4,r.size-Vector2.one*8);
            Quad(v,card.x,card.y,card.width,card.height,new Color32(23,26,36,255));
            Quad(v,card.x,card.yMax-27,card.width,27,new Color32(52,42,37,255));
            Quad(v,card.x,card.y,card.width,28,new Color32(15,15,23,255));
            Edge(v,card,style.cardBorder,color);
            Quad(v,card.x+6,card.y+28,card.width-12,1,color);
            Quad(v,card.x+6,card.yMax-27,card.width-12,1,color);
            Color corner=Color.Lerp(color,Color.white,.32f);
            for (int i=0;i<4;i++)
            {
                float x=(i&1)==0?card.x:card.xMax-4;
                float y=i<2?card.y:card.yMax-4;
                Quad(v,x,y,4,4,corner);
                Quad(v,x+((i&1)==0?4:-6),y+1,6,2,corner);
                Quad(v,x+1,y+(i<2?4:-6),2,6,corner);
            }
        }
    }
}
