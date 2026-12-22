using Labyrinth.Combat;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public partial class TideGarden
{
    TownSquare square;
    Vector2 walker;
    int hero;
    HeroDefinition[] roster;
    HeroDefinition Selected => roster[hero];
    readonly HeroSkill signature=new HeroSkill();

    void LoadRoster()
    {
        roster=new[] {
            Resources.Load<HeroDefinition>("Heroes/Warrior"),
            Resources.Load<HeroDefinition>("Heroes/Scout"),
            Resources.Load<HeroDefinition>("Heroes/Ranger")
        };
    }
    readonly string[] buildings = { "술집", "미궁", "길드" };
    readonly string[] services = { "캐릭터 교체", "탐험 시작", "의뢰 게시판" };
    readonly string[] jobs = { "길을 열어라", "잃어버린 보물", "정예 사냥" };
    readonly string[] objectives = { "전투 또는 정예 방 3곳 정리", "상자 2개 열기", "정예 방 1곳 정리" };
    readonly string[] prizes = { "최대 체력 +2", "이동 속도 +10%", "공격 피해 +1" };
    readonly int[] targets = { 3, 2, 1 };
    int[] progress = { -1, -1, -1 };
    bool[] claimed = new bool[3];
    int HeroIcon => hero==0 ? 0 : 8+hero;
    int BaseHp => 10+Selected.healthBonus+(claimed[0] ? 2 : 0);
    float SpeedFactor => 1+Selected.movementBonus+(claimed[1] ? .1f : 0);
    static Rect ExitBoard => new Rect(370,435,220,48);

    void LoadTown()
    {
        phase=Phase.Loading;
        viewingMap=false;
        SceneManager.LoadScene("Town");
    }

    void Arrived(Scene scene, LoadSceneMode mode)
    {
        if(scene.name=="Town")
        {
            square=FindAnyObjectByType<TownSquare>();
            walker=square.spawn;
            phase=Phase.Town;
        }
        else if(scene.name=="SampleScene") Begin();
    }

    void Record(int job)
    {
        if(progress[job]>=0 && progress[job]<targets[job]) progress[job]++;
    }

    void ChooseService(int i)
    {
        if(phase==Phase.Tavern)
        {
            hero=i;
            signature.Reset();
            phase=Phase.Town;
        }
        else if(phase==Phase.Guild)
        {
            if(progress[i]<0) progress[i]=0;
            else if(progress[i]>=targets[i]) claimed[i]=true;
        }
    }

    int Nearby()
    {
        for(int i=0;i<3;i++)
            if(Vector2.Distance(walker,square.Door(i))<=77) return i;
        return -1;
    }

    static Vector2 WalkInput(Keyboard k)
    {
        Vector2 move=Vector2.zero;
        if(k==null) return move;
        if(k.wKey.isPressed || k.upArrowKey.isPressed) move.y--;
        if(k.sKey.isPressed || k.downArrowKey.isPressed) move.y++;
        if(k.aKey.isPressed || k.leftArrowKey.isPressed) move.x--;
        if(k.dKey.isPressed || k.rightArrowKey.isPressed) move.x++;
        return move.normalized;
    }

    void UseDoor()
    {
        switch(Nearby())
        {
            case 0: phase=Phase.Tavern; break;
            case 1:
                phase=Phase.Loading;
                SceneManager.LoadScene("SampleScene");
                break;
            case 2: phase=Phase.Guild; break;
        }
    }

    void TownInput(Keyboard k,bool click)
    {
        if(phase!=Phase.Town)
        {
            if((k!=null && k.escapeKey.wasPressedThisFrame) || (click && ExitBoard.Contains(Pointer)))
            { phase=Phase.Town; return; }
            for(int i=0;i<3;i++)
                if((click && Card(i).Contains(Pointer)) ||
                    (k!=null && k[(Key)((int)Key.Digit1+i)].wasPressedThisFrame))
                { ChooseService(i); return; }
            return;
        }
        Vector2 step=WalkInput(k)*(230*SpeedFactor*Mathf.Min(.04f,Time.deltaTime));
        walker.x=Mathf.Clamp(walker.x+step.x,48,912);
        walker.y=Mathf.Clamp(walker.y+step.y,246,450);
        for(int i=0;i<3;i+=2)
            if(Mathf.Abs(walker.x-square.Door(i).x)<139)
                walker.y=Mathf.Max(walker.y,square.Door(i).y+16);
        if(k!=null && k.eKey.wasPressedThisFrame) UseDoor();
    }

    string JobStatus(int i) => claimed[i] ? "보상 수령 완료" : progress[i]<0 ? "의뢰 받기" :
        progress[i]==targets[i] ? "보상 받기" : $"진행 중    {progress[i]} / {targets[i]}";

    void ServiceBoard()
    {
        bool guild=phase==Phase.Guild;
        GUI.DrawTexture(new Rect(0,0,960,540),village);
        Box(0,0,960,540,new Color(.035f,.025f,.06f,.88f));
        Rule(315,87,330);
        Label(0,42,960,guild ? "길드   /   의뢰 게시판" : "술집   /   동료 선택",30,paper);
        Label(0,98,960,guild ? "완료한 의뢰를 다시 선택해 보상을 받으세요" : "이번 탐험을 이끌 캐릭터를 선택하세요",16,dim);
        for(int i=0;i<3;i++)
        {
            var r=Card(i);
            bool active=guild ? progress[i]>=0 : i==hero;
            Color accent=guild ? (claimed[i]?dim:gold) : i==0 ? colors[3] : i==1 ? colors[0] : Hex(0xa8acff);
            Tile(r,active ? gold : bronze,r.Contains(Pointer));
            Glow(new Vector2(r.center.x,219),128,accent,.26f);
            Box(r.x+10,r.y+7,r.width-20,2,accent);
            Rule(r.x+36,269,r.width-72);
            Label(r.x,161,r.width,$"[ {i+1} ]",14,gold);
            if(guild)
            {
                for(int j=0;j<targets[i];j++)
                {
                    float x=r.center.x+24*(j-(targets[i]-1)*.5f);
                    Jewel(x,209,bronze,9);
                    Jewel(x,209,progress[i]>j?gold:ink,6);
                }
            }
            else Icon(i==0?0:8+i,new Vector2(r.center.x,211),49);
            Label(r.x,234,r.width,guild?jobs[i]:roster[i].displayName,21,paper);
            Label(r.x,271,r.width,guild?objectives[i]:roster[i].weaponName+"  ·  "+roster[i].passive,15,dim);
            Box(r.x+38,307,r.width-76,36,ink);
            Label(r.x,312,r.width,guild ? JobStatus(i) : active?"선택 중":"교체하기",16,colors[0]);
            if(guild) Label(r.x,367,r.width,"보상   "+prizes[i],15,gold);
            else
            {
                Label(r.x,356,r.width,$"Q   {roster[i].skillName}   ·   대기 {roster[i].cooldown}초",15,gold);
                Label(r.x,384,r.width,roster[i].Details,14,paper);
            }
        }
        Button(ExitBoard,"광장으로    ESC");
    }

    void TownView()
    {
        if(!village) PaintVillage();
        if(phase!=Phase.Town) { ServiceBoard(); return; }
        GUI.DrawTexture(new Rect(0,0,960,540),village);
        float time=Time.time;
        int place=Nearby();
        Glow(new Vector2(618,100),99,gold,.17f);
        Tint(crest,new Rect(382,321,196,128),new Color(.94f,.73f,.42f,.42f));
        for(int j=0;j<8;j++)
        {
            float t=Mathf.Repeat(time*.3f+j/8f,1);
            float x=square.tavern.x-80+t*32+Mathf.Sin(t*9)*6;
            Glow(new Vector2(x,square.tavern.y-180-t*69),12+t*23,dim,.32f*(1-t));
        }
        for(int i=0;i<3;i++)
        {
            Vector2 foot=square.Door(i);
            bool gate=i==1;
            if(gate)
            {
                Glow(foot+Vector2.up*45,95,Hex(0xa274ff),.48f+.09f*Mathf.Sin(time*2));
                Tint(crest,new Rect(foot.x-32,foot.y-79,64,64),Hex(0xc3a4fc));
                Torch(foot.x-90,foot.y-22,.85f);
                Torch(foot.x+90,foot.y-22,.85f);
            }
            else for(int dir=-1;dir<=1;dir+=2)
            {
                Glow(foot+new Vector2(dir*84,-46),91,Hex(0xff9c43),.48f+.04f*Mathf.Sin(time*5+i));
                Glow(foot+new Vector2(dir*42,-37),42,gold,.48f);
            }
            bool focus=place==i;
            Color trim=focus ? paper : gate ? Hex(0xd2b6ff) : i==0 ? Hex(0xffbd7c) : Hex(0x91dbee);
            float y=foot.y-(gate?142:108);
            Box(foot.x-66,y-3,132,40,ink);
            Box(foot.x-63,y,126,34,focus?Hex(0x54394a):Panel);
            Box(foot.x-63,y,126,1,trim);
            Box(foot.x-63,y+33,126,1,trim);
            Jewel(foot.x-57,y+16,trim);
            Jewel(foot.x+57,y+16,trim);
            Label(foot.x-50,y+1,100,buildings[i],18,trim);
            if(!focus)
            {
                Box(foot.x-56,foot.y+18,112,25,new Color(.06f,.045f,.1f,.88f));
                Label(foot.x-56,foot.y+17,112,services[i],14,paper);
            }
        }
        for(int i=0;i<38;i++)
        {
            float x=38+(i*79)%886+Mathf.Sin(time+i)*9;
            float y=455-Mathf.Repeat(i*113+time*8,306);
            float glow=.5f+.4f*Mathf.Sin(time*2+i);
            Glow(new Vector2(x,y),10,gold,glow*.5f);
            Box(x,y,2,2,new Color(1,.85f,.52f,glow));
        }
        Glow(walker,78,gold,.23f);
        Box(walker.x-16,walker.y+19,32,5,new Color(0,0,0,.48f));
        Icon(HeroIcon,walker+Vector2.up*(1.5f*Mathf.Sin(time*4)),48);
        if(place>=0)
        {
            var prompt=new Rect(walker.x-87,walker.y+29,174,36);
            Tile(prompt,gold,true);
            Label(prompt.x,prompt.y+4,174,"E    "+services[place],15,paper);
        }
        // Portrait, location and quest tracker stay out of the walkable area.
        Tile(new Rect(14,12,223,62),bronze,false);
        Glow(new Vector2(47,42),43,gold,.26f);
        Icon(HeroIcon,new Vector2(46,42),44);
        Label(69,15,78,Selected.displayName,16,paper);
        Label(147,16,80,"체력 "+BaseHp,14,colors[1]);
        Label(64,42,170,Selected.weaponName+"  /  "+Selected.skillName,12,dim);
        Box(361,0,238,56,ink);
        Rule(359,55,242);
        Label(365,6,230,"잿빛 광장",23,gold);
        int active=0,complete=0,done=0;
        for(int i=0;i<3;i++)
            if(claimed[i]) done++;
            else if(progress[i]>=0) { active++; if(progress[i]==targets[i]) complete++; }
        Tile(new Rect(725,12,221,62),bronze,false);
        Tint(crest,new Rect(737,23,40,40),gold);
        Label(778,14,154,$"길드 의뢰   {done} / 3",15,paper);
        Label(776,41,158,complete>0 ? $"보상 수령 가능   {complete}" : active>0 ? $"진행 중   {active}" :
            done==3 ? "모든 의뢰 완료" : "길드에서 의뢰 받기",13,complete>0?colors[0]:dim);
        Box(199,493,562,42,ink);
        Rule(203,493,554);
        Label(200,500,560,"WASD 이동     /     E 건물 이용     /     미궁 입구에서 탐험 시작",14,paper);
    }
}
