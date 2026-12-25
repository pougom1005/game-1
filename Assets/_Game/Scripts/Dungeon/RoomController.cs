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
        // 방이 클수록 많이 나온다. 구간별 수는 난이도 데이터에서 정하고, 보스는 항상 하나다.
        public static int Count(RoomType type,int percent,DungeonDifficultyData rules,System.Random rng)
        {
            if(type is not (RoomType.Combat or RoomType.Elite)) return 1;
            var row=rules.CountsFor(percent);
            return rng.Next(row.minimum,row.maximum+1);
        }
        EnemyData[] Residents
        {
            get
            {
                var list=Owner.Run.Theme.monsters;
                return list==null || list.Length==0?Owner.Run.Balance.monsters:list;
            }
        }
        // 이 테마에 속하지 않는 나머지 몬스터. 모든 몬스터가 나오는 기본 동굴에서는 비어 있다.
        EnemyData[] Strangers=>System.Array.FindAll(Owner.Run.Balance.monsters,x=>x && System.Array.IndexOf(Residents,x)<0);
        // 전투방 전체를 한 종족으로 채울지 정한다. 그 종족의 기본 몬스터가 나오는 곳에서만 무리를 짓는다.
        // 주요 몬스터가 정해진 테마에서는 테마와 다른 몬스터의 비율을 지키기 위해 무리를 만들지 않는다.
        EnemyRaceData Squad(System.Random rng)
        {
            if(Strangers.Length>0) return null;
            foreach(var race in Owner.Run.Balance.races)
                if(race && race.squad>0 && Residents!=null && System.Array.IndexOf(Residents,race.basic.enemy)>=0 && rng.NextDouble()<race.squad) return race;
            return null;
        }
        // 동굴의 몬스터 목록에서 종족을 고른 뒤, 그 종족에 허용된 변이 안에서만 모습을 정한다.
        // 등급은 마지막에 따로 적용하므로 어떤 변이도 정예가 될 수 있다.
        EnemyData Pick(EnemyData fallback,System.Random rng,EnemyData[] roster,EnemyRaceData squad,bool elite=false)
        {
            var rules=Owner.Run.Balance;
            int ranged=0;
            foreach(var member in roster) if(member && member.Ranged) ranged++;
            // 이미 뽑은 몬스터를 보고 원거리가 몰리지 않게 한다.
            bool full=ranged>=rules.RangedLimit(roster.Length);
            var race=squad;
            if(!race)
            {
                var others=Strangers;
                var list=others.Length>0 && rng.NextDouble()>=rules.themeChance?others:Residents;
                var options=list==null?null:System.Array.FindAll(list,x=>x && x.prefab && !(full && x.Ranged));
                if(options==null || options.Length==0) return fallback;
                var basic=options[rng.Next(options.Length)];
                race=rules.RaceOf(basic);
                if(!race) return basic;
            }
            var form=race.Draw(rules,rng,x=>
            {
                if(full && x.Ranged) return 0;
                float weight=1;
                // 같은 직업은 되도록 겹치지 않게 한다. 속성 변이의 비율은 건드리지 않는다.
                if(race.variantType==VariantType.Race)
                    foreach(var member in roster) if(member && member.id==x.id) weight*=.35f;
                return weight;
            });
            var pick=elite && form.elite?form.elite:form.enemy;
            return pick && pick.prefab?pick:fallback;
        }
        EnemyData Prepare(EnemyData source,RoomType type)
        {
            var scaled=Instantiate(source);
            copies.Add(scaled);
            if(type==RoomType.Elite) Owner.Run.Balance.PromoteCopy(scaled);
            Owner.Run.Balance.ScaleCopy(scaled,Owner.Run.Floor,Owner.Run.Tier);
            Owner.Run.Balance.ToughenCopy(scaled,type,Owner.Run.Final);
            // 같은 몬스터라도 배치된 역할에 따라 크기가 정해진다. 일반 자리는 데이터의 등급을 따른다.
            if(type!=RoomType.Combat)
                scaled.grade=type switch
                {
                    RoomType.Elite=>EnemyGrade.Elite, RoomType.MiniBoss=>EnemyGrade.MiniBoss,
                    _=>Owner.Run.Final?EnemyGrade.FinalBoss:EnemyGrade.Boss
                };
            scaled.allowedPhases=EnemyAI.PhaseMask(Owner.Run.Data.kind,type);
            // 넓어진 방의 반대편에서도 추적을 시작하도록 감지 거리만 방 크기에 맞춘다.
            scaled.detectionRange=Mathf.Max(Mathf.Max(18,scaled.detectionRange),((Vector2)Room.Cave.half*2).magnitude);
            return scaled;
        }
        // 보스가 부르는 부하. 같은 스테이지의 일반 몬스터와 능력치가 같고, 생성기에 넣지 않으므로 보상과 남은 수에는 들어가지 않는다.
        internal EnemyData Minion(EnemyData source) => Prepare(source,RoomType.Combat);
        Transform[] Positions(int count,Vector3 entry,System.Random rng)
        {
            var points=new System.Collections.Generic.List<Transform>();
            var options=new System.Collections.Generic.List<Vector3>();
            // 벽에서 한 칸 이상 떨어진 바닥만 후보로 쓴다.
            int rx=Room.Cave.half.x/3*2,ry=Room.Cave.half.y/3*2;
            // 작은 방에서 두 칸 간격으로 자리가 모자라면 한 칸 간격으로 다시 찾는다.
            for(int step=2;step>0 && options.Count<count;step--)
            {
                options.Clear();
                for(int x=-rx;x<=rx;x+=step) for(int y=-ry;y<=ry;y+=step)
                {
                    var local=new Vector2(x,y)+Vector2.one*.5f;
                    if(!Room.Cave.Clear(Room.Cave.Cell(local),1)) continue;
                    var p=transform.position+(Vector3)local;
                    if ((entry-p).sqrMagnitude>=12 && (local.sqrMagnitude>4 || count==1)) options.Add(p);
                }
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
        // 고른 자리가 몸집보다 좁거나 다른 몬스터와 겹치면 가장 가까운 넓은 바닥으로 옮긴다.
        void MakeRoom(Transform[] points,EnemyData[] roster,Vector3 entry)
        {
            for(int i=0;i<points.Length;i++)
            {
                float radius=roster[i].Radius;
                int margin=Mathf.Max(1,CaveLayout.Margin(radius));
                bool Fits(Vector2 local)
                {
                    if(!Room.Cave.Roomy(Room.Cave.Cell(local),margin)) return false;
                    var p=(Vector2)transform.position+local;
                    if(((Vector2)entry-p).sqrMagnitude<12) return false;
                    for(int j=0;j<points.Length;j++)
                        if(j!=i && Vector2.Distance(points[j].position,p)<radius+roster[j].Radius+.1f) return false;
                    return true;
                }
                var here=(Vector2)(points[i].position-transform.position);
                if(roster[i].Size<=1 || Fits(here)) continue;
                float best=float.MaxValue;
                var spot=here;
                for(int y=0;y<Room.Cave.H;y++) for(int x=0;x<Room.Cave.W;x++)
                {
                    var local=Room.Cave.Center(x,y);
                    float d=(local-here).sqrMagnitude;
                    if(d>=best || !Fits(local)) continue;
                    best=d;
                    spot=local;
                }
                points[i].position=transform.position+(Vector3)spot;
            }
        }
        public bool MerchantReady=>Room.SkillMerchant && !Room.MerchantUsed && (!Room.Combat || Room.Cleared);
        public Vector2 MerchantPoint=>(Vector2)transform.position+new Vector2(-1.55f,0);
        public bool NearMerchant=>MerchantReady && (Owner.Body.position-MerchantPoint).sqrMagnitude<=.8f;
        public Transform ChestMarker { get; private set; }
        public bool NearChest => ChestMarker && !Room.Chest.Complete &&
            (Owner.Body.position-(Vector2)ChestMarker.position).sqrMagnitude<=1.44f;

        public Transform ImpMarker { get; private set; }
        public bool NearImp => ImpMarker && (Owner.Body.position-(Vector2)ImpMarker.position).sqrMagnitude<=1.44f;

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
                door.Fit(across?new Vector2(1,cave.width):new Vector2(cave.width,1));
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
                int count=Count(room.Type,room.Cave.SizePercent,owner.Run.Balance,rng);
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
                var squad=Squad(rng);
                for(int i=0;i<count;i++)
                {
                    var type=i==0?room.Type:RoomType.Combat;
                    var source=type is RoomType.Combat or RoomType.Elite?Pick(level.Enemy(type),rng,roster,squad,type==RoomType.Elite):level.Enemy(type);
                    var pool=type switch
                    {
                        RoomType.Elite=>owner.Run.Theme.elites,
                        RoomType.MiniBoss or RoomType.Boss=>owner.Run.Theme.Guardians(owner.Run.Data,owner.Run.Balance,owner.Run.Floor,type),
                        _=>null
                    };
                    if (pool!=null && pool.Length>0)
                    {
                        var pick=pool[rng.Next(pool.Length)];
                        if(pick && pick.prefab) source=pick;
                    }

                    roster[i]=Prepare(source,type);
                }
                MakeRoom(points,roster,owner.Body.position);
                Spawner = gameObject.AddComponent<EnemySpawner>();
                Spawner.Cleared += Won;
                Spawner.Defeated += OnDefeated;
                Spawner.StartEncounter(roster,owner.Hero,points);
            }
            else RefreshDoors();
            if (room.HasExit) SpawnPortal();
            RestoreChest();
            RestoreImp();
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
            Owner.Run.Economy.CheckImp(Room,Seed);
            RestoreChest();
            RestoreImp();
            Campaign.RoomCompleted();
            Owner.Victory(Room);
        }

        static bool Beside(Transform marker,Vector2 spot)=>marker && (spot-(Vector2)marker.position).sqrMagnitude<9;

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
                    (Room.SkillMerchant && (spot-MerchantPoint).sqrMagnitude<4) || Beside(ChestMarker,spot) || Beside(ImpMarker,spot)) continue;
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

        // 갇힌 임프 상인을 상자와 겹치지 않는 자리에 세운다. 자리가 없으면 재입장할 때 다시 찾는다.
        void RestoreImp()
        {
            if (Room.Imp==null || ImpMarker) return;
            if(!FindChestSpot(out var point))
            {
                Debug.LogWarning("임프 상인을 놓을 빈 자리를 찾지 못했습니다.",this);
                return;
            }
            SpriteRenderer Show(string label,Sprite sprite,Transform parent,int order)
            {
                var view=new GameObject(label).AddComponent<SpriteRenderer>();
                view.transform.SetParent(parent,false);
                view.sprite=sprite;
                view.sharedMaterial=portalPrefab.sharedMaterial;
                view.sortingOrder=order;
                return view;
            }
            ImpMarker=Show("Imp merchant",Owner.economyData.impSprite,transform,1).transform;
            ImpMarker.position=point;
            if (!Room.ImpRescued) cage=Show("Cage",Owner.economyData.impCage,ImpMarker,2).gameObject;
        }

        GameObject cage;
        internal void FreeImp()
        {
            if (!ImpMarker || Room.ImpRescued) return;
            Room.ImpRescued=true;
            if (cage) Destroy(cage);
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
