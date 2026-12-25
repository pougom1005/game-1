using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using DarkFantasy.Data;

namespace DarkFantasy
{
    // 시설 간 공통 프레임을 사용하고 내용은 열거나 거래에 성공했을 때만 다시 그린다.
    internal sealed partial class TownView
    {
        readonly Font font;
        readonly RectTransform root;
        RectTransform overlay, panel;
        string wallet;
        Text prompt, funds;
        LabyrinthKind destination;
        int tier;
        int page;
        TownFacility current;
        // 저장된 도전을 버리고 새로 시작할지 한 번 확인한 상태
        bool discard;
        static readonly Color gold=new Color32(211,212,216,255), paper=new Color32(238,232,219,255),
            dim=new Color32(161,155,161,255), edge=new Color32(88,86,96,255),
            slate=new Color32(25,24,30,255), tile=new Color32(43,40,46,255);

        internal TownView(Transform parent,bool result=false)
        {
            var canvas=new GameObject("Town UI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            root=(RectTransform)canvas.transform;
            root.SetParent(parent,false);
            var c=canvas.GetComponent<Canvas>();
            c.renderMode=RenderMode.ScreenSpaceOverlay;
            c.sortingOrder=result ? 150 : 5000;
            var scaler=canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);
            scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            if (!EventSystem.current && !UnityEngine.Object.FindAnyObjectByType<EventSystem>())
                new GameObject("Town Input",typeof(EventSystem),typeof(InputSystemUIInputModule)).transform.SetParent(root,false);
            font=Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Arial"},24);
            if (result) return;
            prompt=Label(root,"",0,0,460,64,27,gold,TextAnchor.MiddleCenter);
            Pin(prompt.rectTransform,new Vector2(.5f,0),0,95);
            prompt.gameObject.AddComponent<Outline>().effectDistance=new Vector2(2,-2);
        }

        public void Hud(TownController town)
        {
            var bar=Box(root,0,0,920,62,slate);
            Pin(bar.rectTransform,new Vector2(.5f,1),0,-16);
            funds=Label(bar.transform,"",10,0,900,62,23,paper,TextAnchor.MiddleCenter);
            void Quick(string title,string glyph,int x,bool top,Action action)
            {
                var bg=Box(root,0,0,96,top?72:94,slate);
                Pin(bg.rectTransform,top?Vector2.one:Vector2.right,x,top?-16:24);
                bg.name=title;
                bg.raycastTarget=true;
                var b=bg.gameObject.AddComponent<Button>();
                b.navigation=new Navigation{mode=Navigation.Mode.None};
                b.targetGraphic=bg;
                var colors=b.colors;
                colors.highlightedColor=new Color(.72f,.8f,1);
                b.colors=colors;
                b.onClick.AddListener(()=>action());
                var sign=Rect(bg.transform,"Icon",30,top?18:12,36,36).gameObject.AddComponent<TownSign>();
                sign.SetIcon(glyph);
                Box(bg.transform,0,0,96,3,new Color32(123,55,65,255));
                sign.raycastTarget=false;
                if(!top) Label(bg.transform,title,0,51,96,34,21,paper,TextAnchor.MiddleCenter);
            }
            Quick("설정","gear",-24,true,()=>town.Menu(true));
            Quick("펫","pet",-448,false,()=>town.OpenPets());
            Quick("상점","bag",-342,false,()=>town.Shortcut(FacilityKind.Shop));
            Quick("패스","flag",-236,false,()=>town.Menu(false));
            Quick("성장","up",-130,false,()=>town.Shortcut(FacilityKind.Growth));
            Quick("과제","task",-24,false,()=>town.Shortcut(FacilityKind.Guild));
            if(town.player.TryGetComponent(out SkillController skills))
                WeaponSkillHud.Create(root,font,skills,Vector2.zero,new Vector2(24,24));
        }

