using System;
using System.Collections.Generic;
using DarkFantasy.Data;
using UnityEngine;
using Random = System.Random;

namespace DarkFantasy
{
    public enum RoomState { Unvisited, Entered, InCombat, Cleared }
    public enum InteractionState { Pending, Running, Complete }

    public sealed class RoomRuntimeData
    {
        public bool MerchantUsed {get;internal set;}
        public bool SkillMerchant {get;internal set;}
        public CaveLayout Cave {get;internal set;}
        // 스테이지 기준점에서 본 방 중앙과, 통로 절반까지 포함한 격자 크기
        public Vector2Int Center {get;internal set;}
        public Vector2Int Grid {get;internal set;}
        public readonly Vector2Int Cell;
        public readonly List<RoomRuntimeData> Links = new(4);
        public RoomType Type { get; internal set; }
        public RoomState State { get; internal set; }
        public InteractionState Interaction { get; internal set; }
        internal bool chestChecked;
        public RewardOffer Chest { get; internal set; }
        public RewardOffer Shop { get; internal set; }
        // 엘리트 방에서 만난 임프 상인. 우리에서 풀어 준 뒤 거래할 수 있다.
        public RewardOffer Imp { get; internal set; }
        public bool ImpRescued { get; internal set; }
        public bool Visited => State != RoomState.Unvisited;
        public bool Cleared => State == RoomState.Cleared;
        public bool Combat => Type is RoomType.Combat or RoomType.Elite or RoomType.MiniBoss or RoomType.Boss;
        public int Distance { get; internal set; } = -1;
        public bool HasExit => Type == RoomType.Exit || (Cleared && Type is RoomType.MiniBoss or RoomType.Boss);
        internal RoomRuntimeData(Vector2Int cell) => Cell = cell;

        public RoomRuntimeData Neighbor(Vector2Int direction)
        {
            foreach (var other in Links) if (other.Cell == Cell + direction) return other;
            return null;
        }
    }

    public sealed class StageRuntimeData
    {
        public readonly List<RoomRuntimeData> Rooms = new(9);
        public RoomRuntimeData Entrance, Destination, Guardian;
        public bool ExitReady => Destination.HasExit;
        public RoomRuntimeData Exit => ExitReady ? Destination : null;
        public int Junctions { get; internal set; }
    }

    public static class StageGenerator
    {
        static readonly Vector2Int[] directions = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

        public static StageRuntimeData Generate(LabyrinthData data, int seed, int floor, int stage)
        {
            if (!data || !data.ValidWeights || floor < 1 || floor > 5 || stage < 1 || stage > 5)
                throw new ArgumentException("미궁 확률 또는 층·스테이지 번호 오류");
            // 스테이지별 난수열은 전투와 이전 스테이지의 탐색 순서에 영향을 받지 않는다.
            var random = new Random(unchecked(seed + ((floor-1)*5 + stage)*-1640531527));
            int count = random.Next(6,10);
            for (int i=0; i<Mathf.Clamp(data.attempts,1,100); i++)
            {
                var graph = Build(data,random,count);
                if (graph == null) continue;
                ChooseEnds(graph,random);
                if (stage == 3 || stage == 5)
                {
                    // 별도 출구방을 두지 않고 최장 거리 방을 보스에게 배정한다.
                    if (graph.Destination.Distance < Mathf.Max(2,data.minimumBossDistance)) continue;
                    graph.Guardian = graph.Destination;
                    graph.Guardian.Type = stage == 3 ? RoomType.MiniBoss : RoomType.Boss;
                }
                else graph.Destination.Type = RoomType.Exit;
                // 엘리트 방은 확률과 관계없이 스테이지마다 정확히 하나다.
                var middle=graph.Rooms.FindAll(x=>x!=graph.Entrance && x!=graph.Destination);
                var elite=middle[random.Next(middle.Count)];
                foreach (var room in middle)
                    room.Type = room == elite ? RoomType.Elite : Roll(data,random.Next(100));
                // 상인은 방 유형 추첨과 별도로 배치하며 미니맵에는 표시하지 않는다.
                var merchant=new Random(unchecked(seed+floor*599));
                if (stage==merchant.Next(1,6))
                {
                    middle[merchant.Next(middle.Count)].SkillMerchant=true;
                }
                return graph;
            }
            throw new InvalidOperationException("제한된 시도 안에 방 연결 조건을 만족하지 못했습니다.");
        }

        static RoomType Roll(LabyrinthData d,int n)
        {
            if (n < d.combat) return RoomType.Combat;
            if ((n -= d.combat) < d.events) return RoomType.Event;
            if (n - d.events < d.rest) return RoomType.Rest;
            return RoomType.Shop;
        }

        // 미개척 이웃 하나를 기존 방에 연결하므로 고립된 방이 생기지 않는다.
        static StageRuntimeData Build(LabyrinthData d,Random rng,int count)
        {
            var g = new StageRuntimeData();
            var occupied = new Dictionary<Vector2Int,RoomRuntimeData>();
            var options = new List<(RoomRuntimeData from,Vector2Int cell)>();
            var root = new RoomRuntimeData(Vector2Int.zero);
            occupied.Add(root.Cell,root);
            g.Rooms.Add(root);
            while (g.Rooms.Count < count)
            {
                options.Clear();
                foreach (var room in g.Rooms)
                {
                    if (room.Links.Count == 2 && g.Junctions >= d.maximumJunctions) continue;
                    foreach (var dir in directions)
                        if (!occupied.ContainsKey(room.Cell+dir)) options.Add((room,room.Cell+dir));
                }
                if (options.Count == 0) return null;
                var edge = options[rng.Next(options.Count)];
                var next = new RoomRuntimeData(edge.cell);
                occupied.Add(edge.cell,next);
                g.Rooms.Add(next);
                Link(g,edge.from,next);
            }
            if (d.allowCycles)
                foreach (var a in g.Rooms)
                    for (int i=0;i<2;i++)
                    {
                        if (!occupied.TryGetValue(a.Cell+directions[i],out var b) || a.Links.Contains(b)) continue;
                        int extra = (a.Links.Count==2 ? 1 : 0) + (b.Links.Count==2 ? 1 : 0);
                        if (g.Junctions+extra <= d.maximumJunctions && rng.Next(2)==0) Link(g,a,b);
                    }
            return g;
        }

        static void Link(StageRuntimeData g, RoomRuntimeData a, RoomRuntimeData b)
        {
            a.Links.Add(b);
            b.Links.Add(a);
            if (a.Links.Count==3) g.Junctions++;
            if (b.Links.Count==3) g.Junctions++;
        }

        // 순환 연결까지 확정한 후 BFS로 최단 거리를 구하고 최장 거리 동점 중 하나를 뽑는다.
        static void ChooseEnds(StageRuntimeData g, Random rng)
        {
            var queue = new Queue<RoomRuntimeData>();
            var start = g.Rooms[rng.Next(g.Rooms.Count)];
            g.Entrance = start;
            start.Type = RoomType.Entrance;
            start.Distance = 0;
            queue.Enqueue(start);
            int max = 0, ties = 0;
            while (queue.Count > 0)
            {
                var room = queue.Dequeue();
                foreach (var next in room.Links)
                {
                    if (next.Distance >= 0) continue;
                    next.Distance = room.Distance+1;
                    queue.Enqueue(next);
                    if (next.Distance > max) { max = next.Distance; ties = 0; }
                    if (next.Distance == max && rng.Next(++ties)==0) g.Destination = next;
                }
            }
        }
    }
}
