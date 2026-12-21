using System;
using UnityEngine;
using UnityEngine.InputSystem;
using InputKey = UnityEngine.InputSystem.Key;

public sealed partial class Adventure
{
    string pendingSeed = "";

    void SeedInput(Keyboard keys)
    {
        if (keys.backspaceKey.wasPressedThisFrame && pendingSeed.Length>0)
            pendingSeed=pendingSeed.Substring(0,pendingSeed.Length-1);
        for (int digit=0;digit<=9;digit++)
        {
            var key = digit==0 ? InputKey.Digit0 : (InputKey)((int)InputKey.Digit1+digit-1);
            var pad = digit==0 ? InputKey.Numpad0 : (InputKey)((int)InputKey.Numpad1+digit-1);
            if (keys[key].wasPressedThisFrame || keys[pad].wasPressedThisFrame) AppendDigit(digit);
        }
        if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame) ApplySeed();
    }

    void AppendDigit(int digit)
    {
        if (pendingSeed.Length==6) pendingSeed="";
        if (digit!=0 || pendingSeed.Length!=0) pendingSeed+=digit.ToString();
    }

    void ApplySeed()
    {
        if (run.stage!=0 || pendingSeed.Length!=6) return;
        run.seed=int.Parse(pendingSeed);
        run.note=$"시드 {run.seed} 적용 · 오른쪽 성문에서 시작하세요.";
        dirty=true;
        panel="";
    }

    void SeedPanel()
    {
        Label(0,159,920,"100000부터 999999까지 입력하세요. 같은 번호로 같은 던전을 탐험할 수 있어요.",Pale,19,true);
        Label(0,217,920,pendingSeed.PadRight(6,'_'),Gold,34,true,50);
        for(int i=0;i<10;i++)
        {
            int digit=(i+1)%10;
            if(Button(115+i*70,292,60,digit.ToString())) AppendDigit(digit);
        }
        if(Button(158,370,184,"지우기")) pendingSeed="";
        if(Button(366,370,184,"무작위")) pendingSeed=DungeonLayout.NewSeed().ToString();
        if(Button(574,370,184,"적용   Enter",pendingSeed.Length==6)) ApplySeed();
        Label(0,432,920,"시드는 방과 복도, 층 테마, 수호자와 이벤트 배치에만 적용됩니다.",Dim,17,true);
    }

    void DungeonMap()
    {
        const int cell=26, left=20, top=126;
        Color floor=Color.HSVToRGB((run.theme*.269f+.72f)%1,.22f,.37f);
        Color wall=Color.Lerp(floor,Ink,.58f);
        Color edge=Color.Lerp(floor,Gold,.26f);
        Fill(left-2,top-2,cell*run.Columns+4,cell*run.Rows+4,new Color32(10,8,13,255));
        for(int j=0;j<run.Rows;j++)
        for(int i=0;i<run.Columns;i++)
        {
            int x=left+i*cell, y=top+j*cell;
            char t=run.Tile(i,j);
            if(t=='#')
            {
                bool front=run.Tile(i,j+1)!='#';
                if(!front && run.Tile(i+1,j)=='#' && run.Tile(i-1,j)=='#' && run.Tile(i,j-1)=='#') continue;
                bool lit=run.Seen(i,j+1) || run.Seen(i,j-1) || run.Seen(i+1,j) || run.Seen(i-1,j);
                if(!lit)
                {
                    Fill(x,y,cell-1,cell-1,Ink);
                    Fill(x,y,cell-1,2,wall);
                    continue;
                }
                Fill(x,y,cell-1,cell-1,wall);
                Fill(x,y,cell-1,front?4:2,front?edge:floor);
                if(front)
                {
                    Fill(x,y+13,cell-1,2,Ink);
                    Fill(x+12,y+14,2,12,Ink);
                }
                continue;
            }
            bool hero=run.x==i && run.y==j;
            bool adjacent=Math.Abs(i-run.x)+Math.Abs(j-run.y)==1;
            // Keep adjacent dark tiles clickable, just like WASD movement.
            if(adjacent && GUI.Button(new Rect(x,y,cell,cell),"",GUIStyle.none))
            {
                Move(i-run.x,j-run.y);
                GUIUtility.ExitGUI();
            }
            if (!run.Seen(i,j))
            {
                Fill(x,y,cell-1,cell-1,new Color32(38,34,44,255));
                if (adjacent) Fill(x+5,y+3,cell-10,2,Gold);
                continue;
            }
            Color slab=Color.Lerp(floor,Ink,((17*i+7*j)%5)*.045f);
            Fill(x,y,cell-1,cell-1,hero?Gold:slab);
            Fill(x+2,y+1,cell-5,2,adjacent?Gold:edge);
            if(hero)
            {
                Fill(x+2,y+2,cell-5,cell-5,Wine);
                DungeonArt.Actor(x-1,y-2,28,0,cast);
            }
            else switch(t)
            {
                case 'M':
                    Fill(x,y,25,25,Wine);
                    DungeonArt.Actor(x-1,y-2,28,EnemySprite,cast);
                    break;
                case 'G':
                    Fill(x,y,25,25,new Color32(26,96,94,255));
                    DungeonArt.Prop(x,y,25,4,props);
                    break;
                case 'T': DungeonArt.Prop(x,y,25,3,props); break;
                case 'E': Label(x,y-1,25,"?",Gold,23,true,26); break;
                default: Fill(x+5+(i*7+j*5)%12,y+15,4,2,wall); break;
            }
        }
    }

    void DungeonSidebar()
    {
        int visited=0;
        foreach(var room in run.chambers)
            if(run.Seen(room.xMin,room.yMin)) visited++;
        Label(640,109,126,"미니맵",Gold,21);
        Label(750,109,148,$"탐험  {visited} / {run.chambers.Length}",Pale,17,true);
        Fill(640,147,250,137,Slate);
        Fill(642,149,246,133,new Color32(10,8,13,255));
        const int left=673,top=155,step=8;
        for(int j=0;j<run.Rows;j++)
        for(int i=0;i<run.Columns;i++)
        {
            char tile=run.Tile(i,j);
            if(tile=='#') continue;
            int x=left+i*step,y=top+j*step;
            Color color=!run.Seen(i,j) ? new Color32(49,43,56,255) : tile switch
            {
                'M' => new Color32(248,74,72,255),
                'T' => new Color32(255,165,47,255),
                'E' => new Color32(199,145,255,255),
                'G' => new Color32(72,245,202,255),
                _ => new Color32(146,128,107,255)
            };
            Fill(x,y,step,step,color);
        }
        int px=left+run.x*step,py=top+run.y*step;
        Fill(px-2,py-2,12,12,Ink);
        Fill(px-1,py-1,10,10,Gold);
        Fill(px+1,py+1,6,6,Color.white);

        string objective=run.defeated ? "성문이 열렸습니다" : run.Boss ? "보스 처치" : "수호자 처치";
        string quest=run.quest<0 ? "" : run.quest==3 ? "   ·   의뢰 완료" : $"   ·   의뢰 {run.quest}/3";
        Label(640,286,260,objective+quest,Pale,17);
        Label(640,314,260,run.FloorBonus,Gold,16);
        Label(640,343,260,$"시드  {run.seed}",Dim,16);
        char here=run.Tile(run.x,run.y);
        if(Button(640,385,250,"F   "+NameOf(here),here!='.')) Interact();
        if(Button(640,438,250,"I   가방")) panel="가방";
        if(Button(640,491,250,"Esc   메뉴")) panel="휴식";
    }
}
