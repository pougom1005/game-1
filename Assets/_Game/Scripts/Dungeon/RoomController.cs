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
        readonly System.Collections.Generic.List<EnemyData> copies=new();
        public int Seed => unchecked(Owner.Run.Seed ^ Owner.Run.Floor*71023 ^ Owner.Run.StageNumber*421 ^
            Room.Cell.x*73856093 ^ Room.Cell.y*19349663);
        public static int Count(RoomType type,System.Random rng) =>
            type is RoomType.Combat or RoomType.Elite ? rng.Next(3,7) : 1;
        EnemyData Pick(EnemyData fallback,System.Random rng)
        {
            var list=Owner.Run.Theme.monsters;
            if (list==null || list.Length==0) list=Owner.Run.Balance.monsters;
            if (list==null || list.Length==0) return fallback;
            var pick=list[rng.Next(list.Length)];
            return pick && pick.prefab?pick:fallback;
        }
        EnemyData Prepare(EnemyData source,RoomType type,System.Random rng)
        {
            var variants=Owner.Run.Theme.variants;
            EnemyVariantData mutation=null;
            if (type==RoomType.Combat && variants!=null && variants.Length>0 && rng.NextDouble()<Owner.Run.Theme.mutationChance)
            {
                mutation=variants[rng.Next(variants.Length)];
                if(mutation!=null && mutation.original && mutation.original.prefab) source=mutation.original;
                else mutation=null;
            }
            var scaled=Instantiate(source);
            mutation?.ApplyToCopy(scaled);
            copies.Add(scaled);
            Owner.Run.Balance.ScaleCopy(scaled,Owner.Run.Floor,Owner.Run.Tier);
            scaled.allowedPhases=EnemyAI.PhaseMask(Owner.Run.Data.kind,type);
            scaled.detectionRange=Mathf.Max(18,scaled.detectionRange);
            return scaled;
        }
        Transform[] Positions(int count,Vector3 entry,System.Random rng)
        {
            var points=new System.Collections.Generic.List<Transform>();
            var options=new System.Collections.Generic.List<Vector3>();
            for(int x=-4;x<=4;x+=2)
                for(int y=-2;y<=2;y+=2)
                {
                    var p=transform.position+new Vector3(x,y);
                    if ((entry-p).sqrMagnitude>=8 && (x!=0 || y!=0 || count==1)) options.Add(p);
                }
            while(options.Count>0 && points.Count<count)
            {
                int i=rng.Next(options.Count);
                var child=new GameObject("Encounter spawn").transform;
                child.SetParent(transform);
                child.position=options[i];
                options.RemoveAt(i);
                points.Add(child);
            }
            return points.ToArray();
        }
        public bool MerchantReady=>Room.SkillMerchant && !Room.MerchantUsed && (!Room.Combat || Room.Cleared);
        public Vector2 MerchantPoint=>(Vector2)transform.position+new Vector2(-1.55f,0);
        public bool NearMerchant=>MerchantReady && (Owner.Body.position-MerchantPoint).sqrMagnitude<=.8f;
        public Transform ChestMarker { get; private set; }
        public bool NearChest => ChestMarker && !Room.Chest.Complete &&
            (Owner.Body.position-(Vector2)ChestMarker.position).sqrMagnitude<=1.44f;

        public RoomDoor Door(Vector2Int direction)
        {
            foreach (var door in doors) if (door.direction == direction) return door;
            return null;
        }

        internal Vector3 Enter(LabyrinthManager owner, RoomRuntimeData room, Vector2Int from)
        {
            Owner = owner;
            Room = room;
            room.Cave??=CaveLayout.Generate(Seed,room.Type is RoomType.MiniBoss or RoomType.Boss);
            room.Cave.Build(transform,Seed,owner.Run.Theme);
            EnvironmentZone.Place(this);
            if (!room.Visited) room.State = RoomState.Entered;
            if (room.Combat && !room.Cleared)
            {
                room.State = RoomState.InCombat;
                RefreshDoors();
                var level = owner.Run.Difficulty;
                var rng=new System.Random(Seed);
                int count=Count(room.Type,rng);
                var points=Positions(count,from==Vector2Int.zero?spawnPoint.position:Door(from).arrival.position,rng);
                if(points.Length<count)
                {
                    Debug.LogError("생성 지점 부족으로 전투를 건너뜁니다.");
                    room.State=RoomState.Cleared;
                    RefreshDoors();
                    if (room.HasExit) SpawnPortal();
                    return spawnPoint.position;
                }
                var roster=new EnemyData[count];
                for(int i=0;i<count;i++)
                {
                    var type=i==0?room.Type:RoomType.Combat;
                    var source=type==RoomType.Combat?Pick(level.normal,rng):level.Enemy(type);
                    var pool=type==RoomType.Elite?owner.Run.Theme.elites:type==RoomType.Boss?owner.Run.Theme.bosses:null;
                    if (pool!=null && pool.Length>0)
                    {
                        var pick=pool[rng.Next(pool.Length)];
                        if(pick && pick.prefab) source=pick;
                    }
                    if (owner.Run.Final && type==RoomType.Boss && owner.Run.Balance.finalBoss && owner.Run.Balance.finalBoss.prefab)
                        source=owner.Run.Balance.finalBoss;
                    roster[i]=Prepare(source,type,rng);
                }
                Spawner = gameObject.AddComponent<EnemySpawner>();
                Spawner.Cleared += Won;
                Spawner.Defeated += OnDefeated;
                Spawner.StartEncounter(roster,owner.Hero,points);
            }
            else RefreshDoors();
            if (room.HasExit) SpawnPortal();
            RestoreChest();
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

        readonly System.Collections.Generic.HashSet<EnemyData> paid=new();
        void OnDefeated(EnemyData enemy)
        {
            // 최초 편성에서 생성한 복사본만 한 번 정산한다. 재소환 개체는 제외한다.
            if (Owner.Current!=this || Owner.Run.Ended || !copies.Contains(enemy) || !paid.Add(enemy)) return;
            bool final=Owner.Run.Final && Room.Type==RoomType.Boss;
            var grade=Room.Type switch
            {
                RoomType.Boss=>final?Goal.FinalBoss:Goal.Boss,
                RoomType.MiniBoss=>Goal.MiniBoss,
                _=>enemy.rank==EnemyRank.Elite?Goal.Elite:Goal.Normal
            };
            Owner.Run.Payout.AddKill(Owner.Run,grade);
            Campaign.Discover(enemy);
            Campaign.Report(grade);
            if (final) return;
            Owner.Run.Economy.Defeat(enemy);
        }

        void Won()
        {
            Spawner.Cleared -= Won;
            if (Owner.Current != this || Owner.Run.Ended || Owner.Hero.IsDead) return;
            Room.State = RoomState.Cleared;
            RefreshDoors();
            if (Owner.Run.Stage.Guardian == Room) SpawnPortal();
            Owner.Run.Economy.CheckChest(Room);
            RestoreChest();
            Campaign.RoomCompleted();
            Owner.Victory(Room);
        }

        // 현재 방의 중앙 포탈과 문을 피해 벽 안쪽의 빈 지점에 표시한다.
        void RestoreChest()
        {
            if (Room.Chest==null || Room.Chest.Complete || ChestMarker) return;
            for (int i=0;i<8;i++)
            {
                float angle=i*Mathf.PI/4;
                Vector2 point=(Vector2)spawnPoint.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*2.65f;
                if ((point-Owner.Body.position).sqrMagnitude<2.25f ||
                    (MerchantReady && (point-MerchantPoint).sqrMagnitude<3)) continue;
                bool blocked=false;
                foreach(var hit in Physics2D.OverlapCircleAll(point,.4f))
                    if(!hit.isTrigger || hit.TryGetComponent<EnvironmentZone>(out _)) {blocked=true;break;}
                if(blocked) continue;
                if (bounds && !bounds.bounds.Contains(point)) continue;
                var sprite=new GameObject("Relic Chest").AddComponent<SpriteRenderer>();
                ChestMarker=sprite.transform;
                ChestMarker.SetParent(transform,false);
                ChestMarker.position=point;
                sprite.sprite=Owner.economyData.chestSprite;
                sprite.sharedMaterial=portalPrefab.sharedMaterial;
                sprite.sortingOrder=1;
                return;
            }
        }

        internal void RetireChest()
        {
            if (ChestMarker && Room.Chest.Complete) Destroy(ChestMarker.gameObject);
        }

        void OnDisable()
        {
            if (Spawner)
            {
                Spawner.Cleared -= Won;
                Spawner.Defeated -= OnDefeated;
            }
        }

        void OnDestroy()
        {
            foreach(var copy in copies) if(copy) Destroy(copy);
        }
    }
}