        public void Settings(TownController town)
        {
            Frame("설정",null,town.Close);
            Label(panel,"전체 음량",60,190,350,60,26,paper);
            Button("−",460,190,100,()=>{AudioListener.volume=Mathf.Clamp01(AudioListener.volume-.1f);Settings(town);});
            Label(panel,$"{AudioListener.volume:P0}",580,190,150,60,26,paper,TextAnchor.MiddleCenter);
            Button("+",750,190,100,()=>{AudioListener.volume=Mathf.Clamp01(AudioListener.volume+.1f);Settings(town);});
            Button(Screen.fullScreen?"창 모드로 전환":"전체 화면으로 전환",60,315,790,()=>{Screen.fullScreen=!Screen.fullScreen;town.Close();});
            Button($"아이템 버리기 키    {InventoryBagView.KeyName(InventoryBagView.DiscardKey)}    ›",60,423,790,()=>{
                InventoryBagView.NextDiscardKey(); Settings(town);
            });
            Label(panel,"WASD 이동     좌클릭 공격     우클릭 무기 고유 스킬     F 상호작용     E 인벤토리\nP 여정의 기록     M 미궁 지도 · 방 이동     Esc 닫기",60,540,990,90,24,dim);
        }

        static void Pin(RectTransform r,Vector2 anchor,float x,float y)
        {
            r.anchorMin=r.anchorMax=r.pivot=anchor;
            r.anchoredPosition=new Vector2(x,y);
        }
        static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
        {
            var r=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            r.SetParent(parent,false);
            Pin(r,Vector2.up,x,-y);
            r.sizeDelta=new Vector2(w,h);
            return r;
        }
        static Image Box(Transform parent,float x,float y,float w,float h,Color color)
        {
            var i=Rect(parent,"Plate",x,y,w,h).gameObject.AddComponent<Image>();
            i.color=color;
            i.raycastTarget=false;
            return i;
        }
        Text Label(Transform parent,string value,float x,float y,float w,float h,int size,Color color,
            TextAnchor align=TextAnchor.MiddleLeft)
        {
            var t=Rect(parent,"Label",x,y,w,h).gameObject.AddComponent<Text>();
            t.font=font;
            t.color=color;
            t.text=value;
            t.fontSize=size;
            t.resizeTextForBestFit=true;
            t.resizeTextMinSize=16;
            t.resizeTextMaxSize=size;
            t.alignment=align;
            t.raycastTarget=false;
            return t;
        }

