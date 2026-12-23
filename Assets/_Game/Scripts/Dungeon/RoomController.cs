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
            Owner.Run.Balance.ToughenCopy(scaled,type,Owner.Run.Final);
            scaled.allowedPhases=EnemyAI.PhaseMask(Owner.Run.Data.kind,type);
            // 넓어진 방의 반대편에서도 추적을 시작하도록 감지 거리만 방 크기에 맞춘다.
            scaled.detectionRange=Mathf.Max(Mathf.Max(18,scaled.detectionRange),((Vector2)Room.Cave.half*2).magnitude);
            return scaled;
        }
        Transform[] Positions(int count,Vector3 entry,System.Random rng)
        {
            var points=new System.Collections.Generic.List<Transform>();
            var options=new System.Collections.Generic.List<Vector3>();
            // 벽에서 한 칸 이상 떨어진 바닥만 후보로 쓴다.
            int rx=Room.Cave.half.x/3*2,ry=Room.Cave.half.y/3*2;
            for(int x=-rx;x<=rx;x+=2)
                for(int y=-ry;y<=ry;y+=2)
                {
                    var local=new Vector2(x,y)+Vector2.one*.5f;
                    if(!Room.Cave.Clear(Room.Cave.Cell(local),1)) continue;
                    var p=transform.position+(Vector3)local;
                    if ((entry-p).sqrMagnitude>=12 && (local.sqrMagnitude>4 || count==1)) options.Add(p);
                }
            // 보스는 회피 공간이 가장 넓은 방 중앙을 우선한다.
            if(count==1 && options.Count>1)
            {
                options.Sort((a,b)=>(a-transform.position).sqrMagnitude.CompareTo((b-transform.position).sqrMagnitude));
                options.RemoveRange(1,options.Count-1);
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

        internal void Build(LabyrinthManager owner,RoomRuntimeData room,CaveSurface rock)
        {
            Owner=owner;
            Room=room;
            int themeSeed=Seed;
            foreach(char c in owner.Run.Theme.id) themeSeed=unchecked(themeSeed*31+c);
            var cave=room.Cave=new CaveLayout(themeSeed,owner.Scale(room.Type),owner.passageWidth,room,owner.Run.Theme.terrain);
            cave.Build(transform,Seed,owner.Run.Theme,rock,room.Center);
            EnvironmentZone.Place(this);
            bounds.isTrigger=true;
            bounds.size=((Vector2)cave.half-Vector2.one*(owner.entryDepth+.5f))*2;
            bounds.gameObject.AddComponent<RoomThreshold>().room=this;
            foreach(var door in doors)
            {
                bool across=door.direction.x!=0;
                bool linked=room.Neighbor(door.direction)!=null;
                door.gameObject.SetActive(linked);
                if(!linked) continue;
                var p=(Vector2)(door.direction*(across?cave.half.x:cave.half.y));
                if(cave.width%2!=0) p+=across?Vector2.up*.5f:Vector2.right*.5f;
                door.transform.localPosition=p;
                door.barrier.size=door.tile.size=across?new Vector2(1,cave.width):new Vector2(cave.width,1);
            }
            RefreshDoors();
        }

        internal void Enter()
        {
            var room=Room;
            var owner=Owner;
            if (!room.Visited) room.State = RoomState.Entered;
            if (room.Combat && !room.Cleared)
            {
                room.State = RoomState.InCombat;
                RefreshDoors();
                var level = owner.Run.Difficulty;
                var rng=new System.Random(Seed);
                int count=Count(room.Type,rng);
                var points=Positions(count,owner.Body.position,rng);
                if(points.Length<count)
                {
                    Debug.LogError("생성 지점 부족으로 전투를 건너뜁니다.");
                    room.State=RoomState.Cleared;
                    RefreshDoors();
                    if (room.HasExit) SpawnPortal();
                    return;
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
            if(Room.Cleared) return;
            Spawner.Cleared -= Won;
            if (Owner.Current != this || Owner.Run.Ended || Owner.Hero.IsDead) return;
            Room.State = RoomState.Cleared;
            RefreshDoors();
            if (Room.HasExit) SpawnPortal();
            Owner.Run.Economy.CheckChest(Room);
            RestoreChest();
            Campaign.RoomCompleted();
            Owner.Victory(Room);
        }

        // 포탈, 상인, 캐릭터, 벽, 문을 잇는 통로를 모두 피한 가장 가까운 지점을 찾는다.
        internal bool FindChestSpot(out Vector2 spot)
        {
            var options=new System.Collections.Generic.List<Vector2>();
            for(int y=0;y<Room.Cave.H;y++) for(int x=0;x<Room.Cave.W;x++)
            {
                var local=Room.Cave.Center(x,y);
                if(local.sqrMagnitude>=6.25f && Room.Cave.Clear(new Vector2Int(x,y),1)) options.Add(local);
            }
            // 통로 밖을 먼저 찾고, 좁은 방에서만 통로 가장자리까지 넓힌다.
            options.Sort((a,b)=>
            {
                int lane=Room.Cave.OnLane(a).CompareTo(Room.Cave.OnLane(b));
                return lane!=0?lane:a.sqrMagnitude.CompareTo(b.sqrMagnitude);
            });
            foreach(var local in options)
            {
                spot=(Vector2)transform.position+local;
                if ((spot-Owner.Body.position).sqrMagnitude<2.25f || (spot-(Vector2)spawnPoint.position).sqrMagnitude<5 ||
                    (Room.SkillMerchant && (spot-MerchantPoint).sqrMagnitude<4)) continue;
                bool blocked=false;
                foreach(var hit in Physics2D.OverlapCircleAll(spot,.85f))
                    if(!hit.isTrigger || hit.GetComponentInParent<Health>()) {blocked=true;break;}
                if(!blocked) return true;
            }
            spot=default;
            return false;
        }

        // 지도 이동의 도착 지점. 방 중앙에서 가까운 순서로 벽, 지형 효과가 없는 바닥을 고른다.
        internal Vector2 SafePoint()
        {
            var cave=Room.Cave;
            var options=new System.Collections.Generic.List<Vector2>{Vector2.zero};
            for(int y=0;y<cave.H;y++) for(int x=0;x<cave.W;x++)
                if(cave.Clear(new Vector2Int(x,y),1)) options.Add(cave.Center(x,y));
            options.Sort((a,b)=>a.sqrMagnitude.CompareTo(b.sqrMagnitude));
            foreach(var local in options)
            {
                var spot=(Vector2)transform.position+local;
                bool blocked=false;
                foreach(var hit in Physics2D.OverlapCircleAll(spot,.6f))
                    if(hit.attachedRigidbody!=Owner.Body && (!hit.isTrigger || hit.GetComponentInParent<EnvironmentZone>())) {blocked=true;break;}
                if(!blocked) return spot;
            }
            return spawnPoint.position;
        }

        void RestoreChest()
        {
            if (Room.Chest==null || Room.Chest.Complete || ChestMarker) return;
            if(!FindChestSpot(out var point))
            {
                // 상자를 놓지 못해도 문과 포탈은 이미 열려 있어 진행에는 영향이 없다. 재입장 시 다시 찾는다.
                Debug.LogWarning("상자를 놓을 빈 자리를 찾지 못했습니다.",this);
                return;
            }
            var sprite=new GameObject("Relic Chest").AddComponent<SpriteRenderer>();
            ChestMarker=sprite.transform;
            ChestMarker.SetParent(transform,false);
            ChestMarker.position=point;
            sprite.sprite=Owner.economyData.ChestSprite(Room.Type);
            sprite.sharedMaterial=portalPrefab.sharedMaterial;
            sprite.sortingOrder=1;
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
