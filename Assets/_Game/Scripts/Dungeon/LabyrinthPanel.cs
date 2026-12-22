using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    [RequireComponent(typeof(LabyrinthManager))]
    public sealed class LabyrinthPanel : MonoBehaviour
    {
        static readonly string[] names = { "입구","출구","전투","이벤트","휴식","상점","정예","중간 보스","보스" };
        static readonly string[] icons = { "입","출","전","사","휴","상","정","중","보" };
        static readonly Color gold = new(1,.8f,.43f), mint = new(.37f,.94f,.85f), ink = new(.043f,.046f,.09f,.96f);
        LabyrinthManager manager;
        GUIStyle text, title, node;
        Font font;
        string heading, status, objective, info, result;
        int lastRemaining = -1;
        Vector2 origin;
        float pitch;
        readonly Vector2[] cells = new Vector2[9];
        StageRuntimeData mapped;

        void Awake() => manager = GetComponent<LabyrinthManager>();

        void OnEnable()
        {
            manager.RoomEntered += Refresh;
            manager.RoomCleared += Refresh;
            manager.OnLabyrinthEnded += End;
        }

        void OnDisable()
        {
            manager.RoomEntered -= Refresh;
            manager.RoomCleared -= Refresh;
            manager.OnLabyrinthEnded -= End;
        }

        void OnDestroy() { if (font) Destroy(font); }

        void End()
        {
            result = manager.Run.Cleared ? "미궁 클리어" : "미궁 도전 실패";
            if (manager.Run.Cleared && manager.Run.Data.kind == LabyrinthKind.TrialLabyrinth)
                result += "    ·    각성의 미궁 해금";
        }

        void Update()
        {
            if (!manager.Current || manager.Run.Ended) return;
            if (manager.Current.Room.State == RoomState.InCombat && manager.Current.Spawner.Remaining != lastRemaining)
                Refresh(manager.Current.Room);
        }

        void Refresh(RoomRuntimeData room)
        {
            var run = manager.Run;
            result = null;
            var graph = run.Stage;
            if (mapped != graph)
            {
                mapped = graph;
                Vector2Int lo=graph.Rooms[0].Cell, hi=lo;
                foreach (var r in graph.Rooms) { lo=Vector2Int.Min(lo,r.Cell); hi=Vector2Int.Max(hi,r.Cell); }
                pitch = Mathf.Min(49, 270f/Mathf.Max(1,hi.x-lo.x), 224f/Mathf.Max(1,hi.y-lo.y));
                origin = new Vector2(178,253) - new Vector2(lo.x+hi.x,-lo.y-hi.y)*(.5f*pitch);
                for (int i=0;i<graph.Rooms.Count;i++) cells[i]=Point(graph.Rooms[i]);
                heading = $"{run.Data.displayName}     {run.Floor}층  ·  {run.StageNumber} 스테이지";
                info = $"시드  {run.Seed}    /    방 {graph.Rooms.Count}개    /    출구 {graph.Exit.Distance}칸";
            }
            lastRemaining = room.State==RoomState.InCombat ? manager.Current.Spawner.Remaining : 0;
            string state = lastRemaining>0 ? $"전투 중   {lastRemaining}마리 남음" : room.Cleared ? "완료" : "탐색 중";
            var gate = graph.Guardian;
            string boss = gate == null ? "일반 스테이지" :
                (run.Final ? "최종 보스" : names[(int)gate.Type]) + (gate.Cleared ? " 처치 완료" : " 미처치");
            status = $"{names[(int)room.Type]}    /    {state}\n{boss}    ·    출구 {(graph.ExitReady?"활성":"잠김")}";
            objective = room.Type switch
            {
                RoomType.Exit => graph.ExitReady ? "중앙의 금빛 발판에서 E  ·  다음으로" : "보스를 먼저 처치하세요",
                RoomType.Event => room.Cleared ? "이벤트 완료" : "이벤트 진행 중   ·   E 시험 완료",
                RoomType.Rest => "E   휴식 요청  ·  회복량 미설정",
                RoomType.Shop => "E   상점 요청  ·  거래 미구현",
                _ => lastRemaining>0 ? "적을 모두 처치하면 문이 열립니다" : "청록색 문으로 이동하세요"
            };
        }

        Vector2 Point(RoomRuntimeData room) => origin+new Vector2(room.Cell.x,-room.Cell.y)*pitch;
        bool Visible(RoomRuntimeData room) => room.Visited || manager.Run.Data.revealLayout;
        static void Box(Rect rect,Color color)
        {
            GUI.color=color;
            GUI.DrawTexture(rect,Texture2D.whiteTexture);
            GUI.color=Color.white;
        }

        void Label(float x,float y,string value,Color color,bool large=false)
        {
            GUI.color=color;
            GUI.Label(new Rect(x,y,480,55),value,large?title:text);
            GUI.color=Color.white;
        }

        void OnGUI()
        {
            if (Event.current.type!=EventType.Repaint) return;
            if (text==null)
            {
                font=Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Arial"},16);
                text=new GUIStyle(GUI.skin.label){font=font,fontSize=16,fontStyle=FontStyle.Bold};
                title=new GUIStyle(text){fontSize=20};
                node=new GUIStyle(text){alignment=TextAnchor.MiddleCenter};
            }
            var saved=GUI.matrix;
            float scale=Mathf.Min(Screen.width/1580f,Screen.height/870f);
            GUI.matrix=Matrix4x4.TRS(new Vector3(14*scale,14*scale,0),Quaternion.identity,Vector3.one*scale);
            if (!manager.Current)
            {
                Box(new Rect(0,0,360,65),ink);
                Label(14,18,manager.CanEnter(manager.selection)?"미궁 설정 확인 필요":"잠김  ·  시련의 미궁 5-5 클리어 필요",gold);
            }
            else
            {
                Box(new Rect(0,0,356,548),ink);
                Box(new Rect(0,0,356,3),gold);
                Label(15,12,heading,gold,true);
                Label(15,48,status,Color.white);
                Label(15,94,objective,mint);
                DrawMap();
                Label(15,396,"금색 현재 위치   ·   청록 완료   ·   ? 미방문",gold);
                Label(15,426,info,Color.white);
                Label(15,456,"V  인벤토리     E  상호작용",mint);
#if UNITY_EDITOR
                Label(15,489,"F9  재생성     F10  열린 출구로 이동\nInspector에서 층 · 스테이지 · 시드 선택",Color.gray);
#endif
                if (result!=null)
                {
                    float x=Screen.width/scale*.5f-244, y=Screen.height/scale*.5f-57;
                    Box(new Rect(x,y,460,96),ink);
                    Label(x+20,y+14,result,gold,true);
                    Label(x+20,y+53,heading,Color.white);
                }
            }
            GUI.matrix=saved;
        }

        void DrawMap()
        {
            var rooms = mapped.Rooms;
            for (int i=0;i<rooms.Count;i++)
            {
                var r=rooms[i];
                if (!Visible(r)) continue;
                foreach (var neighbor in r.Links)
                {
                    if (!Visible(neighbor) || neighbor.Cell.x<r.Cell.x || neighbor.Cell.y<r.Cell.y) continue;
                    var a=cells[i]; var b=Point(neighbor);
                    Box(new Rect(Mathf.Min(a.x,b.x)-2,Mathf.Min(a.y,b.y)-2,Mathf.Abs(a.x-b.x)+4,Mathf.Abs(a.y-b.y)+4),Color.gray);
                }
            }
            float side=Mathf.Min(32,pitch-5);
            for (int i=0;i<rooms.Count;i++)
            {
                var r=rooms[i];
                if (!Visible(r)) continue;
                var box = new Rect(cells[i].x-side/2,cells[i].y-side/2,side,side);
                Box(box,manager.Current.Room==r ? gold : r.Cleared ? mint : r.Visited ? Color.white : Color.gray);
                Box(new Rect(box.x+2,box.y+2,side-4,side-4),manager.Current.Room==r?new Color(.44f,.29f,.11f):ink);
                GUI.Label(box,r.Visited ? icons[(int)r.Type] : "?",node);
            }
        }
    }
}