        void Icon(Sprite sprite,int x,int y,int size)
        {
            if (!sprite) return;
            var image=Box(panel,x,y,size,size,Color.white);
            image.sprite=sprite;
            image.preserveAspect=true;
        }
        void Button(string title,int x,int y,int width,Action action,bool enabled=true,bool marked=false,int height=60)
        {
            var bg=Box(panel,x,y,width,height,Color.white);
            bg.raycastTarget=true;
            bg.name=title;
            var b=bg.gameObject.AddComponent<Button>();
            b.navigation=new Navigation{mode=Navigation.Mode.None};
            b.targetGraphic=bg;
            var colors=b.colors;
            colors.normalColor=marked ? edge : tile;
            colors.highlightedColor=new Color32(112,66,75,255);
            colors.pressedColor=slate;
            colors.disabledColor=new Color32(49,47,53,255);
            // 창을 다시 그릴 때 흰색에서 물드는 깜박임을 없앤다.
            colors.fadeDuration=0;
            b.colors=colors;
            b.interactable=enabled;
            b.onClick.AddListener(()=>{if (!Campaign.Loading && bg && bg.gameObject.activeInHierarchy) action();});
            Label(bg.transform,title,6,0,width-12,height,23,enabled?paper:dim,TextAnchor.MiddleCenter);
        }
        public void Wallet()
        {
            var r=Campaign.Record;
            funds.text=$"마석  {r.mana:N0}       │       각성석  {r.awakening:N0}       │       다이아  {r.diamonds:N0}       │       월석  {r.moonstones:N0}";
            wallet=$"마석  {r.mana:N0}      ◆      각성석  {r.awakening:N0}";
        }
        public void Prompt(TownFacility f) => prompt.text=f ? $"F - {Verb(f.kind)}    {f.title}" : "";
        static string Verb(FacilityKind kind) => kind switch
        {
            FacilityKind.Gate=>"입장", FacilityKind.Guild or FacilityKind.ClassHall=>"대화", _=>"이용"
        };
        public void Hide()
        {
            if (!overlay) return;
            overlay.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(overlay.gameObject);
        }
        void Frame(string name,Sprite icon,Action close=null)
        {
            Hide();
            var shade=Box(root,0,0,0,0,new Color(0,0,0,.72f));
            shade.raycastTarget=true;
            overlay=shade.rectTransform;
            overlay.anchorMin=Vector2.zero;
            overlay.anchorMax=Vector2.one;
            panel=Box(overlay,0,0,1120,780,edge).rectTransform;
            Pin(panel,Vector2.one*.5f,0,0);
            Box(panel,3,3,1114,774,slate);
            Box(panel,3,3,1114,5,new Color32(118,47,57,255));
            Box(panel,46,108,1028,2,edge);
            Icon(icon,45,23,64);
            Label(panel,name,icon?130:50,22,760,65,35,gold);
            if (close!=null) Button("×",1012,24,62,close);
        }
        static string Stats(StatValues v) =>
            $"생명력  {v.maxHealth:g}      공격력  {v.attackPower:g}      방어력  {v.defense:g}      이동 속도  {v.moveSpeed:g}\n"+
            $"공격 속도  ×{v.attackSpeed:g}      치명타  {v.criticalChance:P0}      치명타 배율  ×{v.criticalMultiplier:g}      쿨타임 감소  {v.cooldownReduction:P0}";

        // 미궁 입구에서 무기를 바꾸러 왔을 때 돌아갈 시설
        TownFacility weaponReturn;

        // 세 무기를 한 화면에서 비교하고 고른다. 숫자는 현재 성장 상태에서 그 무기를 들었을 때의 값이다.
        void Weapons(TownController town,ClassData job,WeaponData gear)
        {
            var list=job.exclusiveWeapons.Where(x=>Campaign.Valid(job,x)).ToArray();
            if (list.Length==0) { Label(panel,"사용 가능한 장비가 없습니다.",50,245,920,80,28,paper); return; }
            page=Mathf.Clamp(page,0,(list.Length-1)/3);
            for (int i=0;i<3 && page*3+i<list.Length;i++)
            {
                var blade=list[page*3+i];
                bool active=blade==gear;
                int x=50+i*346;
                var v=town.player.With(blade);
                Box(panel,x,182,328,500,active?gold:edge);
                Box(panel,x+3,185,322,494,tile);
                Icon(blade.icon,x+116,194,96);
                Label(panel,blade.displayName,x+10,292,308,42,30,gold,TextAnchor.MiddleCenter);
                void Row(string name,string value,int y)
                {
                    Label(panel,name,x+20,y,110,32,21,dim);
                    Label(panel,value,x+130,y,180,32,21,paper,TextAnchor.MiddleRight);
                }
                Row("공격력",$"×{blade.attackScale:0.##}   ({v.TotalAttack(blade.attackPower):0.#})",338);
                Row("공격 속도",$"×{blade.attackSpeedScale:0.##}   (초당 {v.attackSpeed*blade.AttacksPerSecond:0.##}회)",370);
                Row("방어력",$"×{blade.defenseScale:0.##}   ({v.defense:0.#})",402);
                Label(panel,blade.description,x+16,438,296,56,19,dim,TextAnchor.MiddleCenter);
                Box(panel,x+16,499,296,2,edge);
                var ability=blade.uniqueAbility;
                if (!ability) { Label(panel,"고유 스킬 미지정",x+16,510,296,60,22,dim,TextAnchor.MiddleCenter); }
                else
                {
                    Icon(ability.icon,x+18,508,40);
                    Label(panel,"우클릭  "+ability.displayName,x+68,508,244,40,24,gold);
                    Label(panel,ability.description,x+16,550,296,88,20,paper,TextAnchor.UpperLeft);
                    Label(panel,$"쿨타임 {ability.cooldownSeconds:0.#}초   ·   지속 {ability.duration:0.#}초",x+16,640,296,32,20,gold,TextAnchor.MiddleCenter);
                }
                Button(active?"장착 중":blade.displayName+" 장착",x,692,328,()=>Campaign.Choose(job,blade),!active,!active);
            }
            if (weaponReturn)
            {
                var gate=weaponReturn;
                Button("미궁 입구로",790,116,276,()=>town.ShowFacility(gate));
            }
            else if (list.Length>3)
            {
                Button("이전",790,116,134,()=>{page--;Show(town,current);},page>0);
                Button("다음",932,116,134,()=>{page++;Show(town,current);},page*3+3<list.Length);
            }
        }

