using Labyrinth.Synergy;
using UnityEngine;

public partial class TideGarden
{
    static Rect Slot(int i) => new Rect(34+i%4*140,95+i/4*87,132,80);
    static Rect Stored(int i) => new Rect(34+i*140,397,132,62);
    static Rect StoreButton => new Rect(630,394,296,44);
    static Rect PageButton => new Rect(459,358,126,34);
    Rect[] mapRooms=new Rect[RoomCount];
    void FitMap()
    {
        Vector2Int min=coordinates[0], max=min;
        foreach(var p in coordinates)
        {
            min=Vector2Int.Min(min,p);
            max=Vector2Int.Max(max,p);
        }
        Vector2 mid=((Vector2)min+max)*.5f;
        float dx=Mathf.Min(86,590f/(max.x-min.x+1));
        float dy=Mathf.Min(63,408f/(max.y-min.y+1));
        Vector2 size=new(dx*.72f,dy*.71f);
        for(int i=0;i<RoomCount;i++)
        {
            Vector2 center=new Vector2(324,302)+Vector2.Scale((Vector2)coordinates[i]-mid,new Vector2(dx,dy));
            mapRooms[i]=new Rect(center-size*.5f,size);
        }
    }
    static Rect BagButton => new Rect(735,27,190,43);
    static Rect CloseButton => new Rect(630,453,296,48);
    Color Panel => Hex(0x201f2b);
    readonly Color[] gradeColors = { Hex(0xd2d7dd), Hex(0x6bbcff), Hex(0xd399ff), Hex(0xffab42) };
    Color ItemColor(int id) => IsSkill(id) ? colors[0] : gradeColors[(int)GradeOf(id)];
    string GradeLabel(int id) => gradeNames[(int)GradeOf(id)]+" 유물";

    void Tile(Rect r, Color edge, bool focus)
    {
        Color line=focus ? paper : Color.Lerp(Panel,edge,.62f);
        Box(r.x,r.y,r.width,r.height,line);
        Box(r.x+1,r.y+1,r.width-2,r.height-2,focus ? Hex(0x473548) : Panel);
        Box(r.x+3,r.y+3,r.width-6,3,Color.Lerp(Panel,line,.35f));
        Jewel(r.x+2,r.y+2,edge,2);
        Jewel(r.xMax-3,r.yMax-3,edge,2);
    }

    void Button(Rect r,string caption)
    {
        Tile(r,gold,r.Contains(Pointer));
        Jewel(r.x+14,r.center.y,gold);
        Jewel(r.xMax-14,r.center.y,gold);
        Label(r.x,r.center.y-14,r.width,caption,16,paper);
    }

    void Header(string title, bool showBag=true)
    {
        Shade();
        Label(22,25,270,title,26,paper);
        Label(310,33,345,$"체력  {hp} / {MaxHp}        열쇠  {keys} / 2",17,colors[1]);
        if(showBag)
        {
            int used = 0;
            foreach(int id in bag) if(id>=0) used++;
            Button(BagButton,$"B   가방   {used} / 12");
        }
        Rule(34,84,892);
    }

    void DrawDoors()
    {
        for(int i=0;i<Directions.Length;i++)
        {
            int next=Exit(room,i);
            if(next<0) continue;
            Vector2 dir=Directions[i];
            Vector2 across=new(-dir.y,dir.x);
            bool side=dir.x!=0;
            bool open=phase==Phase.Explore && !VisibleLock(next);
            Color c=!open ? colors[3] : cleared[next] ? dim : colors[0];
            Vector2 gate=Center+dir*(Wall(side)+12);
            float width=DoorHalfWidth*2+12;
            float w=side ? 30 : width, h=side ? width : 30;
            Glow(gate,100,c,.25f);
            Box(gate.x-w/2,gate.y-h/2,w,h,ink);
            for(int edge=-1;edge<=1;edge+=2)
            {
                Vector2 post=gate+across*(edge*width/2);
                Box(post.x-8,post.y-8,16,16,Panel);
                Box(post.x-5,post.y-5,10,10,c);
            }
            if(open)
            {
                Vector2 tip=gate+dir*(5+4*Mathf.Sin(Time.time*5));
                for(int j=-3;j<=3;j++)
                {
                    Vector2 p=tip+across*(4*j)-dir*(Mathf.Abs(j)*4);
                    Box(p.x-3,p.y-3,6,6,c);
                }
            }
            else Box(gate.x-(side?2:w/2),gate.y-(side?h/2:2),side?4:w,side?h:4,c);
            Vector2 caption=gate-dir*(side?77:34);
            string name=VisibleLock(next) ? $"열쇠 {keys}/2" : RoomLabel(next);
            if(phase==Phase.Fight) name="봉쇄";
            else if(!Known(next) && !VisibleLock(next)) continue;
            Box(caption.x-49,caption.y-13,98,26,ink);
            Label(caption.x-49,caption.y-13,98,name,13,c);
        }
    }

