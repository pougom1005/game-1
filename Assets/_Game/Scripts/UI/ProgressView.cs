using System;
using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    internal sealed partial class TownView
    {
        readonly IPurchaseService shop=new MockPurchaseService();
        int tab,itemIndex,row;
        public void Account(TownController town)
        {
            var r=Campaign.Record;
            var rules=Campaign.Rules;
            Frame("여정의 기록",null,town.Close);
            Label(panel,$"다이아  {r.diamonds:N0}      월석  {r.moonstones:N0}      레어 선택권  {r.rareTickets}",56,115,990,52,23,gold);
            string[] tabs={"패스","과제 · 업적","스킨","개발용 상점"};
            for(int i=0;i<tabs.Length;i++)
            {
                int t=i;
                if(i==3 && !MockPurchaseService.Available) continue;
                Button(tabs[i],55+i*254,180,244,()=>{tab=t;itemIndex=row=0;Account(town);},true,i==tab);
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
                if(!pass.ValidTotals()) Label(panel,"테스트 보상표 · 세부 배분 미확정",56,585,900,45,20,dim);
                if(!track.premium && MockPurchaseService.Available)
                    Button($"테스트 해금  {PassData.Price:N0}원 · 실제 결제 없음",442,655,617,()=>shop.Request("pass/"+pass.id));
            }
            if(tab==1 && Pages(rules.objectives.Length))
            {
                var task=rules.objectives[itemIndex];
                var state=r.State(task);
                TextRow(task.title,290);
                TextRow($"{state.count} / {task.target}     ·     다이아 {task.diamonds}     ·     패스 XP {task.passXP}",390);
                Button(state.claimed?"수령 완료":"수령",755,655,300,()=>Campaign.ClaimGoal(task),!state.claimed && state.count>=task.target);
            }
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
                TextRow(skin.condition,490);
                if(owned) Button("장착",700,655,350,()=>Campaign.Dress(skin),r.Hero(Campaign.Job.id).skin!=skin.id);
                else if(skin.grade!=SkinGrade.Pass)
                {
                    Button($"구매  {skin.Price:N0} {(skin.Moon?"월석":"다이아")}",710,655,350,()=>Campaign.BuySkin(skin),
                        (skin.Moon?r.moonstones:r.diamonds)>=skin.Price);
                    if(skin.grade==SkinGrade.Rare) Button("선택권 사용",710,560,350,()=>Campaign.BuySkin(skin,true),r.rareTickets>0);
                }
            }
            if(tab==3 && MockPurchaseService.Available)
            {
                TextRow("개발용 모의 구매   ·   실제 결제 및 정식 보유 권한 없음",253);
                int y=320;
                foreach(int price in new[]{1000,3000,5000,10000,20000})
                {
                    Button($"다이아 {price/5:N0}개    {price:N0}원",55,y,488,()=>shop.Request("diamond/"+price));
                    Button($"월석 {price/10:N0}개    {price:N0}원",567,y,488,()=>shop.Request("moon/"+price));
                    y+=79;
                }
            }
        }
    }
}
