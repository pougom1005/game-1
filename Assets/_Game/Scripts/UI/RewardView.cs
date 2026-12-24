using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    // 마을과 같은 팝업 프레임 및 가방의 공용 카드 프리팹을 사용한다.
    // 장착과 보관 칸이 모두 찼을 때의 교체와 포기는 가방의 획득 대기 화면(InventoryRewards)에서 처리한다.
    internal sealed partial class TownView
    {
        internal void ReleaseRewards()
        {
            if (root) UnityEngine.Object.Destroy(root.gameObject);
            if (font) UnityEngine.Object.Destroy(font);
        }

        internal void ShowRewards(RewardController controller,LabyrinthManager manager,string notice)
        {
            var offer=controller.Current;
            var economy=manager.Run.Economy;
            var rules=economy.Data;
            bool chest=offer.Source==ItemSource.Chest;
            Frame(offer.Title,null,offer.IsLevel ? null : controller.Close);
            if(offer.Merchant)
            {
                Label(panel,"장착 및 보관 스킬을 골라 같은 수만큼 교환하세요.    ·    무료    ·    1회",52,115,1000,56,22,paper);
                for(int i=0;i<manager.player.Slots.Capacity;i++)
                {
                    var entry=manager.player.Slots[i];
                    if(entry?.Skill==null) continue;
                    var card=UnityEngine.Object.Instantiate(rules.slotPrefab,panel,false);
                    var slot=(RectTransform)card.transform;
                    Pin(slot,Vector2.up,62+112*(i%9),-177-158*(i/9));
                    slot.sizeDelta=new Vector2(100,138);
                    card.caption.font=font;
                    card.ShowItem(entry.Item,controller.chosen.Contains(entry),!SharedSlots.IsEquipped(i));
                    card.Click=()=>controller.Toggle(entry);
                }
                Label(panel,notice,60,665,600,45,22,dim);
                Button($"{controller.chosen.Count}장 교환 확정",720,660,330,controller.Confirm,controller.chosen.Count>0);
                return;
            }
            string subtitle=offer.IsLevel ? $"미궁 Lv. {offer.Level-1}    →    Lv. {offer.Level}       스킬 하나를 선택하세요" :
                chest ? $"유물 {offer.Items.Count}개     ·     미수령 {offer.Remaining}개" :
                offer.IsImp ? "구해 준 보답으로 스페셜 유물을 보여 줄게!" : "여행자의 물품";
            Label(panel,subtitle,52,119,760,47,24,paper);
            if (!offer.IsLevel) Label(panel,$"{manager.Run.Gold:N0} 골드",787,119,274,47,25,gold,TextAnchor.MiddleRight);
            int count=offer.Items.Count;
            int spacing=count<=3 ? 220 : 169;
            for (int i=0;i<count;i++)
            {
                var item=offer.Items[i];
                int index=i;
                int center=560+(2*i-count+1)*spacing/2;
                var cell=UnityEngine.Object.Instantiate(rules.slotPrefab,panel,false);
                var rect=(RectTransform)cell.transform;
                // 상자는 카드 아래에 이름, 등급, 수령 버튼을 놓으므로 아이콘 중심의 정사각 카드로 줄인다.
                Pin(rect,Vector2.up,center-(chest?68:72),chest?-174:-186);
                rect.sizeDelta=new Vector2(100,chest?100:138);
                rect.localScale=Vector3.one*(chest?1.36f:1.44f);
                cell.caption.font=font;
                // 흐리게 그리는 처리된 유물에는 선택 테두리 색이 비치지 않게 한다.
                cell.ShowItem(item,controller.Selected==index && !(chest && offer.Sold(i)));
                cell.Click=()=>controller.Select(index);
                string status=offer.Waived(i) ? "포기 완료" : offer.Sold(i) ? (chest?"수령 완료":"품절") :
                    !economy.Available(offer,i) ? "획득 불가" :
                    offer.IsShop ? $"{rules.Price(item):N0} 골드" : "";
                if (offer.Sold(i)) cell.gameObject.AddComponent<CanvasGroup>().alpha=.4f;
                if (chest && item is RelicData reward)
                {
                    bool settled=offer.Sold(i);
                    Label(panel,item.displayName,center-80,314,160,34,21,settled?dim:paper,TextAnchor.MiddleCenter);
                    Label(panel,ItemStyleData.NameOf(reward.rarity),center-80,346,160,28,19,rules.slotPrefab.style.Tint(reward.rarity),TextAnchor.MiddleCenter);
                    if (settled) Label(panel,status,center-79,382,158,42,21,gold,TextAnchor.MiddleCenter);
                    else Button(status.Length>0?status:"수령",center-64,382,128,()=>controller.Claim(index),status.Length==0,true,42);
                }
                else Label(panel,status,center-79,388,158,42,21,gold,TextAnchor.MiddleCenter);
            }
            if (count==0) Label(panel,"획득 가능한 아이템이 없습니다.",55,250,1010,60,26,dim,TextAnchor.MiddleCenter);
            Box(panel,46,434,1028,2,edge);
            int selection=controller.Selected;
            if (selection>=0 && selection<count)
            {
                var item=offer.Items[selection];
                var relic=item as RelicData;
                var title=relic ? item.displayName+"    ·    "+ItemStyleData.NameOf(relic.rarity) : item.displayName;
                Label(panel,title,55,452,500,48,27,relic?rules.slotPrefab.style.Tint(relic.rarity):gold);
                Label(panel,InventoryBagView.Tags(item),555,452,500,48,22,dim,TextAnchor.MiddleRight);
                string text=item.description;
                if (item is CommonSkillData skill)
                {
                    float damage=DamageCalculator.Preview(manager.player.Damage(skill,null));
                    text=$"피해  {skill.baseDamage:g} → {damage:0.##}      쿨타임  {skill.cooldownSeconds:g} → {manager.player.Cooldown(skill):0.##}초\n"+text;
                }
                else if (relic && InventoryBagView.Numbers(relic) is { Length: >0 } numbers) text+="\n"+numbers;
                Label(panel,text,55,504,1000,88,23,paper);
            }
            if (notice.Length==0 && offer.Missing>0) notice=$"후보 부족   ·   {offer.Missing}개 제외";
            if (notice.Length==0 && chest && !offer.Complete && manager.player.Slots.Free==0) notice="장착과 보관 칸이 모두 찼습니다. 수령하면 소지품을 열어 교체하거나 포기합니다.";
            Label(panel,notice,55,597,1005,42,20,dim);

            if (offer.IsLevel)
            {
                // 포기는 스킬을 고르지 않아도 가능하다. 교환을 직접 고를 때만 빈 칸이 있어도 가방을 연다.
                var bag=manager.player.Slots;
                bool chosen=economy.CanReceive(offer,selection);
                if (notice.Length==0)
                    Label(panel,bag.FirstEmpty(false)>=0 ? $"빈 장착 칸 {SharedSlots.EquippedCapacity-bag.EquippedUsed}칸   ·   획득하면 바로 장착됩니다." :
                        bag.Free>0 ? $"장착 칸이 가득 차 보관함에 넣습니다.   ·   빈 보관 칸 {bag.Free}칸" :
                        "장착과 보관 칸이 모두 찼습니다. 획득을 누르면 소지품이 열립니다.",55,597,1005,42,20,dim);
                Button("획득 포기",53,663,300,controller.Decline);
                Button("기존 아이템과 교환",409,663,300,controller.Exchange,chosen && bag.Used>0);
                Button("획득",765,663,300,controller.Confirm,chosen,true);
                return;
            }
            string action=chest ? "전부 수령" : "구매";
            if (!offer.IsImp) Button($"리롤   {offer.Rules.refreshCost} 골드    ·    남은 횟수 {rules.maxRefreshes-offer.Refreshes}",53,663,454,controller.Refresh,economy.CanRefresh(offer));
            Button(action,749,663,316,controller.Confirm,chest ? count>0 : economy.CanReceive(offer,selection),true);
        }
    }
}
