using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static Expedition;

[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
public sealed partial class Adventure : MonoBehaviour
{
    public const string Key = "Ash.Expedition.v1";
    public static bool resume;
    public static bool HasSave => PlayerPrefs.HasKey(Key);
    public Expedition run;
    string panel = "";
    int face;
    Font font;
    GUIStyle text;
    bool dirty;
    Texture2D cast, props, court;
    Texture2D partyBacks;
    static readonly Color Gold = new Color32(225,194,149,255), Pale = new Color32(235,224,214,255),
        Dim = new Color32(190,171,166,255), Ink = new Color32(17,15,18,255),
        Wine = new Color32(107,41,48,255), Slate = new Color32(46,39,42,255);

    void Start()
    {
        cast = AshPixels.Figures(false);
        props = AshPixels.Figures(true);
        court = AshPixels.Court();
        font = Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Apple SD Gothic Neo","Noto Sans CJK KR","Noto Sans KR","Arial"},22);
        var previous = HasSave ? JsonUtility.FromJson<Expedition>(PlayerPrefs.GetString(Key)) : null;
        run = previous ?? Village(new LegacyStats());
        if (!resume && previous != null && !previous.ended) panel = "새 모험";
        if (!resume && run.ended) run = Village(run.legacy);
        resume = false;
        dirty = run != previous;
        dirty |= run.UpgradeStock();
        EnsureSeed();
        dirty |= run.RestoreExploration();
    }

    void EnsureSeed()
    {
        if (run.seed != 0) return;
        run.seed = DungeonLayout.NewSeed();
        dirty = true;
    }

    void Save()
    {
        if (!dirty || run == null) return;
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(run));
        PlayerPrefs.Save();
        dirty = false;
    }
    void LateUpdate() => Save();
    void OnApplicationPause(bool paused) { if (paused) Save(); }
    void OnDestroy()
    {
        Save();
        if (font) Destroy(font);
        if (cast) Destroy(cast);
        if (props) Destroy(props);
        if (court) Destroy(court);

    }

    void Update()
    {
        var k = Keyboard.current;
        if (k == null || panel == "새 모험" || run.ended) return;
        if (k.escapeKey.wasPressedThisFrame && itemsOpen) { itemsOpen=false; return; }
        if (k.escapeKey.wasPressedThisFrame) { panel = panel == "" ? "휴식" : ""; return; }
        if (panel == "던전 시드") { SeedInput(k); return; }
        if (k.iKey.wasPressedThisFrame && run.enemy == 0) { panel = panel == "가방" ? "" : "가방"; return; }
        if (panel != "") return;
        if (run.enemy > 0)
        {
            if (k.iKey.wasPressedThisFrame) itemsOpen = !itemsOpen;
            else if (k.digit1Key.wasPressedThisFrame) Act(0);
            else if (k.digit2Key.wasPressedThisFrame) Act(1);
            else if (k.digit3Key.wasPressedThisFrame) Act(2);
            else if (k.qKey.wasPressedThisFrame) Act(3);
            else if (k.eKey.wasPressedThisFrame) Act(4);
            return;
        }
        if (k.fKey.wasPressedThisFrame) Interact();
        else if (k.wKey.wasPressedThisFrame) Move(0,-1);
        else if (k.aKey.wasPressedThisFrame) Move(-1,0);
        else if (k.sKey.wasPressedThisFrame) Move(0,1);
        else if (k.dKey.wasPressedThisFrame) Move(1,0);
    }

    void Move(int dx, int dy) { run.Move(dx,dy); dirty = true; }
    void Act(int choice) { itemsOpen=false; run.Act(choice); dirty = true; }
    string NameOf(char tile) => tile switch {
        'A' => "동료 영입", 'Q' => "의뢰소", 'C' => "대장간", 'U' => "마석 제단",
        'S' => "상점", 'D' => "주사위 공방", 'M' => run.EnemyName, 'T' => "보물 상자",
        'E' => Events[run.eventId], 'G' => run.stage == 0 ? "던전 입장" : run.stage == 30 ? "왕좌" : "다음 구역",
        _ => "이동" };

    void Interact()
    {
        char tile = run.Tile(run.x,run.y);
        switch (tile)
        {
            case 'G': run.Advance(); break;
            case 'M': run.Battle(); break;
            case 'T': run.Treasure(); break;
            case 'E':
                if (run.eventId == 3) panel = "상점";
                else if (run.eventId == 1) panel = "동료 영입";
                else run.Event();
                break;
            case '.': run.note = "이곳에는 아무것도 없습니다."; break;
            default: panel = NameOf(tile); break;
        }
        dirty = true;
    }

    static void Fill(int x,int y,int w,int h,Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
    void Label(int x,int y,int w,string s,Color c,int size = 20,bool center = false,int h = 36)
    {
        text.fontSize = size;
        text.normal.textColor = c;
        text.alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
        GUI.Label(new Rect(x,y,w,h),s,text);
    }
    bool Button(int x,int y,int w,string s,bool enabled = true,int h = 44)
    {
        var rect = new Rect(x,y,w,h);
        bool over = enabled && rect.Contains(Event.current.mousePosition);
        Color trim = over ? Gold : enabled ? new Color32(134,104,88,255) : Slate;
        Fill(x+3,y,w-6,h,trim);
        Fill(x,y+3,w,h-6,trim);
        Fill(x+2,y+2,w-4,h-4,over ? Wine : Ink);
        Fill(x+5,y+5,w-10,2,over ? Gold : Slate);
        Label(x,y,w,s,enabled ? Gold : Dim,w<150 ? 16 : 19,true,h);
        if (!enabled || !GUI.Button(rect,GUIContent.none,GUIStyle.none)) return false;
        dirty = true;
        return true;
    }
    void OnGUI()
    {
        if (run == null) return;
        text ??= new GUIStyle(GUI.skin.label){font = font, fontStyle = FontStyle.Bold, padding = new RectOffset()};
        bool fighting = run.enemy > 0 && !run.ended && panel == "";
        float scale = Mathf.Min(Screen.width/920f,Screen.height/660f);
        if (scale <= 0) return;
        var old = GUI.matrix;
        if (fighting)
        {
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
            Fight(Mathf.CeilToInt(Screen.width/scale),Mathf.CeilToInt(Screen.height/scale));
            GUI.matrix = old;
            return;
        }
        GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),court,ScaleMode.ScaleAndCrop);
        Fill(0,0,Screen.width,Screen.height,new Color(.04f,.03f,.04f,.69f));
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width-920*scale)/2,(Screen.height-660*scale)/2,0),
            Quaternion.identity,Vector3.one*scale);
        Fill(8,0,904,658,new Color(.055f,.045f,.055f,.78f));
        Label(22,10,600,run.stage == 0 ? "잿불 마을" : $"{run.Floor}층   /   {run.Area}     {run.Room} · 6",Gold,28);
        Label(585,10,310,$"턴 {run.turn}     마석 {run.legacy.stones}     잔향 {run.echoes}",Dim,19,true);
        Fill(22,59,875,43,Slate);
        Fill(22,59,225*run.hp/run.MaxHp,43,Wine);
        Label(32,62,860,$"체력   {run.hp} / {run.MaxHp}                공격 +{run.Power}        골드 {run.gold}         동료   {run.Companion}",Pale);
        if (panel != "") Panel();
        else if (run.ended) End();
        else Map();
        Fill(22,558,875,2,Wine);
        Label(24,570,870,run.note,Gold,19);
        Label(24,608,870,run.enemy > 0 ? "1 공격    2 방어    3 체력     Q 물약    E 화염병     Esc 메뉴" :
            "WASD 한 칸 이동     F 상호작용     I 가방     Esc 메뉴     자동 저장",Dim,18);
        GUI.matrix = old;
    }

    void Map()
    {
        EnsureSeed();
        if (run.IsDungeonMap)
        {
            dirty |= run.RestoreExploration();
            DungeonMap();
            DungeonSidebar();
            return;
        }
        SmallMap();
        MapControls();
    }

    // Keep the village and the current room of older saves at their original size.
    void SmallMap()
    {
        Color tint = run.stage == 0 ? new Color32(68,56,51,255) :
            Color.HSVToRGB((run.theme * .269f + .72f)%1,.20f,.28f);
        Fill(19,130,600,384,Slate);
        for (int j = 0; j < Height; j++)
        for (int i = 0; i < Width; i++)
        {
            int x = 23+i*54, y = 134+j*54;
            char t = run.Tile(i,j);
            bool hero = run.x == i && run.y == j;
            Color tile = Color.Lerp(tint,Ink,((i*31+j*13)%7)*.055f);
            bool road = j == 3 || (run.stage == 0 && (i == 2 || i == 5 || i == 8) && j > 0 && j < 6);
            if (road) tile = Color.Lerp(tile,Gold,.10f);
            Fill(x,y,52,52,hero ? Gold : tile);
            Fill(x+2,y+2,48,2,Color.Lerp(tile,Pale,.1f));
            if (t == '.' && !hero)
            {
                int offset = (31*i+j*23)%34;
                Fill(x+5+offset,y+11,6,3,Color.Lerp(tile,Gold,.13f));
                Fill(x+37-offset,y+34,8,3,Color.Lerp(tile,Ink,.28f));
                if (run.stage == 0 && (j == 0 || j == 6) && i%3 != 2)
                    DungeonArt.Prop(x+4,y+2,45,0,props);
            }
            if (hero) Fill(x+3,y+3,46,46,Wine);
            if (t == '#') { DungeonArt.Prop(x,y,52,run.theme%3,props); continue; }
            if (t != '.' && !hero)
            {
                if (t == 'M') DungeonArt.Actor(x-2,y-4,56,EnemySprite,cast);
                else if (t == 'T') DungeonArt.Prop(x,y,52,3,props);
                else if (t == 'G') DungeonArt.Prop(x,y,52,4,props);
                else if (t == 'E') { DungeonArt.Prop(x-5,y,51,5,props); Label(x+31,y,20,"?",Gold,20,true); }
                else
                {
                    DungeonArt.Prop(x+6,y-10,40,t switch {'U' or 'Q'=>8,'C' or 'D'=>7,_=>6},props);
                    Fill(x,y+29,52,23,Ink);
                    Label(x,y+29,52,t switch {'A'=>"동료",'Q'=>"의뢰",'S'=>"상점",'C'=>"제작",'U'=>"강화",_=>"공방"},Gold,18,true,22);
                }
            }
            if (hero) DungeonArt.Actor(x-3,y-4,58,0,cast);
            if (Math.Abs(i-run.x)+Math.Abs(j-run.y)==1 && GUI.Button(new Rect(x,y,52,52),"",GUIStyle.none))
                { Move(i-run.x,j-run.y); GUIUtility.ExitGUI(); }
        }
    }

    void MapControls()
    {
        Label(640,128,255,run.stage == 0 ? "마을 안내" : run.Boss ? "보스 구역" : "탐험 기록",Gold,24);
        Label(640,182,260,run.stage == 0 ? "오른쪽 문으로 출발" : run.defeated ? "성문이 열렸습니다" : run.EnemyName+" 처치",Pale);
        Label(640,228,260,run.stage == 0 ? "공방에서 주사위 강화" : run.eventDone ? "이벤트 완료" : "?  "+Events[run.eventId],Dim,18);
        Label(640,270,260,run.quest < 0 ? "의뢰 없음" : run.quest == 3 ? "의뢰 완료" : $"토벌 의뢰   {run.quest} / 3",Dim,18);
        if (run.stage > 0) Label(640,298,260,run.FloorBonus,Gold,16);
        char here = run.Tile(run.x,run.y);
        if (Button(640,330,250,"F   "+NameOf(here),here!='.')) Interact();
        if (Button(640,392,250,"I   가방")) panel = "가방";
        if (Button(640,454,250,"Esc   메뉴")) panel = "휴식";
        if (run.stage == 0)
        {
            if (Button(640,506,250,$"시드 {run.seed}   변경",true,38))
            {
                pendingSeed = run.seed.ToString();
                panel = "던전 시드";
            }
        }
        else Label(640,506,250,$"시드  {run.seed}",Dim,18,true);
    }

    int EnemySprite => run.Boss ? 4 : run.Goblin ? 1 : run.monster == 0 ? 2 : run.monster == 1 ? 5 : 3;

    Texture2D causeway, gauntlet, enemyBodies;
    bool itemsOpen;

    void Fight(int w,int h)
    {
        if (!causeway) causeway=Resources.Load<Texture2D>("AshCauseway");
        if (!enemyBodies) enemyBodies=Resources.Load<Texture2D>("EnemyFronts");
        if (!gauntlet) gauntlet=Resources.Load<Texture2D>("DiceGauntlet");
        if (!partyBacks) partyBacks=Resources.Load<Texture2D>("PartyBacks");

        int deck=h-141;
        int ground=deck-36;
        int foeX=w*73/100;
        int size=Mathf.Min(w*34/100,ground-114);
        GUI.DrawTexture(new Rect(0,0,w,deck),causeway,ScaleMode.ScaleAndCrop);
        Fill(0,0,w,deck,new Color32(15,9,7,37));
        DrawEnemy(foeX,ground,size);

        int side=Mathf.Min(w*36/100,deck*68/100);
        if(run.ally==0)
            GUI.DrawTexture(new Rect(0,deck-side,side,side),gauntlet);
        else
            GUI.DrawTextureWithTexCoords(new Rect(w/20,deck-side,side,side),partyBacks,
                new Rect(run.ally/3f,0,1f/3,1));

        var shade=new Color32(20,14,15,228);
        var ruby=new Color32(191,61,52,255);
        Fill(0,18,236,65,shade);
        Fill(232,18,4,65,Gold);
        Label(17,18,208,$"{run.Floor}층   {run.Area}",Pale,19);
        Label(17,48,208,$"구역 {run.Room}/6    ·    {run.turn}턴",Gold,16);
        int banner=foeX-158;
        Fill(banner,18,316,76,shade);
        Label(banner,18,316,$"{run.EnemyName}     {run.enemy} / {run.enemyMax}",Pale,20,true);
        Fill(banner+12,54,292,6,Slate);
        Fill(banner+12,54,292*run.enemy/run.enemyMax,6,ruby);
        Label(banner,60,316,$"다음 공격   {run.intent} 피해",Gold,17,true);

        Fill(0,deck,w,141,Ink);
        Fill(0,deck,w,2,Gold);
        string message=itemsOpen ? "물약은 체력 15 회복   ·   화염병은 피해 14   ·   턴 소모 없음" : run.note;
        Label(0,deck+4,w,message,Pale,18,true);
        if (run.burnTurns>0 || run.charge>0)
        {
            Fill(foeX-158,96,316,34,shade);
            Label(foeX-158,96,316,$"화상 {run.burnDamage} × {run.burnTurns}턴   ·   다음 공격 +{run.charge}",Gold,16,true);
        }
        int y=deck+44;
        int step=Mathf.Min(214,(w-428)/3);
        int first=(w-3*step)/2;
        int action=-1;
        if(Die(first,y,step,0,"공격",ruby)) action=0;
        if(Die(first+step,y,step,1,"방어",new Color32(85,138,168,255))) action=1;
        if(Die(first+step*2,y,step,2,"회복",new Color32(91,152,114,255))) action=2;
        Label(18,y-7,first-24,$"체력   {run.hp} / {run.MaxHp}",Pale,19);
        Fill(18,y+26,first-34,8,Slate);
        Fill(18,y+26,(first-34)*run.hp/run.MaxHp,8,ruby);
        Label(18,y+39,first-24,$"공격 +{run.Power}    방어 {run.guard}",Gold,17);
        int right=first+step*3+10;
        if(Button(right,y,w-right-18,$"Q  물약  × {run.potions}",run.potions>0 && run.hp<run.MaxHp,36)) action=3;
        if(Button(right,y+43,w-right-18,$"E  화염병  × {run.bombs}",run.bombs>0,36)) action=4;
        Fill(w-224,deck-40,224,40,shade);
        Label(w-224,deck-39,224,"I  아이템 설명    Esc  메뉴",Dim,16,true);
        if(run.ally!=0)
        {
            Fill(0,deck-40,155,40,shade);
            Label(0,deck-39,155,"동료   "+run.Companion,Gold,17,true);
        }
        if(action>=0) Act(action);
    }

    bool Die(int x,int y,int width,int index,string title,Color color)
    {
        var rect=new Rect(x,y,width-8,80);
        bool hover=rect.Contains(Event.current.mousePosition);
        bool rolled=run.lastRoll>0 && run.lastDie==index+1;
        Fill(x,y,width-8,80,hover?Gold:rolled?color:Slate);
        Fill(x+2,y+2,width-12,76,hover?Wine:Ink);
        int dx=x+12, dy=y+12;
        Fill(dx+4,dy,48,56,color);
        Fill(dx,dy+4,56,48,color);
        Fill(dx+5,dy+4,46,3,new Color(1,1,1,.35f));
        int value=rolled?run.lastRoll:0;
        if(value==0) Label(dx,dy,56,"D6",Pale,19,true,56);
        else
        {
            for(int row=0;row<3;row++)
            for(int col=0;col<3;col++)
            {
                bool pip=col==1 ? row==1 && value%2==1 :
                    row==1 ? value==6 : value>=4 || (value>=2 && row==col);
                if(pip) Fill(dx+10+col*14,dy+10+row*14,8,8,Pale);
            }
        }
        Label(x+78,y+6,width-91,$"{index+1}  {title}",Pale,19,true);
        Label(x+76,y+39,width-87,rolled?$"결과 {value}":index==0?"스킬 면":index==1?"반격":"체력",Gold,16,true);
        return GUI.Button(rect,GUIContent.none,GUIStyle.none);
    }


    void DrawEnemy(int center,int ground,int size)
    {
        int column=EnemySprite%3;
        int split=column switch {1=>463,2=>468,_=>470};
        int edge=Mathf.RoundToInt(split*enemyBodies.height/1024f);
        int rows=EnemySprite<3 ? edge : enemyBodies.height-edge;
        float height=rows/(float)enemyBodies.height;
        var uv=new Rect(column/3f,EnemySprite<3?1-height:0,1f/3,height);
        int width=Mathf.RoundToInt(size*enemyBodies.width/(3f*rows));
        for(int i=-6;i<=6;i++)
        {
            int r=Mathf.RoundToInt(width*.42f*Mathf.Sqrt(1-i*i/42f));
            Fill(center-r,ground+i*2-5,2*r,2,new Color32(6,4,9,170));
        }
        GUI.DrawTextureWithTexCoords(new Rect(center-width/2,ground-size,width,size),enemyBodies,uv);
    }

    void End()
    {
        Label(0,176,920,run.cleared ? "왕좌의 저주가 풀렸다" : "불씨가 사그라졌다",Gold,37,true,64);
        Label(0,266,920,$"{run.stage} 구역 도달    ·    처치 {run.kills}    ·    잔향 {run.echoes}",Pale,23,true);
        if (Button(285,360,350,"마석을 가지고 마을로")) run = Village(run.legacy);
        if (Button(285,425,350,"타이틀로")) Title();
    }

    void Title() { Save(); SceneManager.LoadScene("MainMenu"); }

    void Buy(int row,string name,int price,Action receive,bool available = true)
    {
        int cost = panel == "상점" && run.rescued > 0 ? Mathf.Max(1,price-3) : price;
        if (Button(160,180+row*55,600,$"{name}    /    {cost} 골드",available && run.gold>=cost))
        {
            run.gold -= cost; receive(); run.note = name+" 완료";
        }
    }

    void Panel()
    {
        Label(24,115,865,panel,Gold,25);
        switch (panel)
        {
            case "새 모험":
                Label(0,200,920,"새로 시작하면 진행 중인 모험을 덮어씁니다. 영구 강화는 유지됩니다.",Pale,21,true);
                if (Button(180,300,260,"새로 시작")) { run = Village(run.legacy); panel = ""; }
                if (Button(480,300,260,"기존 모험 계속")) panel = "";
                return;
            case "던전 시드": SeedPanel(); break;
            case "휴식":
                if (Button(235,200,450,"저장하고 타이틀로")) Title();
                if (run.stage > 0 && Button(235,270,450,"모험 종료 · 잔향 정산")) { run.Finish(false); panel = ""; }
                Label(0,370,920,"잔향 10개마다 마석 1개   ·   마을에서 영구 강화",Dim,20,true);
                break;
            case "가방": Bag(); break;
            case "동료 영입":
                if (Button(155,190,610,"검사   /   공격 +2")) Recruit(1);
                if (Button(155,255,610,"치유사   /   피격 후 체력 +2")) Recruit(2);
                Label(0,330,920,"동료 한 명과 함께할 수 있습니다.",Dim,20,true);
                break;
            case "의뢰소":
                if (Button(155,220,610,"수호자 3명 처치   /   잔향 +5 · 골드 +20",run.quest < 0))
                    { run.quest = 0; run.note = "의뢰 수락 · 달성 시 자동 지급"; }
                break;
            case "상점":
                Buy(0,"회복 물약 +1",6,()=>run.potions++);
                Buy(1,"화염병 +1",10,()=>run.bombs++);
                if (Button(160,290,600,"검술 · 마법 스킬 상점")) { panel="스킬 상점"; skillFilter=1; skillPage=0; }

                Buy(3,"성자의 뼈",16,()=>run.owned[2]=true,!run.owned[2]);
                break;
            case "스킬 상점": SkillList(true); break;
            case "대장간":
                Buy(0,"강철 검 제작 · 공격 +3",20,()=>run.sword=3,run.sword==0);
                Buy(1,"까마귀 깃털 제작",12,()=>run.owned[1]=true,!run.owned[1]);
                break;
            case "주사위 공방":
                Buy(0,"방어 주사위 모든 면 +1",12,()=>Boost(run.defense));
                Buy(1,"체력 주사위 모든 면 +1",12,()=>Boost(run.healing));
                Label(0,310,920,"방어    "+string.Join("   ",run.defense),Pale,21,true);
                Label(0,365,920,"체력    "+string.Join("   ",run.healing),Pale,21,true);
                break;
            case "마석 제단":
                var l = run.legacy;
                Upgrade(0,"최대 체력 +5",l.vitality,()=>{ l.vitality++; run.Heal(5); });
                Upgrade(1,"기본 공격 +1",l.strength,()=>l.strength++);
                Upgrade(2,"주사위 용량 +1",l.capacity,()=>l.capacity++);
                break;
        }
        if (Button(635,503,245,"닫기   Esc")) panel = "";
    }

    static void Boost(int[] values) { for(int i=0;i<6;i++) values[i]++; }
    void Recruit(int id)
    {
        run.ally = id;
        if (run.stage > 0) run.eventDone = true;
        run.note = run.Companion+" 합류"; panel = "";
    }
    void Upgrade(int row,string name,int level,Action apply)
    {
        if (Button(160,190+65*row,600,$"{name}   Lv.{level}     /    마석 {level+1}",run.legacy.stones>level))
        { run.legacy.stones -= level+1; apply(); run.note = "영구 강화 완료"; }
    }

    void Bag()
    {
        Label(128,115,558,$"공격 용량 {run.Used}/{run.Capacity}    물약 {run.potions}    화염병 {run.bombs}",Pale,18);
        if(Button(690,110,205,showRelics?"주사위 스킬":"패시브 · 수치")) showRelics=!showRelics;
        for(int i=0;i<6;i++)
        {
            int x=22+146*i;
            if(Button(x,163,138,$"{i+1}  {DieSkill.All[run.faces[i]].name}"))
            {
                face=i;
                showRelics=false;
                var skill=DieSkill.All[run.faces[i]];
                run.note=$"{face+1}번 면 · {skill.name} · {skill.description} · 용량 {skill.cost}";
            }
            if(i==face) Fill(x,205,138,4,Gold);
        }
        if(!showRelics) { SkillList(false); return; }
        Label(185,220,560,$"패시브 {run.Equipped}/2    두 개 장착 시 공격 +1",Dim,17);
        for (int i=0;i<3;i++)
            if (Button(185,263+52*i,550,$"{(run.equipped[i]?"◆":"◇")} {Relics[i]}   {Bonuses[i]}",
                run.owned[i] && (run.equipped[i] || run.Equipped<2))) run.equipped[i] = !run.equipped[i];
        Label(185,427,550,"방어  "+string.Join("  ",run.defense),Pale,18);
        Label(185,461,550,"체력  "+string.Join("  ",run.healing),Pale,18);
    }

}
