using Labyrinth.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

public partial class TideGarden
{
    static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    readonly Color ink = Hex(0x0b0a12), paper = Hex(0xfff6d8), dim = Hex(0xb9aeb5);
    readonly Color[] colors = { Hex(0x84dbce), Hex(0xb4d58e), Hex(0xf0c67d), Hex(0xff8665) };
    Texture2D[] icons;
    Font font;
    GUIStyle style;
    static float Scale => Mathf.Min(Screen.width / 960f, Screen.height / 540f);
    static Vector2 Margin => new Vector2(Screen.width, Screen.height) * .5f - new Vector2(480,270) * Scale;
    static Rect Card(int i) => new Rect(54+i*290,156,272,200);
    static Vector2 Pointer
    {
        get
        {
            if (Mouse.current == null) return Vector2.zero;
            var p = Mouse.current.position.ReadValue();
            return (new Vector2(p.x, Screen.height - p.y) - Margin) / Scale;
        }
    }

    Texture2D Pixel(string rows, Color body, Color light)
    {
        string[] lines = rows.Split('/');
        int w = lines[0].Length;
        var tex = new Texture2D(w, lines.Length, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        for (int y = 0; y < lines.Length; y++)
        for (int x = 0; x < w; x++)
        {
            char c = lines[y][x];
            tex.SetPixel(x, lines.Length - y - 1, c == '.' ? Color.clear :
                c == '#' ? ink : c == 'o' ? paper : c == '+' ? light : body);
        }
        tex.Apply();
        return tex;
    }

    void Awake()
    {
        LoadRoster();
        tuning=Resources.Load<CombatTuning>("Combat/PlayerCombat");
        actions=new PlayerActions(tuning);
        font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 22);
        BuildStone();
        icons = new[] {
            Pixel("....++...../...+**+..../..+****+.../.+**++**+../.+*####*+../.*#o##o#*../.**####**../..+****+.../.*+*++*+*../**+****+**./..##..##...", Hex(0x934253), gold),
            Pixel("............./....#####..../#..#+++++#..#/*##*******##*/.**#o***o#**./..#*******#../...#o***o#.../...#######..o/..*#+++#+*..o/..*#***##*#o./...##.##..#../..***.***....", Hex(0x65a64e), Hex(0xa8d561)),
            Pixel("..#.......#../..*#.....#*../..**#####**../..#*******#../..#o#***#o#../...**+++**.../...#++#++#.../....#####..+./..**#***#*.+./.*..#+++#.*.+/..**#***#..+./...**..**.+..", Hex(0xb85836), Hex(0xe8a459)),
            Pixel(".*...+...*./.**.+++ .**/.+**+++**+./..#*****#../.#*#####*#./#*#+ooo+#*#/#**#####**#/.#*******#./+.*#***#*.+/.*..+.+..*./*..+...+..*".Replace(" ", "."), Hex(0xdb4780), colors[2]),
            Pixel("....+..../...+*+.../..+*o*+../.+*ooo*+./+*ooooo*+/.+*ooo*+./..+*o*+../...+*+.../....+....", colors[0], Hex(0x239dbb)),
            Pixel("....*..../...**..../...**..*./.*.**.**./.****+**./**+*++**./**+++++**/.*++o++*./..+ooo+../...+++...",Hex(0xff6826),Hex(0xffc24f)),
            Pixel("..o.......o../..*#+++++#*../..#*******#../..*#o***o#*../..*********../.o**#####**o./.*oo*****oo*./++*#######*++/+++#*****#+++/.*##+++++##*./.**#*****#**./...##...##.../..***...***..", Hex(0x74904d), Hex(0xb2774f)),
            Pixel("............./..#########../.#+++++++++#./.#*+*****+*#./.#*+*****+*#./.#++++o++++#./.#***+#+***#./.#*+*****+*#./.#*+*****+*#./.#+++++++++#./..#########../............./.............", Hex(0x94461f), Hex(0xebb452)),
            Pixel("..#########../.#+++++++++#./.#*#######*#./.#*#######*#./.###########./.#++#####++#./.#+++++++++#./.#*+**o**+*#./.#*+*****+*#./.#+++++++++#./..#########../............./.............", Hex(0x693a26), Hex(0xba8140)),
            Pixel(".....++..../...+++**.../..+****+.../.+**####+../.+*#o##o#../.**######../..++++++.../..*+***+*../.*+*+++*+*./++**###**++/..##...##..",Hex(0x287a71),colors[0]),
            Pixel("...**...+../..+**+..*../.+****+.*../.+####+.*../.*#o#o#.*../.*#####.*../..++++..*../.**++**.+../.*+**+*.*../..****..*../..##.#..+..",Hex(0x5369a8),gold)
        };
    }