    void DungeonMap()
    {
        Header("미궁   /   지도",false);
        for(int i=0;i<RoomCount;i++)
        for(int d=1;d<4;d+=2)
        {
            int other=Exit(i,d);
            if(other<0) continue;
            Vector2 a=mapRooms[i].center,b=mapRooms[other].center;
            Color path=i==room || other==room ? gold : bronze;
            Box(a.x-1.5f,a.y-1.5f,b.x-a.x+3,b.y-a.y+3,path);
        }
        for(int i=0;i<RoomCount;i++)
        {
            Rect r=mapRooms[i];
            bool near=phase==Phase.Explore && Neighbor(i) && !VisibleLock(i);
            bool chest=chests[i]==Chest.Closed || chests[i]==Chest.Open;
            Color c=room==i ? gold : near ? colors[0] : cleared[i] ? dim : Hex(0x82768c);
            Tile(r,c,i==room);
            string text=i==room ? "현재" : VisibleLock(i) ? "잠김" : chest ? "상자" : RoomLabel(i);
            if(r.width<39 && text.Length>1) text=text.Substring(0,1);
            int size=Mathf.Clamp((int)Mathf.Min(r.height-9,r.width/text.Length-4),9,15);
            Label(r.x,r.center.y-(size+12)*.5f,r.width,text,size,
                i==room || chest ? gold : near ? colors[0] : Known(i) ? paper : dim);
        }
        Tile(new Rect(635,112,290,368),bronze,false);
        Icon(keys==2 ? 3 : 4,new Vector2(780,161),54);
        Label(636,206,288,keys==2 ? "파수꾼의 문이 열렸습니다" : "정예 상자에서 열쇠를 찾으세요",18,colors[2]);
        for(int i=0;i<3;i++)
            Label(636,246+35*i,288,jobs[i]+"   "+(progress[i]<0 ? "미수락" : JobStatus(i)),14,progress[i]<0 ? dim : gold);
        Label(636,380,288,"WASD로 출입구까지 이동",16,colors[0]);
        Label(636,417,288,"M을 놓으면 돌아갑니다",15,paper);
    }

    string Description(int id) => IsSkill(id) ? $"자동 스킬   {intervals[id-FirstSkill]}초" : GradeLabel(id);

    readonly string[] tagLabels={"화염","출혈","연타","기동","수비","와일드"};
    readonly Color[] tagColors={Hex(0xff965d),Hex(0xff778d),Hex(0x8cdafa),Hex(0xe4c883),Hex(0x8fe0ac)};
    readonly string[] effectLabels={"공격 피해","출혈 피해","추가 탄환","돌진 탄환","보호막"};

    void DrawProgress()
    {
        string mode=Catalog.mode==TierMode.Cumulative ? "누적" : "최고 단계";
        Label(630,192,296,$"태그 시너지   ·   {mode} 적용",14,gold);
        int row=0;
        foreach(var definition in Catalog.definitions)
        {
            int y=222+row++*31;
            var tag=definition.tag;
            var p=Synergies.Progress[tag];
            Color color=tagColors[(int)tag];
            Label(635,y,52,tagLabels[(int)tag],13,color);
            Label(686,y,60,p.Display,13,p.IsClose ? gold : paper);
            Label(746,y,55,p.IsClose ? $"Lv.{p.ActiveTier} ↑" : $"Lv.{p.ActiveTier}",12,p.IsClose ? gold : dim);
            var effect=definition.effectsPerTier[Mathf.Max(0,p.ActiveTier-1)];
            Label(800,y,119,$"{effectLabels[(int)effect.kind]} +{Synergies.Bonus(effect.kind)}",12,p.ActiveTier>0 ? paper : dim);
            Box(645,y+25,266,2,ink);
            Box(645,y+25,266*(p.IsMax ? 1 : (float)p.Current/p.NextTarget.Value),2,color);
        }
    }

    string TagLine(int id)
    {
        string line="";
        var tags=Catalog.items[id].tags;
        for(int i=0;i<tags.Length;i++)
        {
            if(System.Array.IndexOf(tags,tags[i])!=i) continue;
            line+=(line.Length==0 ? "#" : "  #")+tagLabels[(int)tags[i]];
        }
        return line;
    }

