using System.Linq;
using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    // 펫 창. 위에서 고르고 아래에서 효과를 확인한 뒤 데려간다.
    internal sealed partial class TownView
    {
        PetData petPick;

        public void Pets(TownController town)
        {
            Frame("펫",null,town.Close);
            Label(panel,"한 마리만 데려갈 수 있으며, 미궁에 들어간 뒤에는 바꿀 수 없습니다.",50,122,740,50,22,dim);
            if (town.Opened) Button("미궁 입구로",790,116,276,town.ClosePets);
            var list=Campaign.Rules.pets.Where(x=>x).ToArray();
            if (list.Length==0) { Label(panel,"등록된 펫이 없습니다.",50,245,920,80,28,paper); return; }
            if (!petPick || !list.Contains(petPick)) petPick=Campaign.Pet?Campaign.Pet:list[0];
            for (int i=0;i<list.Length && i<10;i++)
            {
                var pet=list[i];
                int x=50+i%5*205,y=186+i/5*160;
                bool taken=pet==Campaign.Pet;
                if (pet==petPick || taken) Box(panel,x-3,y-3,201,156,pet==petPick?gold:edge);
                Button("",x,y,195,()=>{petPick=pet;Pets(town);},true,pet==petPick,150);
                Icon(pet.icon,x+53,y+10,88);
                Label(panel,(taken?"✓ ":"")+pet.displayName,x+6,y+104,183,38,22,taken?gold:Campaign.Owns(pet)?paper:dim,TextAnchor.MiddleCenter);
            }
            Icon(petPick.icon,60,524,104);
            Label(panel,petPick.displayName,190,512,500,44,30,gold);
            Label(panel,petPick.description,190,556,870,34,22,paper);
            Label(panel,$"제공 태그    {InventoryBagView.Tags(petPick)} +1개",190,592,870,32,21,paper);
            Label(panel,$"공격력의 {petPick.attackCoefficient:P0}   ·   {petPick.interval:0.##}초마다 공격   ·   사거리 {petPick.range:0.#}",190,624,870,32,21,dim);
            bool active=petPick==Campaign.Pet;
            if (Campaign.Pet) Button("펫 없이 다니기",50,692,300,()=>Campaign.ChoosePet(null));
            if (!Campaign.Owns(petPick))
                Button($"해금  {petPick.unlockPrice:N0} 다이아",730,692,340,()=>Campaign.UnlockPet(petPick),Campaign.Record.diamonds>=petPick.unlockPrice,true);
            else Button(active?"함께하는 중":"데려가기",730,692,340,()=>Campaign.ChoosePet(petPick),!active,!active);
        }
    }
}