    void OnDestroy()
    {
        Destroy(village);
        Destroy(outline);
        Destroy(masonry);
        Destroy(lightFalloff);
        Destroy(crest);
        foreach (var icon in icons) Destroy(icon);
        if (font) Destroy(font);
    }

    static void Box(float x, float y, float w, float h, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(new Rect(x,y,w,h), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    void Icon(int index, Vector2 p, float size)
    {
        GUI.DrawTexture(new Rect(p.x-size/2, p.y-size/2, size, size), icons[index]);
    }

    void Label(float x, float y, float w, string value, int size, Color color)
    {
        style.fontSize = size;
        style.normal.textColor = color;
        GUI.Label(new Rect(x,y,w,size+12), value, style);
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        style ??= new GUIStyle(GUI.skin.label) { font = font, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        var old = GUI.matrix;
        Box(0,0,Screen.width,Screen.height,ink);
        GUI.matrix = Matrix4x4.TRS(Margin, Quaternion.identity, new Vector3(Scale,Scale,1));
        if(phase==Phase.Town || phase==Phase.Tavern || phase==Phase.Guild)
        { TownView(); GUI.matrix=old; return; }
        if(phase==Phase.Loading) { GUI.matrix=old; return; }
        if(phase==Phase.Fight || phase==Phase.Explore || phase==Phase.Pause) Arena();
        if (viewingMap) DungeonMap();
        else if (phase == Phase.Bag) Backpack();
        else if (phase != Phase.Fight && phase != Phase.Explore) Banner();
        GUI.matrix = old;
    }

    readonly string[] monsterNames = { "고블린", "코볼트", "파수꾼", "오크" };
    void Arena()
    {
        var screen=GUI.matrix;
        GUI.matrix=screen*Matrix4x4.Translate(-ViewOffset);
        Chamber();
        if (phase==Phase.Explore || phase==Phase.Fight) DrawDoors();
        if(phase==Phase.Explore) DrawChest();
        foreach (var e in enemies)
        {
            if (e.kind!=Breed.Guardian)
                Label(e.pos.x-36,e.pos.y-e.Radius-29,72,monsterNames[(int)e.kind],11,paper);
            Glow(e.pos,42,colors[3],.24f);
            GUI.color = e.flash > 0 ? new Color(1,.4f,.4f) : Color.white;
            Icon(e.kind==Breed.Orc ? 6 : 1+(int)e.kind,e.pos,e.Radius*2.6f);
            GUI.color = Color.white;
            if(e.kind==Breed.Orc && e.timer<=.65f)
            {
                for(int n=3;n<=12;n++)
                {
                    Vector2 p=e.pos+e.chargeDir*(n*16);
                    if(!Inside(p)) break;
                    Box(p.x-3,p.y-3,6,6,colors[3]);
                }
            }
            if (e.kind!=Breed.Goblin && e.timer < .4f) Box(e.pos.x-4,e.pos.y-e.Radius-9,8,6,colors[2]);
        }
        if (phase == Phase.Explore || phase == Phase.Fight || phase == Phase.Pause)
        {
            DrawAfterimages();
            if (actions.Grace > 0 && Mathf.Sin(Time.time*32)>0) GUI.color = new Color(1,1,1,.5f);
            Icon(HeroIcon,player,44);
            GUI.color = Color.white;
            DrawWeapon();
        }
        foreach (var s in shots)
        {
            float r = s.fireball ? 10 : s.hostile ? 6 : 4;
            Glow(s.pos,r*5,s.fireball || s.hostile ? colors[3] : colors[0],.55f);
            Box(s.pos.x-r,s.pos.y-r,r*2,r*2,s.fireball ? colors[3] : s.hostile ? Hex(0xff505f) : colors[0]);
            Box(s.pos.x-2,s.pos.y-2,4,4,paper);
        }
        if (castFlash>0) Label(player.x-90,player.y-55,180,lastCast,15,colors[0]);
        DrawFeedback();
        GUI.matrix=screen;
        Box(0,0,960,62,ink);
        Box(0,497,960,43,ink);
        float padX=Margin.x/Scale, padY=Margin.y/Scale;
        if(padX>0) { Box(-padX,0,padX,540,ink); Box(960,0,padX,540,ink); }
        if(padY>0) { Box(0,-padY,960,padY,ink); Box(0,540,960,padY,ink); }
        foreach(var e in enemies)
            if(e.kind==Breed.Guardian)
            {
                Box(369,72,222,7,ink);
                Box(370,73,e.hp,5,Hex(0xf56085));
            }
        RoomRadar();
        if(phase==Phase.Fight)
        {
            Color tint=signature.Active ? colors[3] : signature.Cooldown>0 ? dim : gold;
            string status=signature.Active ? $"발동 {signature.Remaining:0.0}초" :
                signature.Cooldown>0 ? $"{signature.Cooldown:0.0}초" : "준비";
            Box(18,76,203,46,ink);
            Label(18,81,203,$"Q   {Selected.skillName}   {status}",15,tint);
            float fill=signature.Active ? signature.Remaining/Selected.duration : 1-signature.Cooldown/Selected.cooldown;
            Box(25,114,189,4,Panel);
            Box(25,114,189*fill,4,tint);
        }
        Rule(22,59,916);
        Rule(22,499,916);
        Jewel(30,28,Hex(0xd25159),9);
        Label(42,13,80,$"{hp} / {MaxHp}",16,paper);
        for (int i=0;i<MaxHp;i++)
        {
            Box(119+i*9,22,8,14,i<hp ? Hex(0xb33549) : Panel);
            Box(119+i*9,22,8,4,i<hp ? Hex(0xf08378) : bronze);
        }
        Label(279,14,94,"보호막 "+shield,14,colors[0]);
        Label(372,0,216,$"미 궁    /    {room+1:D2}",13,gold);
        Label(380,19,200,training ? "훈련장  R 재시작" : roomNames[(int)Current],21,paper);
        Label(581,14,120,phase==Phase.Explore ? $"열쇠  {keys} / 2" : "남은 적  "+enemies.Count,15,paper);
        Label(716,14,64,"돌진",15,gold);
        Box(790,24,134,9,Panel);
        Box(790,24,134*(1-Mathf.Clamp01(actions.Cooldown/DashDelay)),9,gold);
        Jewel(924,28,gold);
        int column=0;
        foreach(var entry in Catalog.definitions)
        {
            var p=Synergies.Progress[entry.tag];
            int x=12+column++*89;
            var color=tagColors[(int)entry.tag];
            Jewel(x,519,color,p.ActiveTier>0?4:2);
            Label(x+4,505,82,$"{tagLabels[(int)entry.tag]} {p.Display}",12,color);
        }
        Label(460,505,485,phase==Phase.Explore ? "WASD 이동    E 상자 열기 / 줍기    M 지도    B 가방    SPACE 돌진" :
             $"{Selected.weaponName}   J 자동 / 좌클릭 조준    Q 전용기    SPACE 돌진    B 가방",13,dim);
    }

    void Shade()
    {
        Box(0,0,960,540,new Color(.035f,.03f,.055f,.96f));
        Glow(new Vector2(480,0),560,Hex(0x624657),.32f);
        Rule(32,521,896);
    }

    void Banner()
    {
        if(phase==Phase.Pause) Shade();
        else Hall();
        string title=phase==Phase.Lost ? "탐험 종료" : phase==Phase.Won ? (training?"훈련 완료":"미궁 돌파") : "일시정지";
        Label(0,91,960,"L  A  B  Y  R  I  N  T  H",16,gold);
        Label(4,135,960,title,56,ink);
        Label(0,130,960,title,56,paper);
        Rule(330,248,300);
        Label(0,268,960,training?"J 기본 공격  /  Q 전용기  /  SPACE 돌진  /  ESC 후 R 마을 복귀":"마을에 돌아가면 탐험 장비는 초기화되고 의뢰 기록은 유지됩니다",16,paper);
        Button(new Rect(340,332,280,52), phase==Phase.Pause ? "계속하기    ENTER" :
            training ? "다시 훈련    ENTER" : "마을 복귀    ENTER");
        if(phase==Phase.Pause) Label(0,395,960,"R    탐험을 끝내고 마을로 복귀",16,gold);
        Box(110,459,740,48,ink);
        Label(110,469,740,"WASD 이동    M 지도    B 가방    J 기본 공격    Q 전용기    SPACE 돌진",15,dim);
    }
}
