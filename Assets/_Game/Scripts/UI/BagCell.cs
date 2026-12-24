using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using DarkFantasy.Data;

namespace DarkFantasy
{
    public sealed class BagCell : MonoBehaviour, IPointerDownHandler, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler,
        IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Image rim, surface, icon;
        public Text caption, badge;
        [Header("공용 아이템 슬롯")]
        public ItemStyleData style;
        public ItemFrame frame;
        public RectTransform tagStrip;
        public System.Action Click, Hover, Leave;
        internal InventoryBagView Bag;
        internal int Index;
        bool selected, hovered, stored;
        Color baseColor;

        public void Paint(Sprite sprite,string title,string type,Color accent,bool chosen,bool inStorage=false)
        {
            stored = inStorage;
            icon.color = stored ? new Color32(170,170,180,255) : Color.white;
            icon.enabled = sprite;
            icon.sprite = sprite;
            caption.text = title;
            badge.text = type;
            badge.color = accent;
            selected = chosen;
            baseColor = string.IsNullOrEmpty(title) ? new Color32(19,18,23,255) : new Color32(39,37,45,255);
            Tint();
        }

        // 구매나 획득은 호출부에서 처리하고 이 프리팹은 표시와 클릭만 전달한다.
        public void ShowItem(SharedItemData item,bool chosen=false,bool inStorage=false)
        {
            bool card=item is CommonSkillData;
            Paint(item ? item.icon : null,card ? item.displayName : "","",Color.white,chosen,inStorage);
            icon.color=Color.white;
            icon.preserveAspect=true;
            caption.gameObject.SetActive(card);
            frame.Bind(style,item);
            var art=icon.rectTransform;
            // Image의 비율 보정 기준을 중앙에 둬서 세로 여백을 균등하게 나눈다.
            art.pivot=Vector2.one*.5f;
            art.anchorMin=card ? new Vector2(.18f,.29f) : new Vector2(.16f,.17f);
            art.anchorMax=Vector2.one-art.anchorMin;
            art.offsetMin=art.offsetMax=Vector2.zero;
            tagStrip.gameObject.SetActive(card);
            if (card) DrawTags(TagCounter.Mask(item.tags));
        }

        void DrawTags(int mask)
        {
            int used=0;
            for (int key=0;key<TagCounter.Kinds && key<style.tagIcons.Length;key++)
            {
                if ((mask & (1<<key))==0 || !style.tagIcons[key]) continue;
                Image image;
                if (used==tagStrip.childCount)
                {
                    image=new GameObject("Tag",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                    image.transform.SetParent(tagStrip,false);
                    image.preserveAspect=true;
                    image.raycastTarget=false;
                }
                else image=tagStrip.GetChild(used).GetComponent<Image>();
                image.sprite=style.tagIcons[key];
                used++;
            }
            for (int i=0;i<tagStrip.childCount;i++)
            {
                var rect=(RectTransform)tagStrip.GetChild(i);
                rect.gameObject.SetActive(i<used);
                if (i>=used) continue;
                float width=Mathf.Min(.28f,1f/used);
                float x=.5f+(i-used*.5f)*width;
                rect.anchorMin=new Vector2(x,0);
                rect.anchorMax=new Vector2(x+width,1);
                rect.offsetMin=rect.offsetMax=Vector2.zero;
            }
        }

        // 배경은 투명하게 두고 올리거나 골랐을 때 테두리만 그린다. 투명한 바깥 판은 클릭 판정으로 남는다.
        Image[] edges;
        public void MakeClear()
        {
            surface.enabled = false;
            edges = new Image[4];
            for (int i=0;i<4;i++)
            {
                var edge=edges[i]=new GameObject("Edge",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                edge.raycastTarget=false;
                var rect=edge.rectTransform;
                rect.SetParent(transform,false);
                bool level=i<2;
                float side=i%2;
                rect.anchorMin=level ? new Vector2(0,side) : new Vector2(side,0);
                rect.anchorMax=level ? new Vector2(1,side) : new Vector2(side,1);
                rect.pivot=level ? new Vector2(.5f,side) : new Vector2(side,.5f);
                rect.sizeDelta=level ? new Vector2(0,3) : new Vector2(3,0);
                rect.anchoredPosition=Vector2.zero;
            }
            Tint();
        }

        void Tint()
        {
            rim.color = selected ? new Color32(251,200,100,255) :
                hovered ? new Color32(226,205,166,255) :
                stored ? new Color32(76,76,86,255) : new Color32(131,102,59,255);
            if (edges != null)
            {
                foreach (var edge in edges)
                {
                    edge.enabled = selected || hovered;
                    edge.color = rim.color;
                }
                rim.color = Color.clear;
                return;
            }
            if (frame)
            {
                if (!selected && !hovered) rim.color = new Color32(60,56,62,255);
                surface.color = stored ? new Color32(17,17,22,255) : new Color32(35,32,38,255);
                return;
            }
            surface.color = selected ? new Color32(63,49,36,255) : hovered ? new Color32(52,49,59,255) : baseColor;
        }

        void OnDisable() => hovered = false;
        public void OnPointerEnter(PointerEventData e) { hovered = true; Tint(); Hover?.Invoke(); }
        public void OnPointerExit(PointerEventData e) { hovered = false; Tint(); Leave?.Invoke(); }
        float pressed;
        public void OnPointerDown(PointerEventData e) => pressed=Time.unscaledTime;
        public void OnBeginDrag(PointerEventData e)
        {
            if (!Bag || e.button!=PointerEventData.InputButton.Left) return;
            e.eligibleForClick=false;
            if(Time.unscaledTime-pressed>=Bag.Hold) Bag.StartDrag(Index,e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (!Bag || Time.unscaledTime-pressed<Bag.Hold) return;
            Bag.StartDrag(Index,e);
            Bag.FollowDrag(Index,e);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (Bag) Bag.ReleaseDrag(Index,e);
        }

        public void OnPointerClick(PointerEventData e)
        {
            if ((!Bag || Time.unscaledTime-pressed<Bag.holdSeconds) && !e.dragging && e.button == PointerEventData.InputButton.Left) Click?.Invoke();
        }
    }
}
