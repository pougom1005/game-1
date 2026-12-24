using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using DarkFantasy.Data;

namespace DarkFantasy
{
    // 획득 대기 중인 새 아이템, 교체 대상, 교체 전후의 시너지를 한 화면에서 비교한다.
    // 가방이 열려 있는 동안 캐릭터 정보와 시너지 목록 자리에 겹쳐 표시하고 슬롯은 그대로 쓴다.
    public sealed partial class InventoryBagView
    {
        sealed class TradeCard
        {
            public Image frame,icon;
            public Text heading,title,body;
        }
        GameObject trade;
        TradeCard fresh,current;
        Text change;

        void BuildTrade()
        {
            var root=new GameObject("Trade",typeof(RectTransform)).GetComponent<RectTransform>();
            Place(root,window,0,0,WindowWidth,1010);
            trade=root.gameObject;
            TradeCard Build(string name,string heading,float y,Color tint)
            {
                var card=new TradeCard{frame=Plate(root,name,22,y,402,440,tint)};
                var at=card.frame.transform;
                Plate(at,"Fill",3,3,396,434,panelInk);
                card.heading=Label(at,heading,18,8,366,38,23);
                card.heading.color=tint;
                card.icon=Plate(at,"Item",18,52,68,68,Color.white);
                card.icon.preserveAspect=true;
                card.title=Label(at,"",98,46,290,82,22);
                card.body=Label(at,"",18,128,368,300,20);
                card.body.alignment=TextAnchor.UpperLeft;
                card.body.resizeTextForBestFit=true;card.body.resizeTextMinSize=13;card.body.resizeTextMaxSize=20;
                return card;
            }
            // 뒤에 있는 캐릭터 정보가 두 카드 사이로 비치지 않게 가린다.
            Plate(root,"Back",22,86,402,894,new Color32(15,14,20,255));
            fresh=Build("Incoming item","획득 대기",86,cyan);
            current=Build("Replaced item","교체 대상",540,gold);
            var panel=Plate(root,"Synergy change",SideX,86,432,894,panelInk);
            Label(panel.transform,"시너지 변화",26,15,375,54,26).color=gold;
            change=Label(panel.transform,"",26,78,384,800,21);
            change.alignment=TextAnchor.UpperLeft;
            change.resizeTextForBestFit=true;change.resizeTextMinSize=13;change.resizeTextMaxSize=21;
            trade.SetActive(false);
        }

        void ShowTrade(SharedItemData candidate,SharedSlots.Entry entry,int selected)
        {
            trade.SetActive(candidate);
            if(!candidate) return;
            static void Fill(TradeCard to,Card from)
            {
                to.icon.sprite=from.icon.sprite;
                to.icon.enabled=to.icon.sprite;
                to.title.color=from.category.color;
                to.title.text=from.title.text+"\n"+from.category.text;
                to.body.text=Body(from);
            }
            Fill(fresh,incoming);
            Fill(current,equipped);

            if(entry==null)
            {
                current.title.text=selected>=0?"빈 칸":"";
                current.title.color=Color.white;
                current.body.text=selected<0?"":SharedSlots.IsEquipped(selected)?"기존 아이템을 잃지 않고 새 아이템을 장착합니다.":
                    "기존 아이템을 잃지 않고 새 아이템을 보관합니다.\n보관 중에는 효과와 시너지가 적용되지 않습니다.";
            }
            change.text=SynergyChange(candidate,selected);
        }

        // 확정한 뒤의 장착 목록으로 태그를 실제 규칙 그대로 다시 센다. 같은 스킬은 종류당 한 번만 집계된다.
        TagCounter After(SharedItemData candidate,int selected,out bool worn)
        {
            var items=new SharedItemData[SharedSlots.EquippedCapacity];
            for(int i=0;i<items.Length;i++) items[i]=inventory.Slots[i]?.Item;
            worn=SharedSlots.IsEquipped(selected);
            if(worn) items[selected]=candidate;
            var count=new TagCounter();
            count.Recount(items.Where(x=>x).Cast<ItemData>().Prepend(gear.Equipped).Append(inventory.Pet.Equipped).Where(x=>x));
            return count;
        }

        string SynergyChange(SharedItemData candidate,int selected)
        {
            var synergy=inventory.Synergies;
            if(!synergy || selected<0) return "";
            var after=After(candidate,selected,out bool worn);
            var text=new StringBuilder();
            if(!worn) text.Append("<color=#B8B0C4>보관하는 아이템은 시너지를 제공하지 않습니다.</color>\n\n");
            var kept=new StringBuilder();
            bool any=false;
            static string Tier(SynergyTierData t)=>t==null?"비활성":t.tier+"단계";
            for(int key=0;key<TagCounter.Kinds;key++)
            {
                int old=synergy.Tags.Count(key),now=after.Count(key);
                var data=synergy.Definition(key);
                var from=synergy.Current(key);
                var to=data?data.At(now,after.Raised(key)):null;
                if(old==now && from==to)
                {
                    if(SynergyController.Shown(from,now)) kept.Append("\n").Append(data.displayName).Append("   ").Append(Tier(from));
                    continue;
                }
                any=true;
                text.Append(now>old || now==old && (to?.tier??0)>(from?.tier??0)?"<color=#86E08A>▲ ":"<color=#F08070>▼ ").Append(data?data.displayName:names[key])
                    .Append($"   {old} → {now}개</color>\n");
                if(from==to) { text.Append("    ").Append(Tier(to)).Append(" 유지\n\n");continue; }
                text.Append("    ").Append(Tier(from)).Append(" → ").Append(Tier(to)).Append('\n');
                if(from!=null) text.Append("    전   ").Append(SynergyDebugPanel.Describe(data,from)).Append('\n');
                if(to!=null) text.Append("    후   ").Append(SynergyDebugPanel.Describe(data,to)).Append('\n');
                text.Append('\n');
            }
            if(!any) text.Append("변화가 없습니다.\n\n");
            if(kept.Length>0) text.Append("<color=#B8B0C4>그대로 유지</color>").Append(kept);
            return text.ToString();
        }
    }
}
