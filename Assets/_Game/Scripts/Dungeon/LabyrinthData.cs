using System;
using UnityEngine;

namespace DarkFantasy.Data
{
    public enum LabyrinthKind { TrialLabyrinth, AwakeningLabyrinth }
    public enum RoomType { Entrance, Exit, Combat, Event, Rest, Shop, Elite, MiniBoss, Boss }

    [Serializable]
    public sealed class StageData
    {
        public EnemyData normal, elite, miniBoss, boss;
        [Min(1)] public int enemies = 2, elites = 1;
        [Min(.01f)] public float healthScale = 1, attackScale = 1;

        public EnemyData Enemy(RoomType type) => type switch
        {
            RoomType.Combat => normal, RoomType.Elite => elite,
            RoomType.MiniBoss => miniBoss, RoomType.Boss => boss, _ => null
        };
        public int Count(RoomType type) => type == RoomType.Combat ? enemies : type == RoomType.Elite ? elites : 1;
    }

    [Serializable]
    public sealed class FloorData
    {
        public StageData[] stages = new StageData[5];
    }

    [CreateAssetMenu(menuName = "Dark Fantasy/Labyrinth")]
    public sealed class LabyrinthData : ScriptableObject
    {
        public LabyrinthKind kind;
        public string displayName;
        public CurrencyType Reward => kind == LabyrinthKind.TrialLabyrinth ? CurrencyType.ManaStone : CurrencyType.AwakeningStone;
        public RoomController template;
        public FloorData[] floors = new FloorData[5];
        [Header("일반 방 확률 (%)")]
        [Range(0,100)] public int combat = 80, events = 5, rest = 5, shop = 5, elite = 5;
        [Header("연결 구조")]
        public bool allowCycles;
        [Range(0,9)] public int maximumJunctions = 3;
        [Range(1,100)] public int attempts = 24;
        [Tooltip("입구에서 보스방까지의 최소 통로 수"),Min(2)] public int minimumBossDistance = 3;
        public bool revealLayout = true;

        public bool ValidWeights => combat >= 0 && events >= 0 && rest >= 0 && shop >= 0 && elite >= 0 &&
            combat + events + rest + shop + elite == 100;

        void OnValidate()
        {
            if (!ValidWeights) Debug.LogWarning("일반 방 확률의 합계는 100%여야 합니다.",this);
        }

        public StageData Difficulty(int floor, int stage)
        {
            if (floor < 1 || floor > 5 || stage < 1 || stage > 5 || floors?.Length != 5 ||
                floors[floor-1]?.stages?.Length != 5) return null;
            return floors[floor-1].stages[stage-1];
        }
    }
}
