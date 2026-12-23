using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DarkFantasy.Data;

namespace DarkFantasy
{
    // 장착과 보관 칸이 모두 찼을 때 레벨업 스킬과 상자 유물을 함께 다루는 획득 대기 영역.
    // 가방 왼쪽에 열리고, 상자에 든 유물을 모두 한 목록에 보여 준다. 줄을 칸이나 휴지통으로 끌거나 버튼으로 처리한다.
    // 여기서는 표시와 확인만 하고 실제 획득과 포기는 RewardController가 다시 검사해 처리한다.
    public sealed partial class InventoryBagView
    {
        // 이 값부터는 가방 칸이 아니라 보상의 번호다.
        internal const int RewardIndex=1000;
        // 보상을 처리할 때는 길게 누르지 않아도 바로 끌린다.
        internal float Hold=>owner.Rewards!=null?0:holdSeconds;
        RectTransform desk;
        ScrollRect deskScroll;
        readonly List<BagRow> offers=new();
        RewardOffer draggedOffer,listedOffer;
        BagCell hover;
        // 대기 목록에서 줄을 눌러 상세 창을 열어 둔 상태
        bool inspecting;
        Text deskInfo,deskBody,deskNote,effectText;
        Button giveUp,takeAll;
        GameObject effectPanel;

        void BuildRewards()
        {
            desk=Plate(window,"Rewards",22,86,402,894,panelInk).rectTransform;
            Plate(desk,"Top",0,0,402,4,cyan).raycastTarget=false;
            Label(desk,"획득 대기",20,12,362,46,29).color=cyan;
            deskInfo=Label(desk,"",20,58,362,34,20);
            deskScroll=BuildScroll(desk,102,634);
            deskBody=Label(desk,"",20,226,362,500,20);
            deskNote=Label(desk,"",20,742,362,76,20);
            deskNote.color=gold;
            deskBody.alignment=TextAnchor.UpperLeft;
            foreach(var t in new[]{deskBody,deskNote})
            {
                t.resizeTextForBestFit=true;t.resizeTextMinSize=13;t.resizeTextMaxSize=t.fontSize;
            }
            DeskButton(desk,"돌아가기",18,830,116,50,()=>owner.Rewards.Back());
            giveUp=DeskButton(desk,"포기하기",143,830,116,50,()=>AskGiveUp(owner.Rewards.Current,owner.Rewards.Pending));
            takeAll=DeskButton(desk,"전부 수령",268,830,116,50,()=>owner.Rewards.ClaimAllWaiting());
            desk.gameObject.SetActive(false);
        }

        Button DeskButton(Transform parent,string name,float x,float y,float w,float h,UnityEngine.Events.UnityAction click)
        {
            var image=Plate(parent,name,x,y,w,h,Color.white);
            var b=image.gameObject.AddComponent<Button>();
            b.navigation=new Navigation{mode=Navigation.Mode.None};
            var c=b.colors;
            c.normalColor=c.selectedColor=new Color32(74,66,80,255);
            c.highlightedColor=new Color32(112,66,75,255);
            c.pressedColor=new Color32(40,36,46,255);
            c.disabledColor=new Color32(38,36,43,255);
            c.fadeDuration=0;
            b.colors=c;
            b.onClick.AddListener(()=>{if(!Confirming && !Dragging && owner.Rewards!=null) click();});
            Label(image.transform,name,0,0,w,h,19).alignment=TextAnchor.MiddleCenter;
            return b;
        }

        BagRow OfferRow(int i)
        {
            if(i<offers.Count) return offers[i];
            var row=BuildRow(deskScroll.content);
            row.name="Reward";
            row.gameObject.AddComponent<CanvasGroup>();
            row.claim=DeskButton(row.transform,"수령",276,46,78,36,()=>owner.Rewards.ClaimWaiting(row.Index-RewardIndex));
            row.title.rectTransform.sizeDelta=new Vector2(176,34);
            row.mark.rectTransform.sizeDelta=row.state.rectTransform.sizeDelta=new Vector2(78,28);
            row.state.fontSize=16;
            row.Click=index=>Inspect(index-RewardIndex);
            offers.Add(row);
            return row;
        }

        // 줄을 누르면 상세 창을 열고, 같은 줄을 다시 누르면 닫는다.
        void Inspect(int index)
        {
            var reward=owner.Rewards;
            if(reward==null || Dragging || Confirming || !reward.Listed(index) || reward.Current.Sold(index)) return;
            inspecting=!inspecting || reward.Pending!=index;
            reward.Pick(index);
            Hovering();
        }

        void Watch(BagCell cell)
        {
            cell.Hover=()=>{hover=cell;Hovering();};
            cell.Leave=()=>{if(hover==cell) hover=null;Hovering();};
        }

        // 마우스를 올린 칸의 설명을 먼저 보여 주고, 없으면 누른 보상의 상세 창을 보여 준다. 끄는 중과 확인 중에는 숨긴다.
        void Hovering()
        {
            if(!owner || owner.Rewards==null || !popup) return;
            var entry=hover?inventory.Slots[hover.Index]:null;
            var item=inspecting?Offered(owner.Rewards.Pending):null;
            if(Dragging || Confirming || entry==null && !item) { popup.gameObject.SetActive(false);return; }
            if(entry!=null)
            {
                bool stored=!SharedSlots.IsEquipped(entry.Slot);
                Detail(equipped,entry.Item,entry.Relic,stored?"보관   ·   ":"장착   ·   ",stored);
                ShowPopup(equipped,true,hover);
            }
            else
            {
                Detail(equipped,item,null,"획득 대기   ·   ");
                ShowPopup(equipped,true,null);
            }
        }

        void ClosePopup()
        {
            if(owner.Rewards==null) { owner.CloseDetails();return; }
            inspecting=false;
            Hovering();
        }

