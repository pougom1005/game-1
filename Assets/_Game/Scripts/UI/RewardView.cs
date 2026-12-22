using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    // 마을과 같은 팝업 프레임 및 가방의 공용 카드 프리팹을 사용한다.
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
                for(int i=0;i<18;i++)
                {
                    var entry=manager.player.Slots[i];
                    if(entry?.Skill==null) continue;
                    var card=UnityEngine.Object.Instantiate(rules.slotPrefab,panel,false);
                    Pin((RectTransform)card.transform,Vector2.up,71+166*(i%6),-177-150*(i/6));
                    card.caption.font=font;
                    card.ShowItem(entry.Item,controller.chosen.Contains(entry),i>=12);
                    card.Click=()=>controller.Toggle(entry);
                }
                Label(panel,notice,60,665,600,45,22,dim);
                Button($"{controller.chosen.Count}장 교환 확정",720,660,330,controller.Confirm,controller.chosen.Count>0);
                return;
            }
            string subtitle=offer.IsLevel ? $"미궁 Lv. {offer.Level-1}    →    Lv. {offer.Level}       스킬 하나를 선택하세요" :
                chest ? $"유물 {offer.Items.Count}개     ·     미수령 {offer.Remaining}개" : "여행자의 물품";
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
                Pin(rect,Vector2.up,center-72,-186);
                rect.sizeDelta=new Vector2(100,138);
                rect.localScale=Vector3.one*1.44f;
                cell.caption.font=font;
                cell.ShowItem(item,controller.Selected==index);
                cell.Click=()=>controller.Select(index);
                string status=offer.Sold(i) ? (chest?"수령 완료":"품절") :
                    !economy.Available(offer,i) ? "획득 불가" :
                    offer.IsShop ? $"{rules.Price(item):N0} 골드" : "";
                if (offer.Sold(i)) cell.gameObject.AddComponent<CanvasGroup>().alpha=.4f;
                Label(panel,status,center-79,388,158,42,21,gold,TextAnchor.MiddleCenter);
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
                Label(panel,text,55,504,1000,88,23,paper);
            }
            if (notice.Length==0 && offer.Missing>0) notice=$"후보 부족   ·   {offer.Missing}개 제외";
            if (notice.Length==0 && offer.Claiming && !offer.Complete) notice="가방이 가득 찼습니다. 수령을 계속하려면 교체할 아이템을 선택하세요.";
            Label(panel,notice,55,597,1005,42,20,dim);
            if (!offer.IsLevel)
            {
                int remaining=rules.maxRefreshes-offer.Refreshes;
                Button($"리롤   {offer.Rules.refreshCost} 골드    ·    남은 횟수 {remaining}",53,663,454,controller.Refresh,economy.CanRefresh(offer));
            }
            string action=chest ? (offer.Claiming?"수령 계속":"전부 수령") : offer.IsLevel?"획득":"구매";
            Button(action,749,663,316,controller.Confirm,chest ? count>0 : economy.CanReceive(offer,selection),true);
        }
    }
}
