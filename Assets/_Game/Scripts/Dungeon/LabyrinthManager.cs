using System;
using DarkFantasy.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DarkFantasy
{
    public sealed class LabyrinthRunState
    {
        public LabyrinthData Data { get; internal set; }
        public int Seed { get; internal set; }
        public int Floor { get; internal set; }
        public int StageNumber { get; internal set; }
        public StageRuntimeData Stage { get; internal set; }
        // 이번 층에서 고른 테마. 선택 방에 있는 동안에는 비어 있다.
        public DungeonThemeData Theme {get;internal set;}
        // 층마다 고른 테마의 ID. 저장과 이어하기에 쓴다.
        public string[] Themes {get;internal set;}=new string[5];
        public int Tier {get;internal set;}
        public DungeonDifficultyData Balance {get;internal set;}
        public StageData Difficulty => Data.Difficulty(Floor,StageNumber);
        public RunEconomy Economy { get; internal set; }
        int gold;
        public event Action<int> GoldChanged;
        public int Gold
        {
            get => gold;
            set
            {
                value=Mathf.Max(0,value);
                if (gold == value) return;
                gold = value;
                GoldChanged?.Invoke(value);
            }
        }
        public bool Final => Floor==5 && StageNumber==5;
        public bool Ended { get; internal set; }
        public bool Cleared { get; internal set; }
        public ExpeditionRewards Payout {get;}=new();
    }

    public sealed class LabyrinthManager : MonoBehaviour
    {
        [Header("동굴 크기와 통로")]
        [Tooltip("기본 방(14×9 유닛) 대비 배율. 화면은 약 12.3×6.9 유닛이다."),Range(1,3)] public float combatScale=1.125f,eliteScale=1.4f,bossScale=1.7f,utilityScale=1.125f;
        [Range(3,4)] public int passageWidth=3;
        [Tooltip("방 벽에서 이웃과의 접합면까지의 거리(가로, 세로). 두 방의 값을 더하면 통로 길이가 된다.")]
        public Vector2Int passage=new(4,3);
        [Tooltip("방 안쪽으로 이만큼 들어와야 전투를 시작하고 문을 잠근다."),Range(2,4)] public float entryDepth=2;
        [Tooltip("스테이지 포털의 한 방향 전환 시간(초)"),Range(.05f,.5f)] public float portalFade=.2f;
        UnityEngine.UI.Image curtain;
        bool travelling;
        readonly System.Collections.Generic.Dictionary<RoomRuntimeData,RoomController> rooms=new();
        GameObject stageRoot;
        internal float Scale(RoomType type)=>type switch {
            RoomType.Combat=>combatScale,RoomType.Elite=>eliteScale,
            RoomType.MiniBoss or RoomType.Boss=>bossScale,_=>utilityScale };
        public LabyrinthData trial, awakening;
        public RunEconomyData economyData;
        public RewardController Rewards { get; private set; }
        public LabyrinthKind selection;
        public bool fixedSeed;
        public int seed;
        public SkillController player;
        public Camera view;
        public bool AwakeningUnlocked { get; private set; }
        public LabyrinthRunState Run { get; private set; }
        public RoomController Current { get; private set; }
        // 층을 시작하기 전의 테마 선택 방. 스테이지에 들어가면 비운다.
        public ThemeHall Hall { get; private set; }
        public event Action HallEntered;
        FloorThemeData catalog;
        // 들어선 직후의 상태를 저장하고, 저장한 도전은 다른 컴포넌트의 준비가 끝난 첫 Update에서 되살린다.
        bool checkpoint, resuming;
        internal bool Waking=>resuming;
        public Rigidbody2D Body { get; private set; }
        public Health Hero => player.Stats.Health;
        public event Action<RoomRuntimeData> RoomEntered, RoomCleared, BossDefeated, EventRequested, ShopRequested;
        public event Action<Health> RestRequested;
        public event Action OnLabyrinthCleared, OnLabyrinthFailed, OnLabyrinthEnded, AwakeningUnlockRequested;
        public event Action<CurrencyType> RewardRequested;
        InventoryDebugPanel inventory;
        bool changing;
        float nextResetCheck;
        int movedFrame = -1;
        public bool InsideExit => Current && Current.ExitPortal && !Run.Ended &&
            (Body.position-(Vector2)Current.ExitPortal.transform.position).sqrMagnitude <= 1.44f;

#if UNITY_EDITOR
        [Header("개발용 HUD 및 테스트 단축키")]
        public bool debugMode;
        [Header("에디터 전용 · F9로 선택한 스테이지 재생성")]
        [Range(1,5)] public int testFloor=1, testStage=1;
        [Tooltip("테스트 스테이지가 2 이상이면 선택 방을 건너뛰고 이 테마로 바로 시작한다. 비워 두면 기본 동굴을 쓴다.")] public DungeonThemeData testTheme;
        public bool previewLocked;
#endif
        void Start()
        {
            Body = player.GetComponent<Rigidbody2D>();
            inventory = player.GetComponent<InventoryDebugPanel>();
            if (inventory) inventory.Hidden = true;
            if (!economyData) economyData=Resources.Load<RunEconomyData>("RunEconomy");
            Rewards=new RewardController(this,inventory);
            Hero.Died += Fail;
            if (Campaign.Running)
            {
                selection = Campaign.Destination;
                RestoreUnlock(Campaign.Record.unlocked);
                OnLabyrinthEnded += ShowResult;
                resuming = Campaign.Resuming;
                Campaign.Resuming = false;
                if (!resuming && !Begin(selection)) Debug.LogError("미궁 시작 설정을 확인하세요.",this);
                return;
            }
#if UNITY_EDITOR
            Preview();
#else
            Begin(selection);
#endif
        }

        void ShowResult()
        {
            Campaign.Settle(Run);
            player.enabled = false;
            player.GetComponent<WeaponController>().hitStop.Stop();
            Time.timeScale = 0;
            TownView.Result(transform,Run);
        }

        void OnDestroy()
        {
            if(Campaign.Running && Run!=null && !Run.Ended) Campaign.Flush();
            Rewards?.Dispose();
            OnLabyrinthEnded -= ShowResult;
            if (player && player.Stats && Hero) Hero.Died -= Fail;
        }

        // 저장 시스템에서 해금 기록을 주입할 수 있다.
        public void RestoreUnlock(bool unlocked) => AwakeningUnlocked = unlocked;
        public bool CanEnter(LabyrinthKind kind) => kind == LabyrinthKind.TrialLabyrinth || AwakeningUnlocked;
        public bool Begin(LabyrinthKind kind)
        {
            if (Run != null && !Run.Ended) return false;
            return CanEnter(kind) && Choose(kind,1);
        }

        // 새 도전은 항상 테마 선택 방에서 시작한다.
        bool Choose(LabyrinthKind kind,int floor)
        {
            var run=Prepare(kind);
            return run!=null && OpenHall(run,floor) && Release();
        }

        bool Release()
        {
            player.GetComponent<PlayerMovement>().enabled = true;
            player.GetComponent<WeaponController>().enabled = true;
            return true;
        }

        LabyrinthRunState Prepare(LabyrinthKind kind)
        {
            var data = kind==LabyrinthKind.TrialLabyrinth ? trial : awakening;
            int runSeed = fixedSeed ? seed : Guid.NewGuid().GetHashCode();
            if (!economyData || !economyData.Valid || Rewards.Active) return null;
            var balance=DungeonDifficultyData.Load();
            if (!catalog) catalog=FloorThemeData.Load();
            if (!balance || balance.ranks.Length!=5 || !catalog || !DungeonThemeData.Load()) return null;
            var run=new LabyrinthRunState { Data=data, Seed=runSeed, Balance=balance, Tier=Campaign.Running?Campaign.Tier:0 };
            run.Economy=new RunEconomy(run,player,economyData,run.Seed);
            return run;
        }

        // 선택 방을 거치지 않는 개발·검사용 바로 시작
        bool StartAt(LabyrinthKind kind,int floor,int stage)
        {
            var run=Prepare(kind);
            if (run==null) return false;
            run.Theme=DungeonThemeData.Load();
#if UNITY_EDITOR
            if (testTheme) run.Theme=testTheme;
#endif
            run.Themes[floor-1]=run.Theme.id;
            return Load(run,floor,stage) && Release();
        }

        // 저장된 층, 스테이지, 테마, 보유 아이템과 정산 기록으로 되돌린다. 이미 고른 테마는 다시 묻지 않는다.
        bool Resume()
        {
            var saved=Campaign.Saved;
            var run=saved==null?null:Prepare(saved.kind);
            if (run==null) return false;
            run.Seed=saved.seed;
            run.Tier=saved.tier;
            run.Themes=(string[])saved.themes.Clone();
            // 같은 스테이지를 다시 시작해도 이전 스테이지의 상자 추첨을 되풀이하지 않는다.
            run.Economy=new RunEconomy(run,player,economyData,unchecked(run.Seed^(saved.floor*5+saved.stage)*92821));
            run.Theme=saved.choosing?null:catalog.Find(saved.floor,run.Themes[saved.floor-1]);
            if (!(run.Theme?Load(run,saved.floor,saved.stage):OpenHall(run,saved.floor))) return false;
            run.Economy.Restore(saved.level,saved.experience,saved.gold);
            run.Payout.Read(saved);
            player.ResetRun();
            foreach(var item in saved.items)
            {
                SharedItemData data=null;
                if (item.relic) { foreach(var relic in economyData.relics.Registered) if(relic && relic.id==item.id) data=relic; }
                else foreach(var skill in economyData.skills.Registered) if(skill && skill.id==item.id) data=skill;
                if (!data || !player.Restore(item.slot,data)) Debug.LogWarning($"저장된 아이템을 되돌리지 못했습니다: {item.id}",this);
            }
            Hero.Restore(saved.health);
            return Release();
        }

        // 이전 층을 정리하고 선택 방을 연다. 던전은 문을 고른 뒤에만 생성한다.
        bool OpenHall(LabyrinthRunState run,int floor)
        {
            if (changing || Hero.IsDead || !run.Data || !run.Data.template || run.Data.Difficulty(floor,1)==null) return false;
            Run=run;
            run.Floor=floor;
            run.StageNumber=1;
            run.Stage=null;
            run.Theme=null;
            run.Themes[floor-1]=null;
            ClearStage("Theme hall");
            Current=null;
            var material=run.Data.template.transform.Find("Wall").GetComponent<SpriteRenderer>().sharedMaterial;
            Hall=ThemeHall.Create(stageRoot.transform,Vector2.right*((floor-1)*5*800),material,run,floor,catalog.For(floor));
            Warp(Hall.Spawn);
            Frame(new Bounds(Hall.transform.position+ThemeHall.View.center,ThemeHall.View.size));
            movedFrame=Time.frameCount;
            checkpoint=true;
            HallEntered?.Invoke();
            return true;
        }

        public ThemeHall.Door NearDoor=>Hall && Ready?Hall.Near(Body.position):null;

        // 문 하나를 고르면 이 층을 떠날 때까지 테마가 고정된다.
        public bool EnterTheme(ThemeHall.Door door)
        {
            if (!Ready || !Hall || door==null || Run.Theme || !System.Linq.Enumerable.Contains(Hall.Doors,door)) return false;
            Run.Theme=door.Theme;
            Run.Themes[Run.Floor-1]=door.Theme.id;
            StartCoroutine(Travel(Run.Floor,1));
            return true;
        }

        void ClearStage(string label)
        {
            if(stageRoot) { stageRoot.SetActive(false); Destroy(stageRoot); }
            rooms.Clear();
            Hall=null;
            stageRoot=new GameObject(label);
            stageRoot.transform.SetParent(transform,false);
        }

        // 선택 방에서는 문이 모두 보이도록 방에 화면을 맞추고, 스테이지에서는 플레이어를 따라간다.
        void Frame(Bounds? area)
        {
            if(!view.TryGetComponent(out CameraFollow follow)) return;
            follow.Area=area;
            if(area!=null) follow.Snap();
        }

        void Warp(Vector2 position)
        {
            Body.GetComponent<PlayerDodge>().Cancel();
            Body.linearVelocity=Vector2.zero;
            Body.position=position;
            Body.transform.position=new Vector3(position.x,position.y,Body.transform.position.z);
            Physics2D.SyncTransforms();
            view.transform.position=new Vector3(position.x,position.y,view.transform.position.z);
        }

        bool Load(LabyrinthRunState run,int floor,int stage)
        {
            if (changing || Hero.IsDead || !run.Data || !run.Theme) return false;
            var d = run.Data.Difficulty(floor,stage);
            if (d==null || !run.Data.template || !d.normal || !d.elite || !d.miniBoss || !d.boss ||
                !d.normal.prefab || !d.elite.prefab || !d.miniBoss.prefab || !d.boss.prefab)
            {
                Debug.LogError("미궁 방 또는 난이도 설정을 확인하세요.",this);
                return false;
            }
            changing = true;
            try
            {
                // 생성 검증이 끝난 뒤에만 이전 스테이지를 교체한다.
                var graph = StageGenerator.Generate(run.Data,run.Seed,floor,stage);
                Run = run;
                run.Stage = graph;
                run.Floor = floor;
                run.StageNumber = stage;
                BuildStage(graph);
                Frame(null);
                Enter(graph.Entrance,rooms[graph.Entrance].spawnPoint.position);
                checkpoint=true;
                return true;
            }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException)
            {
                Debug.LogError(e.Message,this);
                return false;
            }
            finally { changing = false; }
        }

        void BuildStage(StageRuntimeData graph)
        {
            ClearStage("Connected caves");
            var anchor=Vector2.right*((Run.Floor-1)*5+Run.StageNumber-1)*800;
            // 외곽과 비어 있는 격자를 먼저 테마 암벽으로 채운다. 방 암벽도 같은 원본 픽셀을 쓴다.
            CaveLayout.Arrange(graph.Rooms,Scale,passage);
            var tile=new Vector2Int(CaveLayout.TileW,CaveLayout.TileH);
            var low=graph.Rooms[0].Center;
            var high=low;
            foreach(var room in graph.Rooms)
            {
                low=Vector2Int.Min(low,room.Center-room.Grid/2);
                high=Vector2Int.Max(high,room.Center+room.Grid/2);
            }
            // 원본 무늬의 배수 위치에 놓아야 방 암벽과 바깥 암벽의 픽셀이 이어진다.
            var middle=new Vector2Int(Mathf.RoundToInt((low.x+high.x)*.5f/tile.x),Mathf.RoundToInt((low.y+high.y)*.5f/tile.y));
            var far=Vector2Int.Max(high-middle*tile,middle*tile-low);
            var reach=new Vector2Int(Mathf.CeilToInt((float)far.x/tile.x),Mathf.CeilToInt((float)far.y/tile.y))+Vector2Int.one;
            var rock=new GameObject("Deep rock").AddComponent<CaveSurface>();
            rock.transform.SetParent(stageRoot.transform,false);
            rock.transform.position=anchor+(Vector2)(middle*tile);
            rock.FillOutside(Run.Theme,Run.Data.template.transform.Find("Wall").GetComponent<SpriteRenderer>().sharedMaterial,reach*2+Vector2Int.one);
            foreach(var room in graph.Rooms)
            {
                var controller=Instantiate(Run.Data.template,anchor+(Vector2)room.Center,Quaternion.identity,stageRoot.transform);
                rooms.Add(room,controller);
                controller.Build(this,room,rock);
            }
            Body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            Physics2D.SyncTransforms();
        }

        // 층과 스테이지 포털에서만 짧게 화면을 덮는다. 같은 스테이지의 방 이동에는 쓰지 않는다.
        // stage가 0이면 그 층의 테마 선택 방으로 간다.
        System.Collections.IEnumerator Travel(int floor,int stage)
        {
            travelling=true;
            if(!curtain)
            {
                var canvas=new GameObject("Portal fade",typeof(Canvas)).GetComponent<Canvas>();
                canvas.transform.SetParent(transform,false);
                canvas.renderMode=RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder=140;
                curtain=new GameObject("Curtain",typeof(RectTransform)).AddComponent<UnityEngine.UI.Image>();
                curtain.transform.SetParent(canvas.transform,false);
                curtain.rectTransform.anchorMin=Vector2.zero;
                curtain.rectTransform.anchorMax=Vector2.one;
                curtain.rectTransform.sizeDelta=Vector2.zero;
                curtain.raycastTarget=false;
            }
            curtain.transform.parent.gameObject.SetActive(true);
            for(float t=0;t<1;t+=Time.unscaledDeltaTime/portalFade)
            {
                curtain.color=new Color(.02f,.01f,.04f,Mathf.SmoothStep(0,1,t));
                yield return null;
            }
            curtain.color=new Color(.02f,.01f,.04f,1);
            yield return null;
            if(!Run.Ended)
            {
                if(stage==0) OpenHall(Run,floor);
                else if(!Load(Run,floor,stage) && Hall)
                {
                    // 생성하지 못했으면 선택 방에 남아 다시 고를 수 있게 한다.
                    Run.Theme=null;
                    Run.Themes[floor-1]=null;
                }
            }
            // 생성에 걸린 긴 프레임이 전환 시간을 건너뛰지 않게 한다.
            yield return null;
            travelling=false;
            for(float t=1;t>0;t-=Mathf.Min(.05f,Time.unscaledDeltaTime)/portalFade)
            {
                curtain.color=new Color(.02f,.01f,.04f,Mathf.SmoothStep(0,1,t));
                yield return null;
            }
            curtain.transform.parent.gameObject.SetActive(false);
        }
        internal void Cross(RoomController next)
        {
            if(!Ready || !Current || next==Current || Current.Room.State==RoomState.InCombat || !rooms.ContainsKey(next.Room)) return;
            Enter(next.Room,null);
        }

        // 지도에서 고른 방으로 이동할 수 있는 상태인지 검사한다. 지도 표시와 실제 이동이 같은 조건을 쓴다.
        internal bool MapBlocked=>changing || travelling || Rewards==null || Rewards.Active || Hero.IsDead;
        public bool MapReady=>Ready && Current && Current.Room.State!=RoomState.InCombat && !(Current.Spawner && Current.Spawner.Remaining>0);
        public bool CanTeleport(RoomRuntimeData room)=>MapReady && room!=null && room!=Current.Room && room.Visited &&
            room.State!=RoomState.InCombat && rooms.ContainsKey(room);

        public bool Teleport(RoomRuntimeData room)
        {
            if(!CanTeleport(room)) return false;
            Enter(room,rooms[room].SafePoint());
            return true;
        }

        void Enter(RoomRuntimeData room,Vector2? arrival)
        {
            movedFrame=Time.frameCount;
            Current=rooms[room];
            // 걸어서 들어온 경우에는 좌표를 건드리지 않는다. 스테이지 생성과 지도 이동에서만 옮긴다.
            if(arrival is Vector2 position) Warp(position);
            Current.Enter();
            RoomEntered?.Invoke(room);
            if (room.Type==RoomType.Event && room.Interaction==InteractionState.Pending)
            {
                room.Interaction = InteractionState.Running;
                EventRequested?.Invoke(room);
            }

        }

        bool Ready => Run != null && !Run.Ended && !changing && !travelling && !Hero.IsDead && movedFrame!=Time.frameCount &&
            (!inventory || inventory.Hidden) && !Rewards.Active && Run.Economy.Waiting==0;

        internal void Victory(RoomRuntimeData room)
        {
            if(Run.Stage.Guardian==room) Run.Payout.ClearFloor(Run);
            if (Run.Stage.Guardian==room) BossDefeated?.Invoke(room);
            RoomCleared?.Invoke(room);
        }

        public bool CompleteEvent(RoomRuntimeData room)
        {
            if (Run == null || Run.Ended || room == null || Run.Stage==null || !Run.Stage.Rooms.Contains(room) ||
                room.Interaction!=InteractionState.Running) return false;
            room.Interaction = InteractionState.Complete;
            room.State = RoomState.Cleared;
            RoomCleared?.Invoke(room);
            return true;
        }

        public bool UseExit()
        {
            if (!Ready || !InsideExit || !Run.Stage.ExitReady) return false;
            // 상자 생성, 개봉, 수령 여부는 진행 조건이 아니다. 남은 상자 보상은 스테이지와 함께 정리한다.
            Run.Payout.ClearFloor(Run);
            if (Run.Final) { Finish(true); return true; }
            Run.Economy.LeaveStage();
            StartCoroutine(Run.StageNumber==5 ? Travel(Run.Floor+1,0) : Travel(Run.Floor,Run.StageNumber+1));
            return true;
        }

        void Fail() => Finish(false);

        public void Retire()
        {
            if(!Campaign.Running || !Ready) return;
            Run.Payout.Retired=true;
            Finish(false);
        }

        void Finish(bool clear)
        {
            if (Run==null || Run.Ended) return;
            Run.Ended = true;
            Run.Cleared = clear;
            Rewards.Dispose();
            Run.Economy.Reset();
            stageRoot.SetActive(false);
            player.GetComponent<PlayerMovement>().enabled = false;
            player.GetComponent<WeaponController>().enabled = false;
            if (inventory) inventory.Hidden = true;
            if (clear)
            {
                if (Run.Data.kind==LabyrinthKind.TrialLabyrinth && !AwakeningUnlocked)
                {
                    AwakeningUnlocked = true;
                    AwakeningUnlockRequested?.Invoke();
                }
                RewardRequested?.Invoke(Run.Data.Reward);
                OnLabyrinthCleared?.Invoke();
            }
            else if(!Run.Payout.Retired) OnLabyrinthFailed?.Invoke();
            OnLabyrinthEnded?.Invoke();
        }

        void Update()
        {
            if(resuming)
            {
                resuming=false;
                if(!Resume())
                {
                    Debug.LogError("저장된 도전을 되돌리지 못해 새로 시작합니다.",this);
                    if(!Begin(selection)) return;
                }
            }
            if(checkpoint)
            {
                checkpoint=false;
                Campaign.Checkpoint(Run,Hall,player);
            }
            if(Hall) Hall.Light(NearDoor);
            if(Run!=null && !Run.Ended) Run.Payout.Seconds+=Time.deltaTime;
            if(Campaign.Running && Run!=null && !Run.Ended && Time.unscaledTime>=nextResetCheck)
            {
                nextResetCheck=Time.unscaledTime+1;
                Campaign.RefreshGuild();
            }
            if (Run!=null && !Run.Ended && Rewards.Tick()) return;
            var k = Keyboard.current;
            if (Campaign.Loading || k==null || (inventory && !inventory.Hidden)) return;
#if UNITY_EDITOR
            if (debugMode && k.f9Key.wasPressedThisFrame) { Preview(); return; }
#endif
            if (!Ready) return;
            if(Campaign.Running && k.rKey.wasPressedThisFrame) { Retire(); return; }
            if (!k.fKey.wasPressedThisFrame) return;
            if(Hall) EnterTheme(NearDoor);
            else if(!Current) return;
            else if(Current.NearMerchant) Rewards.VisitMerchant();
            else if (Current.NearChest) Rewards.Show(Current.Room.Chest);
            else if (Current.NearImp)
            {
                Current.FreeImp();
                Rewards.Show(Current.Room.Imp);
            }
            else if (Current.Room.Type==RoomType.Rest) RestRequested?.Invoke(Hero);
            else if (Current.Room.Type==RoomType.Shop && (Body.position-(Vector2)Current.spawnPoint.position).sqrMagnitude<=1.44f)
            {
                ShopRequested?.Invoke(Current.Room);
                Rewards.Show(Run.Economy.Shop(Current.Room));
            }
#if UNITY_EDITOR
            else if (debugMode && Current.Room.Type==RoomType.Event) CompleteEvent(Current.Room);
#endif
            else UseExit();
        }

#if UNITY_EDITOR
        public bool Preview()
        {
            if (Hero.IsDead || (!CanEnter(selection) && !previewLocked)) return false;
            return testStage==1 && !testTheme ? Choose(selection,testFloor) : StartAt(selection,testFloor,testStage);
        }

        [ContextMenu("테스트 / 현재 방 그래프 출력")]
        void PrintGraph()
        {
            if (Run?.Stage == null) return;
            var log = new System.Text.StringBuilder();
            log.AppendLine($"{Run.Data.displayName} {Run.Floor}-{Run.StageNumber}   Seed {Run.Seed}");
            foreach (var r in Run.Stage.Rooms)
            {
                log.Append($"{r.Cell} {r.Type}  거리 {r.Distance}  연결");
                foreach (var neighbor in r.Links) log.Append(" ").Append(neighbor.Cell);
                log.AppendLine();
            }
            Debug.Log(log.ToString(),this);
        }
#endif
    }
}