        public void Show(TownController town,TownFacility facility)
        {
            if (current!=facility) { current=facility; page=0; discard=false; }
            if (facility.kind!=FacilityKind.Forge) weaponReturn=null;
            if(facility.kind==FacilityKind.Library) { Library(town); return; }
            Frame(facility.title,facility.icon,town.Close);
            var r=Campaign.Record;
            var job=Campaign.Job;
            var gear=Campaign.Weapon;
            var rules=Campaign.Rules;
            var passives=rules.For(job).passives;
            var stats=town.player.Final;
            int level=r.level;
            Label(panel,$"{job.displayName}     Lv. {level}",50,125,400,50,26,paper);
            if (facility.kind!=FacilityKind.Forge) Label(panel,wallet,436,125,630,50,23,gold,TextAnchor.MiddleRight);
            switch(facility.kind)
            {
                case FacilityKind.Plaza:
                    Label(panel,Stats(stats),55,210,1010,110,25,paper);
                    int column=0;
                    foreach(var target in town.facilities)
                    {
                        if(target.kind!=FacilityKind.ClassHall && target.kind!=FacilityKind.Growth &&
                           target.kind!=FacilityKind.Awakening) continue;
                        Button(target.title,55+column++*340,420,327,()=>town.ShowFacility(target));
                    }
                    Button("여정의 기록",55,515,1007,town.OpenAccount);
                    break;
                case FacilityKind.Forge:
                    Weapons(town,job,gear);
                    break;
                case FacilityKind.ClassHall:
                    int length=rules.classes.Length;
                    page=Mathf.Clamp(page,0,Mathf.Max(0,length-1));
                    if (length==0) { Label(panel,"사용 가능한 직업이 없습니다.",50,245,920,80,28,paper); break; }
                    var selected=rules.classes[page].job;
                    // 직업을 바꾸면 그 직업의 첫 번째 무기로 시작한다.
                    var blade=selected.exclusiveWeapons.FirstOrDefault(x=>Campaign.Valid(selected,x));
                    Icon(selected.icon,75,235,155);
                    Label(panel,selected.displayName,280,214,750,65,34,gold);
                    Label(panel,selected.description,280,284,750,110,25,paper);
                    string info=Stats(selected.baseStats)+"\n\n전용 무기    "+string.Join(" · ",selected.exclusiveWeapons.Where(x=>Campaign.Valid(selected,x)).Select(x=>x.displayName))+
                        "\n패시브    "+string.Join(" · ",rules.For(selected).passives.Select(x=>x.title));
                    Label(panel,info,64,420,988,200,25,paper);
                    if (length>1)
                    {
                        Button("이전",50,660,140,()=>{page--; Show(town,facility);},page>0);
                        Button("다음",204,660,140,()=>{page++; Show(town,facility);},page+1<length);
                    }
                    Button("여정 · 스킨",369,660,276,town.OpenAccount);
                    bool active=selected==job;
                    if(!r.Hero(selected.id).owned)
                    {
                        Button($"해금  {selected.unlockPrice} 다이아",723,660,335,()=>Campaign.UnlockClass(selected),r.diamonds>=selected.unlockPrice);
                        break;
                    }
                    Button(active ? "선택한 직업" : "직업 선택",750,660,310,
                        ()=>Campaign.Choose(selected,blade),blade && !active,!active);
                    if (active) Box(panel,750,720,310,3,gold);
                    break;
                case FacilityKind.Growth:
                    bool max=level>=GrowthData.MaxLevel;
                    var step=max?default:rules.levels[level-1];
                    Label(panel,max?"최대 레벨":$"Lv. {level}     →     Lv. {level+1}     /     30",60,208,1000,80,36,gold);
                    void Row(string title,float value,float bonus,int y)
                    {
                        Box(panel,55,y,1010,76,tile);
                        Label(panel,title,85,y,310,76,25,paper);
                        Label(panel,$"{value:g}     →     {value+bonus:g}",465,y,380,76,28,gold);
                        Label(panel,$"+ {bonus:g}",883,y,150,76,23,paper);
                    }
                    Row("최대 생명력",stats.maxHealth,max?0:job.healthGrowth,314);
                    Row("공격력",stats.attackPower,max?0:job.attackGrowth,405);
                    Row("방어력",stats.defense,max?0:job.defenseGrowth,496);
                    Label(panel,max?"모든 성장을 마쳤습니다.":$"필요 마석    {step.cost:N0}"+(rules.provisionalCosts?"   ·   임시 배분":""),60,655,560,65,28,gold);
                    Button("레벨 상승",750,660,310,()=>Campaign.LevelUp(level),!max && r.mana>=step.cost,true);
                    break;
                case FacilityKind.Awakening:
                    for (int i=0;i<passives.Length && i<6;i++)
                    {
                        int index=i, y=190+i*94, need=(i+1)*5;
                        var data=passives[i];
                        int rank=r.Rank(job.id,data.id);
                        bool full=rank>=data.ranks.Length, locked=level<need;
                        var next=full ? default : data.ranks[rank];
                        Box(panel,50,y,1020,84,tile);
                        Label(panel,$"Lv. {need}    {data.title}    {rank}/{data.ranks.Length}",70,y+2,735,40,23,gold);
                        string value=full?"최대 강화":$"다음 누적 +{next.totalBonus*100:0.##}{(data.stat==StatKind.CritChance?"%p":"%")}   ·   각성석 {next.cost:N0}";
                        Label(panel,data.description+"    "+value,70,y+42,755,34,20,paper);
                        Button(locked?"잠김":full?"완료":rank==0?"해금":"강화",842,y+12,210,()=>Campaign.Buy(index,rank),
                            !locked && !full && r.awakening>=next.cost,true);
                    }
                    break;
                case FacilityKind.Gate:
                    bool trial=destination==LabyrinthKind.TrialLabyrinth;
                    Button("시련의 미궁",55,212,490,()=>{destination=LabyrinthKind.TrialLabyrinth;Show(town,facility);},true,trial);
                    Button(r.unlocked?"각성의 미궁":"각성의 미궁   ·   잠김",575,212,490,()=>{destination=LabyrinthKind.AwakeningLabyrinth;Show(town,facility);},r.unlocked,!trial);
                    tier=Mathf.Min(tier,r.Highest(destination));
                    var ranks=DungeonDifficultyData.Load().ranks;
                    for(int i=0;i<5;i++)
                    {
                        int pick=i;
                        Button(ranks[i].title,55+i*205,284,190,()=>{tier=pick;Show(town,facility);},pick<=r.Highest(destination),tier==pick);
                    }
                    var scaling=ranks[tier];
                    Label(panel,$"공격 ×{scaling.attack:g}     방어 ×{scaling.defense:g}     체력 ×{scaling.health:g}     영구 보상 ×{scaling.reward:g}",60,346,995,44,22,gold);
                    Icon(gear?gear.icon:null,60,390,50);
                    Label(panel,gear?gear.displayName+(gear.uniqueAbility?"     ·     우클릭  "+gear.uniqueAbility.displayName:""):"무기 미선택",130,390,650,50,26,paper);
                    var forge=Array.Find(town.facilities,f=>f && f.kind==FacilityKind.Forge);
                    if(forge) Button("무기 변경",805,384,260,()=>{weaponReturn=facility;town.ShowFacility(forge);});
                    Label(panel,Stats(stats),60,438,1000,95,24,paper);
                    var pet=Campaign.Pet;
                    Icon(pet?pet.icon:null,60,660,56);
                    Label(panel,pet?pet.displayName:"펫 없음",130,660,240,60,24,pet?paper:dim);
                    Button("펫 변경",385,660,250,()=>town.OpenPets(),true);
                    var bought=passives.Where(x=>r.Rank(job.id,x.id)>0).Select(x=>x.title+" "+r.Rank(job.id,x.id)+"단계").ToArray();
                    var saved=Campaign.Saved;
                    Label(panel,"패시브    "+(bought.Length==0?"없음":string.Join(" · ",bought)),60,535,saved==null?1000:610,90,22,dim);
                    if(saved!=null)
                    {
                        // 저장된 도전이 있으면 이어하기를 먼저 권하고, 새로 시작하려면 한 번 더 확인한다.
                        Button($"이어하기   {saved.floor}층 "+(saved.choosing?"테마 선택":saved.stage+" 스테이지"),695,660,365,()=>Campaign.Continue(),true,true);
                        Button(discard?"저장된 도전 버리고 시작":"새로 시작",695,590,365,()=>
                        {
                            if(discard) { discard=false;Campaign.Enter(destination,tier); }
                            else { discard=true;Show(town,facility); }
                        },Campaign.Valid(job,gear) && (trial || r.unlocked),discard);
                        break;
                    }
                    Button(trial?"시련의 미궁 입장":"각성의 미궁 입장",695,660,365,()=>Campaign.Enter(destination,tier),Campaign.Valid(job,gear) && (trial || r.unlocked),true);
                    break;
            }
        }

