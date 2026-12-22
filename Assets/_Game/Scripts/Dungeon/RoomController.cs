using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    public sealed class RoomController : MonoBehaviour
    {
        public Transform spawnPoint;
        public Transform[] enemyPoints;
        public RoomDoor[] doors;
        public SpriteRenderer portalPrefab;
        public SpriteRenderer ExitPortal { get; private set; }
        public BoxCollider2D bounds;
        public LabyrinthManager Owner { get; private set; }
        public RoomRuntimeData Room { get; private set; }
        public EnemySpawner Spawner { get; private set; }
        EnemyData scaled;

        public RoomDoor Door(Vector2Int direction)
        {
            foreach (var door in doors) if (door.direction == direction) return door;
            return null;
        }

        internal Vector3 Enter(LabyrinthManager owner, RoomRuntimeData room, Vector2Int from)
        {
            Owner = owner;
            Room = room;
            if (!room.Visited) room.State = RoomState.Entered;
            if (room.Combat && !room.Cleared)
            {
                room.State = RoomState.InCombat;
                RefreshDoors();
                var level = owner.Run.Difficulty;
                var source = level.Enemy(room.Type);
                if (level.healthScale != 1 || level.attackScale != 1)
                {
                    // 1회 전투에만 쓰는 사본에서 배율을 적용한다.
                    scaled = Instantiate(source);
                    scaled.maxHealth *= level.healthScale;
                    scaled.attackPower *= level.attackScale;
                    source = scaled;
                }
                Spawner = gameObject.AddComponent<EnemySpawner>();
                Spawner.Cleared += Won;
                Spawner.StartEncounter(source, level.Count(room.Type), owner.Hero, enemyPoints);
            }
            else RefreshDoors();
            if (room.HasExit) SpawnPortal();
            return from == Vector2Int.zero ? spawnPoint.position : Door(from).arrival.position;
        }

        // 재방문 시에도 방 중앙의 안전한 지점에 포탈 하나만 복원한다.
        void SpawnPortal()
        {
            if (ExitPortal || !Room.HasExit) return;
            ExitPortal = Instantiate(portalPrefab,spawnPoint.position,Quaternion.identity,transform);
        }

        void RefreshDoors()
        {
            foreach (var door in doors)
                door.Set(this, Room.Neighbor(door.direction)!=null, Room.State==RoomState.InCombat);
        }

        void Won()
        {
            Spawner.Cleared -= Won;
            if (Owner.Current != this || Owner.Run.Ended || Owner.Hero.IsDead) return;
            Room.State = RoomState.Cleared;
            RefreshDoors();
            if (Owner.Run.Stage.Guardian == Room) SpawnPortal();
            Owner.Victory(Room);
        }

        void OnDisable()
        {
            if (Spawner) Spawner.Cleared -= Won;
        }

        void OnDestroy()
        {
            if (scaled) Destroy(scaled);
        }
    }
}
