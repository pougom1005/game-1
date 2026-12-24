using UnityEditor;
using UnityEngine;
using DarkFantasy.Data;
using System.Linq;
using System.Collections.Generic;

namespace DarkFantasy.Tests
{
    public static class LabyrinthChecks
    {
        // 실제 설정 파일을 바꾸지 않고 순환 및 분기 제한을 번갈아 검사한다.
        [MenuItem("Tools/Dark Fantasy/Check 10000 Labyrinth Layouts")]
        public static void Validate()
        {
            var source = AssetDatabase.LoadAssetAtPath<LabyrinthData>(
                "Assets/_Game/ScriptableObjects/Labyrinths/TrialLabyrinth.asset");
            var data = Object.Instantiate(source);
            try { CheckLayouts(data); }
            finally { Object.DestroyImmediate(data); }
        }

        static int Distance(RoomRuntimeData start, RoomRuntimeData goal)
        {
            var queue = new Queue<RoomRuntimeData>();
            var distance = new Dictionary<RoomRuntimeData,int>();
            queue.Enqueue(start);
            distance[start] = 0;
            while (queue.Count > 0)
            {
                var room = queue.Dequeue();
                if (room == goal) return distance[room];
                foreach (var neighbor in room.Links)
                {
                    if (distance.ContainsKey(neighbor)) continue;
                    distance[neighbor] = distance[room]+1;
                    queue.Enqueue(neighbor);
                }
            }
            return -1;
        }

        static void CheckLayouts(LabyrinthData data)
        {
            int[] sizes = new int[4], types = new int[9];
            var starts = new HashSet<Vector2Int>();
            int cycles = 0;
            for (int i=0; i<10000; i++)
            {
                int floor=i/5%5+1, stage=i%5+1, seed=unchecked(i*391097);
                data.allowCycles = i%2 == 0;
                data.maximumJunctions = i%4;
                var g = StageGenerator.Generate(data,seed,floor,stage);
                var replay = StageGenerator.Generate(data,seed,floor,stage);
                void Check(bool valid,string reason)
                {
                    if (!valid) throw new System.Exception($"{floor}-{stage} Seed {seed} / {reason}");
                }

                int n = g.Rooms.Count;
                Check(n>=6 && n<=9 && replay.Rooms.Count==n,"방 개수");
                sizes[n-6]++;
                starts.Add(g.Entrance.Cell);
                Check(g.Rooms.Select(r=>r.Cell).Distinct().Count()==n,"좌표 중복");
                Check(g.Rooms.Count(r=>r.Type==RoomType.Entrance)==1 &&
                    g.Rooms.Count(r=>r.Type==RoomType.Exit)==(stage is 3 or 5 ? 0 : 1),"입구 및 출구");
                Check(g.Rooms.Count(r=>r.Type==RoomType.MiniBoss)==(stage==3?1:0) &&
                    g.Rooms.Count(r=>r.Type==RoomType.Boss)==(stage==5?1:0),"보스");
                Check(g.Rooms.Count(r=>r.Type==RoomType.Elite)==1,"엘리트 방");
                Check(g.Rooms.Count(r=>r.Links.Count>2)<=data.maximumJunctions,"분기");
                if (g.Rooms.Sum(r=>r.Links.Count)>2*n-2)
                {
                    cycles++;
                    Check(data.allowCycles,"순환");
                }
                for (int j=0; j<n; j++)
                {
                    var a=g.Rooms[j];
                    var b=replay.Rooms[j];
                    types[(int)a.Type]++;
                    Check(a.Cell==b.Cell && a.Type==b.Type &&
                        a.Links.Select(x=>x.Cell).SequenceEqual(b.Links.Select(x=>x.Cell)),"시드 재현");
                    Check(a.Distance>=0 && a.Distance==Distance(g.Entrance,a) && a.Distance<=g.Destination.Distance,"BFS");
                    foreach (var x in a.Links) Check((x.Cell-a.Cell).sqrMagnitude==1 && x.Links.Contains(a),"양방향 연결");
                }
                if (g.Guardian!=null)
                    Check(!g.ExitReady && g.Exit == null && g.Guardian == g.Destination &&
                        g.Guardian.Distance>=data.minimumBossDistance,"보스 거리");
                else Check(g.ExitReady && g.Exit==g.Destination,"일반 출구");
            }
            Debug.Log($"미궁 10,000쌍 통과 / 6~9개 {string.Join(",",sizes)} / RoomType 순서 {string.Join(",",types)} / 순환 {cycles} / 입구 좌표 {starts.Count}");
        }
    }
}