        public static void Result(Transform parent,LabyrinthRunState run)
        {
            var ui=new TownView(parent,true);
            var p=run.Payout;
            var rank=run.Balance.ranks[run.Tier];
            string currency=run.Data.kind==LabyrinthKind.TrialLabyrinth?"마석":"각성석";
            ui.Frame(run.Cleared?"미궁 정복":p.Retired?"미궁 귀환":"탐험 실패",null);
            void Line(string text,int y,int size=25)=>ui.Label(ui.panel,text,60,y,1000,58,size,paper,TextAnchor.MiddleCenter);
            Line($"{run.Data.displayName}   ·   {rank.title}      {run.Floor}층 {run.StageNumber} 스테이지",122,32);
            Line($"클리어 {p.Floors}층     ·     탐험 {TimeSpan.FromSeconds(p.Seconds):g}     ·     {(p.NewRecord?"신기록":"기록 유지")}",192);
            Line($"일반 {p.kills[0]}    엘리트 {p.kills[1]}    중간 보스 {p.kills[2]}    층 보스 {p.kills[3]}    최종 보스 {p.kills[4]}",273,23);
            Line($"층 보상 {p.FloorReward:N0}    +    처치 보상 {p.KillReward:#,0.####}       난이도 ×{rank.reward:g}",358);
            ui.Label(ui.panel,$"{currency}  +{Campaign.Reward:N0}",60,438,1000,88,39,new Color32(225,193,130,255),TextAnchor.MiddleCenter);
            if(run.Cleared && run.Data.kind==LabyrinthKind.TrialLabyrinth)
                Line("각성의 미궁 입장 가능",542);
            ui.Button("마을 귀환",375,638,370,()=>Campaign.Return(),true,true);
        }
    }
}
