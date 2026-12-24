using System.Linq;
using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    internal sealed partial class TownView
    {
        int shelf;
        int libraryTab;
        void LibraryTabs(TownController town)
        {
            string[] tabs={"도감","업적","탐험 기록"};
            for(int i=0;i<tabs.Length;i++)
            {
                int t=i;
                Button(tabs[i],50+i*342,126,332,()=>{libraryTab=t;page=0;Library(town);},true,i==libraryTab);
            }
        }

        void History(TownController town)
        {
            var ranks=DungeonDifficultyData.Load().ranks;
            var kind=(LabyrinthKind)(page/5);
            int tier=page%5;
            var data=Campaign.Record.History(kind,tier);
            string time=data.clears>0 ? System.TimeSpan.FromSeconds(data.fastest).ToString("g") : "—";
            string name=kind==LabyrinthKind.TrialLabyrinth?"시련의 미궁":"각성의 미궁";
            Label(panel,name+"    ·    "+ranks[tier].title,60,220,980,60,31,paper);
            Label(panel,$"최고 도달    {data.floor}층 {data.stage} 스테이지       최단 정복    {time}\n\n도전    {data.attempts}회     정복    {data.clears}회     누적 처치    {data.kills:N0}\n\n최대 재화    {data.highestReward:N0}     총 탐험 시간    {System.TimeSpan.FromSeconds(data.seconds):g}",60,300,990,250,25,gold);
            Button("이전",60,650,180,()=>{page--;Library(town);},page>0);
            Button("다음",850,650,180,()=>{page++;Library(town);},page<9);
        }
        int achievementIndex;
        void Achievements(TownController town,System.Action refresh)
        {
            var list=Campaign.Rules.objectives.Where(x=>x.schedule==Schedule.Achievement).ToArray();
            if(list.Length==0) {Label(panel,"등록된 업적이 없습니다.",65,340,980,60,25,dim);return;}
            achievementIndex=Mathf.Clamp(achievementIndex,0,list.Length-1);
            var task=list[achievementIndex];
            var state=Campaign.Record.State(task);
            Label(panel,task.title,65,295,990,65,30,paper);
            Label(panel,$"{state.count} / {task.target}     ·     다이아 {task.diamonds}",65,380,980,60,25,gold);
            Button("이전",65,650,160,()=>{achievementIndex--;refresh();},achievementIndex>0);
            Button("다음",235,650,160,()=>{achievementIndex++;refresh();},achievementIndex+1<list.Length);
            Button(state.claimed?"수령 완료":"수령",755,650,300,()=>Campaign.ClaimGoal(task),!state.claimed && state.count>=task.target);
        }

        void Library(TownController town)
        {
            string[] categories={"스킬","유물","몬스터","속성","시너지"};
            Frame("도서관   ·   "+(libraryTab==0?categories[shelf]+" 도감":libraryTab==1?"업적":"탐험 기록"),null,town.Close);
            LibraryTabs(town);
            if(libraryTab==1) { Achievements(town,()=>Library(town));return; }
            if(libraryTab==2) { History(town);return; }
            for(int i=0;i<categories.Length;i++)
            {
                int selected=i;
                Button(categories[i],50+205*i,200,195,()=>{shelf=selected;page=0;Library(town);},true,i==shelf);
            }
            ScriptableObject[] entries=shelf switch
            {
                0=>town.skills, 1=>town.relics, 2=>town.monsters,
                3=>town.synergies.Where(x=>x.elemental).OrderBy(x=>x.element).ToArray(),
                _=>town.synergies
            };
            if(entries.Length==0)
            {
                Label(panel,"등록된 자료가 없습니다.",60,300,980,60,25,paper);
                return;
            }
            page=Mathf.Clamp(page,0,entries.Length-1);
            var (title,icon,body)=entries[page] switch
            {
                SharedItemData item=>(item.displayName,item.icon,item.description+"\n\n"+InventoryBagView.Tags(item)),
                EnemyData enemy=>(enemy.displayName,enemy.icon?enemy.icon:enemy.sprite,enemy.description+"\n\n"+enemy.trait),
                SynergyData s=>(s.displayName,s.icon,s.description+"\n\n"+(shelf==3 ?
                    string.Join(" · ",town.skills.Where(x=>x.tags.elementTags.Contains(s.element) && Campaign.Record.discoveries.Exists(d=>d.key==Campaign.CatalogKey(x))).Select(x=>x.displayName)):
                    string.Join("     ",s.tiers.Where(t=>t.tier is 1 or 2 or 3 || t==s.tiers[^1]).Select(t=>$"{t.tier}단계  {t.required}개")))),
                _=>("",(Sprite)null,"")
            };
            string key=Campaign.CatalogKey(entries[page]);
            var progress=Campaign.Record.discoveries.Find(x=>x.key==key);
            if(key!=null && progress==null)
            {
                title="미발견";
                body="최초 "+(shelf==2?"처치":"획득")+" 후 기록이 열립니다.";
                if(icon)
                {
                    var silhouette=Box(panel,80,305,148,148,Color.black);
                    silhouette.sprite=icon;
                    silhouette.preserveAspect=true;
                }
                else Label(panel,"?",80,305,148,148,72,dim,TextAnchor.MiddleCenter);
            }
            else Icon(icon,80,305,148);
            if(progress!=null) Label(panel,$"누적 {progress.count:N0}회     다이아 지급 {progress.paidSteps*100:N0} / 1,000",260,560,795,55,23,paper);
            Label(panel,title,260,280,780,70,32,paper);
            Label(panel,body,260,360,780,188,24,gold,TextAnchor.UpperLeft);
            Button("이전",65,650,200,()=>{page--;Library(town);},page>0);
            Label(panel,$"{page+1} / {entries.Length}",320,650,480,60,25,paper,TextAnchor.MiddleCenter);
            Button("다음",850,650,200,()=>{page++;Library(town);},page+1<entries.Length);
        }
    }
}
