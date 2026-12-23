using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using DarkFantasy.Data;

namespace DarkFantasy
{
    // 획득 대기 목록의 한 줄. 아이템을 따로 갖지 않고 보상 번호만 가리키므로 데이터와 어긋나지 않는다.
    // 움직이지 않고 떼면 클릭, 움직이면 드래그로 처리하며 둘이 함께 실행되지 않는다. 휠은 상위 ScrollRect가 받는다.
    public sealed class BagRow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler,
        IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        internal InventoryBagView Bag;
        public int Index { get; private set; }
        public Image rim, surface, mark;
        public BagCell card;
        public Text title, kind, state;

        public Button claim;
        internal System.Action<int> Click;
        bool selected, hovered, stored;

        static readonly Color32 worn=new(120,88,40,255), kept=new(58,58,70,255);


        // 받거나 버린 보상은 흐리게 남기고 버튼을 숨긴다.
        internal void ShowReward(SharedItemData item,int index,bool chosen,bool settled,bool available,string status)
        {
            Fill(item,index,chosen,settled);
            state.text=status;
            claim.gameObject.SetActive(!settled);
            claim.interactable=available;
        }

        void Fill(SharedItemData item,int index,bool chosen,bool dim)
        {
            Index=index;
            selected=chosen;
            stored=dim;
            card.ShowItem(item,false,stored);
            var relic=item as RelicData;
            kind.color=relic ? card.style.Tint(relic.rarity) : card.style.Tint(((CommonSkillData)item).CardElement);
            title.text=item.displayName;
            kind.text=relic ? ItemStyleData.NameOf(relic.rarity) : InventoryBagView.ElementName(((CommonSkillData)item).CardElement)+" 스킬";
            mark.color=stored ? kept : worn;
            title.color=state.color=stored ? new Color32(168,166,178,255) : Color.white;
            Tint();
        }

        void Tint()
        {
            rim.color=selected ? new Color32(251,200,100,255) : hovered ? new Color32(226,205,166,255) : new Color32(60,56,62,255);
            surface.color=stored ? new Color32(19,18,24,255) : new Color32(38,35,45,255);
        }

        void OnDisable() => hovered=false;
        public void OnPointerEnter(PointerEventData e) { hovered=true;Tint(); }
        public void OnPointerExit(PointerEventData e) { hovered=false;Tint(); }

        public void OnBeginDrag(PointerEventData e)
        {
            // 원래 줄로 되돌아와 떼더라도 클릭으로 처리하지 않는다.
            e.eligibleForClick=false;
            if(e.button==PointerEventData.InputButton.Left) Bag.StartDrag(Index,e);
        }
        public void OnDrag(PointerEventData e) => Bag.FollowDrag(Index,e);
        public void OnEndDrag(PointerEventData e) => Bag.ReleaseDrag(Index,e);
        public void OnPointerClick(PointerEventData e)
        {
            if(e.button==PointerEventData.InputButton.Left && !e.dragging) Click?.Invoke(Index);
        }
    }
}