    void Backpack()
    {
        Header(pending>=0 ? "보상 배치" : "인벤토리",false);
        Label(674,32,240,"장착 12칸   /   보관 "+reserve.Count,16,dim);
        int hover=-1;
        for(int i=0;i<bag.Length;i++)
        {
            Rect r=Slot(i);
            int id=bag[i];
            bool focus=r.Contains(Pointer);
            if(focus && id>=0) hover=id;
            Color c=id<0 ? Hex(0x52485a) : ItemColor(id);
            Tile(r,c,focus || selected==i || replacement==i);
            if(id<0) { Label(r.x,r.y+22,r.width,"+",23,dim); continue; }
            string type=IsSkill(id) ? $"스킬   {Interval(i):0.##}초" : GradeLabel(id);
            Label(r.x,r.y+1,r.width,type,12,c);
            Label(r.x,r.y+23,r.width,ItemName(id),16,paper);
            Label(r.x,r.y+48,r.width,TagLine(id),12,c);
        }
        Label(30,362,340,"보관함   /   장착해야 효과가 적용됩니다",14,dim);
        if(ReservePages>1 && pending<0) Button(PageButton,$"{page+1} / {ReservePages}   다음");
        for(int i=0;i<4 && i+page*4<reserve.Count;i++)
        {
            int index=page*4+i;
            int id=reserve[index];
            Rect r=Stored(i);
            bool focus=pending<0 && r.Contains(Pointer);
            if(focus) hover=id;
            Tile(r,ItemColor(id),focus || selected==bag.Length+index);
            Label(r.x,r.y+3,r.width,ItemName(id),15,paper);
            Label(r.x,r.y+29,r.width,TagLine(id),12,ItemColor(id));
        }
        Tile(new Rect(630,95,296,288),bronze,false);
        int detail=pending>=0 ? pending : hover>=0 ? hover : selected>=0 ? ItemAt(selected) : -1;
        if(detail>=0)
        {
            Label(630,100,296,Description(detail)+"    "+TagLine(detail),14,ItemColor(detail));
            Label(630,127,296,ItemName(detail),21,paper);
            Label(630,165,296,effects[detail],14,dim);
        }
        else
        {
            Label(630,105,296,"유물과 스킬의 태그를 모으세요",16,colors[2]);
            Label(630,140,296,"스킬 상하좌우의 유물 하나마다",15,paper);
            Label(630,165,296,"자동 발동 간격 15% 단축",15,paper);
        }
        DrawProgress();
        bool canStore=pending>=0 || (selected>=0 && selected<bag.Length);
        if(canStore) Button(StoreButton,pending>=0 ? "보상 보관하기" : "선택한 장비 보관하기");
        else Label(630,402,296,"보관함 아이템 클릭 후 장착할 칸 선택",14,dim);
        string hint=pending>=0 ? "장착할 칸 클릭   /   찬 칸은 두 번 눌러 기존 장비 보관" :
            selected>=0 ? ItemName(ItemAt(selected))+" 선택 중    /    옮길 칸 클릭 또는 다시 눌러 취소" :
            "장착 칸 또는 보관함에서 아이템을 클릭해 교체하세요";
        Label(34,476,553,hint,15,paper);
        Button(CloseButton,pending>=0 ? "선택으로 돌아가기   B" : "인벤토리 닫기   B / I");
    }

    void DrawChest()
    {
        Chest state=chests[room];
        if(state==Chest.None) return;
        bool closed=state==Chest.Closed;
        if(state!=Chest.Taken) Glow(Center,110,gold,.38f);
        Icon(closed?7:8,Center,60);
        if(closed)
        {
            string text=NearChest ? "[ E ]  상자 열기" : "보상 상자";
            if(Current==Room.Elite) text+="  ·  열쇠";
            Box(393,207,174,31,ink);
            Label(393,209,174,text,15,gold);
            return;
        }
        if(state!=Chest.Open) return;
        float t=Mathf.Clamp01((Time.time-lootStart)/.42f);
        string hint=Current==Room.Elite ? "열쇠 획득   /   보상 하나 선택" : "보상 하나 선택";
        Label(270,153,420,hint,17,gold);
        Label(270,185,420,"숫자 1 ~ 3   또는   아이템 옆에서 E",14,paper);
        for(int i=0;i<3;i++)
        {
            int id=offer[i];
            if(id<0) continue;
            Vector2 p=Vector2.Lerp(Center,DropSpot(i),t)-Vector2.up*(86*Mathf.Sin(t*Mathf.PI));
            Color c=ItemColor(id);
            Glow(p,60,c,.6f);
            Jewel(p.x,p.y+5*Mathf.Sin(Time.time*3+i),c,13);
            Jewel(p.x,p.y+5*Mathf.Sin(Time.time*3+i),paper,5);
            if(t<1) continue;
            bool near=Vector2.Distance(player,p)<=58;
            Tile(new Rect(p.x-69,p.y+24,138,58),c,near);
            Label(p.x-69,p.y+26,138,$"[{i+1}] {ItemName(id)}",14,paper);
            Label(p.x-69,p.y+53,138,IsSkill(id) ? TagLine(id) : GradeLabel(id),13,c);
            if(near) Label(260,217,440,TagLine(id)+"   "+effects[id],14,paper);
        }
    }
}