        // 아직 처리하지 않은 보상이면 아이템을 돌려준다.
        SharedItemData Offered(int i)=>owner.Rewards!=null && owner.Rewards.Listed(i) && !owner.Rewards.Current.Sold(i)?owner.Rewards.Current.Items[i]:null;

        void ShowRewards()
        {
            var reward=owner.Rewards;
            bool open=reward!=null && reward.Waiting;
            desk.gameObject.SetActive(open);
            close.gameObject.SetActive(reward==null);
            if(!open) { inspecting=false;listedOffer=null;return; }
            var offer=reward.Current;
            if(listedOffer!=offer) { listedOffer=offer;deskScroll.content.anchoredPosition=Vector2.zero; }
            deskInfo.text=offer.IsLevel?$"LEVEL UP   ·   미궁 Lv. {offer.Level}":$"{offer.Title}   ·   남은 유물 {offer.Remaining}개";
            int used=0;
            float y=0;
            for(int i=0;i<offer.Items.Count;i++)
            {
                if(!reward.Listed(i)) continue;
                var item=offer.Items[i];
                var row=OfferRow(used++);
                bool settled=offer.Sold(i),available=reward.Economy.CanReceive(offer,i);
                y+=Arrange(row,deskScroll.content,y,item is CommonSkillData)+8;
                row.mark.rectTransform.anchoredPosition=new Vector2(276,-(settled?32:12));
                row.ShowReward(item,RewardIndex+i,!settled && i==reward.Pending,settled,available,
                    offer.Waived(i)?"포기 완료":settled?"수령 완료":available?"미수령":"획득 불가");
            }
            for(int i=used;i<offers.Count;i++) offers[i].gameObject.SetActive(false);
            deskScroll.content.sizeDelta=new Vector2(RowWidth,Mathf.Max(1,y-8));
            // 레벨업은 고른 스킬 하나만 오므로 남는 자리에 설명을 바로 적는다.
            deskBody.gameObject.SetActive(offer.IsLevel);
            if(offer.IsLevel)
            {
                Detail(incoming,offer.Items[reward.Pending],null,"");
                deskBody.text=Body(incoming,"\n\n");
                incoming.root.SetActive(false);
            }
            takeAll.gameObject.SetActive(!offer.IsLevel);
            giveUp.interactable=Offered(reward.Pending);
            deskNote.text=reward.Notice.Length>0?reward.Notice:inventory.Slots.Free>0?"빈 칸이 있습니다. 수령을 누르거나 원하는 칸으로 끌어 놓으세요.":
                "장착과 보관 칸이 모두 찼습니다. 바꿀 아이템 위로 끌어 놓거나 휴지통에 버리세요.";
            Fade();
            Hovering();
        }

        // 끌고 있는 보상은 원래 자리에서 흐리게 보인다.
        void Fade()
        {
            foreach(var row in offers) row.GetComponent<CanvasGroup>().alpha=draggedOffer!=null && row.Index==dragIndex?.35f:1;
        }

        // 보상을 고른 채 칸을 누르면 끌어 놓은 것과 똑같이 처리한다.
        void ClickSlot(int slot)
        {
            var reward=owner.Rewards;
            if(reward==null) { owner.Select(slot);return; }
            if(!Dragging && Offered(reward.Pending)) DropReward(reward.Current,reward.Pending,slot);
        }

        // 빈 칸이면 바로 넣고, 아이템이 있으면 확인을 거쳐 바꾼다. 확인 전에는 아무 데이터도 바뀌지 않는다.
        void DropReward(RewardOffer offer,int index,int slot)
        {
            var reward=owner.Rewards;
            if(Confirming || reward==null || reward.Current!=offer || !Offered(index)) return;
            var item=offer.Items[index];
            var old=inventory.Slots[slot];
            // 받을 수 없는 보상은 확인 창 없이 이유만 알린다.
            if(old==null || !reward.Economy.CanReceive(offer,index)) { reward.Take(offer,index,slot,old);return; }
            Ask($"{old.Item.displayName}   →   {item.displayName}\n기존 아이템은 사라집니다. 교체하시겠습니까?",
                ()=>reward.Take(offer,index,slot,old),SynergyChange(item,slot));
        }

        void AskGiveUp(RewardOffer offer,int index)
        {
            var reward=owner.Rewards;
            if(Confirming || reward==null || reward.Current!=offer || !Offered(index)) return;
            Ask(offer.Items[index].displayName+(offer.IsLevel?"\n이 스킬의 획득을 포기하시겠습니까?\n이번 레벨업의 선택이 끝납니다.":
                "\n이 보상을 포기하시겠습니까?\n버린 보상은 다시 얻을 수 없습니다."),()=>reward.GiveUp(offer,index));
        }

        // 대기 목록에서 상세 창 바깥을 누르거나 Esc를 누르면 상세 창만 닫는다. 처리했으면 true다.
        bool InspectInput(UnityEngine.InputSystem.Keyboard k)
        {
            if(!inspecting || Dragging) return false;
            if(k.escapeKey.wasPressedThisFrame) { ClosePopup();return true; }
            var m=UnityEngine.InputSystem.Mouse.current;
            if(m==null || !m.leftButton.wasPressedThisFrame) return false;
            bool Hit(Component c)=>RectTransformUtility.RectangleContainsScreenPoint((RectTransform)c.transform,m.position.ReadValue());
            if(!Hit(popup) && !Hit(deskScroll.verticalScrollbar) && !(Hit(deskScroll.viewport) && offers.Exists(r=>r.gameObject.activeSelf && Hit(r))) &&
                !System.Array.Exists(slots,s=>Hit(s))) ClosePopup();
            return false;
        }
    }
}
