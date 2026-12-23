using System;
using System.Linq;
using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    internal sealed partial class TownView
    {
        readonly IPurchaseService shop=new MockPurchaseService();
        int tab,itemIndex,row;
        bool showingQuests;
        public void OpenPass(TownController town)
        {
            tab=itemIndex=row=0;
            showingQuests=false;
            Account(town);
        }
        public bool OpenSection(TownController town,FacilityKind kind)
        {
            int section=kind switch
            {
                FacilityKind.Wardrobe=>2,
                FacilityKind.Shop=>3, FacilityKind.Guild=>4, _=>-1
            };
            if(section<0) return false;
            tab=section;
            itemIndex=row=0;
            Account(town);
            return true;
        }
        Schedule period=Schedule.Daily;
        void GuildPanel(TownController town)
        {
            string[] labels={"일일","주간","월간"};
            for(int i=0;i<3;i++)
            {
                var choice=(Schedule)(i+1);
                Button(labels[i],55+154*i,250,145,()=>{period=choice;Account(town);},true,choice==period);
            }
            var state=Campaign.Guild(period);
            var table=Campaign.Rules.guild[(int)period-1];
            int points=table.Points(state);
            string key=state.period;
            var selected=period;
            Label(panel,$"{points} / 100점",540,250,220,60,25,paper);
            Button("일괄 수령",785,250,277,()=>Campaign.ClaimGuild(selected,key));
            string[] goals={"로그인 일수","일반 몬스터 처치","엘리트 처치","보스 처치","미궁 정복"};
            for(int i=0;i<5;i++)
            {
                int index=i,y=325+i*70;
                bool claimed=(state.claimedMask & 1<<index)!=0;
                int need=(i+1)*20;
                string currency=i==4?"다이아":i%2==0?"마석":"각성석";
                Label(panel,$"{goals[i]}   {Math.Min(state.counts[i],table.targets[i])} / {table.targets[i]}    +20점",60,y,410,60,22,paper);
                Label(panel,$"{need}점     {currency} {table.rewards[i]:N0}",505,y,340,60,22,gold);
                Button(claimed?"수령 완료":"수령",855,y,207,()=>Campaign.ClaimGuild(selected,key,index),!claimed && points>=need);
            }
            Label(panel,"한국 시간 오전 6시 초기화   ·   주간 월요일   ·   월간 1일   ·   미수령 보상 자동 지급",55,687,1000,44,20,dim);
        }

        public void Account(TownController town)
        {
            var r=Campaign.Record;
            var rules=Campaign.Rules;
            string[] tabs={"패스","업적","스킨","상점","과제"};
            Frame(tabs[tab],null,town.Close);
            Label(panel,$"다이아  {r.diamonds:N0}      월석  {r.moonstones:N0}      레어 선택권  {r.rareTickets}",56,115,990,52,23,gold);
            for(int i=0;i<tabs.Length;i++)
            {
                int t=i;
                Button(tabs[i],55+i*203,180,194,()=>{tab=t;itemIndex=row=0;Account(town);},true,i==tab);
            }
            void TextRow(string text,int y)=>Label(panel,text,60,y,1000,55,23,paper);
            bool Pages(int count)
            {
                if(count==0){TextRow("등록된 항목이 없습니다.",300);return false;}
                itemIndex=Mathf.Clamp(itemIndex,0,count-1);
                Button("이전",55,655,145,()=>{itemIndex--;row=0;Account(town);},itemIndex>0);
                Button("다음",210,655,145,()=>{itemIndex++;row=0;Account(town);},itemIndex+1<count);
                return true;
            }
            if(tab==0 && Pages(rules.passes.Length))
            {
                var pass=rules.passes[itemIndex];
                var track=r.Track(pass);
                bool active=Campaign.ActivePass==pass;
                string state=track.complete?"완료":track.level==50?"수령 대기":$"{track.xp} / {pass.Required(track.level)} XP";
                TextRow($"{pass.title}    Lv. {track.level} / 50     {state}",265);
                Button(active?"활성 패스":"활성화",800,263,258,()=>Campaign.SelectPass(pass),!active && !track.complete);
                Button(showingQuests?"레벨 보상":"반복 퀘스트",800,337,258,()=>{showingQuests=!showingQuests;Account(town);});
                if(showingQuests)
                {
                    string[] names={"일반 처치","엘리트 처치","보스 처치","상자 개봉","스킬 획득","유물 획득","미궁 정복"};
                    for(int i=0;i<7;i++)
                    {
                        Label(panel,$"{names[i]}    {track.quests[i]} / {pass.targets[i]}    +{pass.experience[i]:N0} XP",
                            55+508*(i%2),403+55*(i/2),500,50,21,paper);
                    }
                    Label(panel,active?"완료 즉시 자동 지급 · 레벨 50에서 종료":"이 패스를 활성화하면 진행됩니다.",450,655,600,60,21,gold);
                    return;
                }
                Button("◀",55,340,96,()=>{row--;Account(town);},row>0);
                Button("▶",390,340,96,()=>{row++;Account(town);},row<49);
                Label(panel,$"레벨 {row+1}",155,340,225,60,25,gold,TextAnchor.MiddleCenter);
                for(int i=0;i<2;i++)
                {
                    bool paid=i==1;
                    int y=418+90*i;
                    var reward=paid?pass.levels[row].premium:pass.levels[row].free;
                    Label(panel,(paid?"프리미엄    ":"무료    ")+reward,55,y,788,62,20,paper);
                    Button(track.claimed.Contains(row+i*50)?"수령 완료":"수령",858,y,200,()=>Campaign.Claim(pass,row,paid),track.CanClaim(pass,row,paid));
                }
                if(!pass.ValidTotals()) Label(panel,"보상표 미완성 · 미배정 재화는 지급 보류",56,585,900,45,20,dim);
                if(!track.premium && MockPurchaseService.Available)
                    Button($"테스트 해금  {PassData.Price:N0}원 · 실제 결제 없음",442,655,617,()=>shop.Request("pass/"+pass.id));
            }
            if(tab==1) Achievements(town,()=>Account(town));
            if(tab==4) GuildPanel(town);
            if(tab==2 && Campaign.Job)
            {
                var list=Campaign.Job.skins;
                Button("기본 외형",370,655,184,()=>Campaign.Dress(null));
                if(!Pages(list.Length)) return;
                var skin=list[itemIndex];
                Icon(skin.sprite,72,290,165);
                ColorUtility.TryParseHtmlString(skin.ColorHex,out var color);
                Label(panel,skin.title+"    "+skin.grade,285,300,670,65,32,color);
                bool owned=r.skins.Contains(skin.id);
                TextRow((owned?"보유 중":skin.grade==SkinGrade.Pass?"패스 전용":"미보유")+"    "+skin.condition,490);
                if(owned) Button("장착",700,655,350,()=>Campaign.Dress(skin),r.Hero(Campaign.Job.id).skin!=skin.id);
                else if(skin.grade!=SkinGrade.Pass)
                {
                    Button($"구매  {skin.Price:N0} {(skin.Moon?"월석":"다이아")}",710,655,350,()=>Campaign.BuySkin(skin),
                        (skin.Moon?r.moonstones:r.diamonds)>=skin.Price);
                    if(skin.grade==SkinGrade.Rare) Button("선택권 사용",710,560,350,()=>Campaign.BuySkin(skin,true),r.rareTickets>0);
                }
            }
            if(tab==3) ShopPanel(town);
        }

        int category;
        void ShopPanel(TownController town)
        {
            var rules=Campaign.Rules;
            var r=Campaign.Record;
            string[] names={"캐릭터","다이아","월석"};
            for(int i=0;i<3;i++)
            {
                int next=i;
                Button(names[i],55+i*339,252,330,()=>{category=next;itemIndex=0;Account(town);},true,i==category);
            }
            if(category==0)
            {
                var available=rules.classes.Where(x=>x.job && x.job.exclusiveWeapons.Any(w=>Campaign.Valid(x.job,w))).ToArray();
                if(available.Length==0) return;
                itemIndex=Mathf.Clamp(itemIndex,0,available.Length-1);
                var job=available[itemIndex].job;
                Icon(job.icon,70,360,143);
                Label(panel,job.displayName,245,355,760,60,30,paper);
                Label(panel,job.description,245,415,760,135,24,dim);
                bool owned=r.Hero(job.id).owned;
                Button("이전",55,650,140,()=>{itemIndex--;Account(town);},itemIndex>0);
                Button("다음",210,650,140,()=>{itemIndex++;Account(town);},itemIndex+1<available.Length);
                Button(owned?"보유 중":$"해금  {job.unlockPrice:N0} 다이아",680,650,380,()=>Campaign.UnlockClass(job),
                    !owned && r.diamonds>=job.unlockPrice);
                return;
            }
            bool diamond=category==1;
            var prices=diamond?rules.diamondPrices:rules.moonPrices;
            Label(panel,"모의 구매 전용   ·   실제 결제 없음",60,338,940,54,23,dim);
            for(int i=0;i<prices.Length;i++)
            {
                int price=prices[i];
                string product=(diamond?"diamond/":"moon/")+price;
                Button($"{names[category]} {price/(diamond?5:10):N0}개     {price:N0}원",55+i%2*510,423+i/2*90,496,
                    ()=>shop.Request(product),MockPurchaseService.Available);
            }
        }
    }
}
