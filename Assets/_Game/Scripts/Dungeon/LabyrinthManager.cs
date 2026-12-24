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
        public DungeonThemeData[] Themes {get;internal set;}
        public DungeonThemeData Theme=>Themes[Floor-1];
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
        [Range(1.5f,3)] public float combatScale=2,eliteScale=2.5f,bossScale=3,utilityScale=2;
        [Range(3,4)] public int passageWidth=4;
        [Tooltip("방 벽에서 이웃과의 접합면까지의 거리(가로, 세로). 두 방의 값을 더하면 통로 길이가 된다.")]
        public Vector2Int passage=new(4,4);
        [Tooltip("방 안쪽으로 이만큼 들어와야 전투를 시작하고 문을 잠근다."),Range(2,4)] public float entryDepth=3;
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
                if (!Begin(selection)) Debug.LogError("미궁 시작 설정을 확인하세요.",this);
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
            return CanEnter(kind) && StartAt(kind,1,1);
        }

        bool StartAt(LabyrinthKind kind,int floor,int stage)
        {
            var data = kind==LabyrinthKind.TrialLabyrinth ? trial : awakening;
            int runSeed = fixedSeed ? seed : Guid.NewGuid().GetHashCode();
            if (!economyData || !economyData.Valid || Rewards.Active) return false;
            var balance=DungeonDifficultyData.Load();
            if (!balance || balance.ranks.Length!=5) return false;
            var run=new LabyrinthRunState { Data=data, Seed=runSeed, Themes=DungeonThemeData.Draw(runSeed), Balance=balance, Tier=Campaign.Running?Campaign.Tier:0 };
            run.Economy=new RunEconomy(run,player,economyData);
            if (!Load(run,floor,stage)) return false;
            player.GetComponent<PlayerMovement>().enabled = true;
            player.GetComponent<WeaponController>().enabled = true;
            return true;
        }

        bool Load(LabyrinthRunState run,int floor,int stage)
        {
            if (changing || Hero.IsDead || !run.Data) return false;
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
                Enter(graph.Entrance,rooms[graph.Entrance].spawnPoint.position);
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
            if(stageRoot) { stageRoot.SetActive(false); Destroy(stageRoot); }
            rooms.Clear();
            stageRoot=new GameObject("Connected caves");
            stageRoot.transform.SetParent(transform,false);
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
            if(!Run.Ended) Load(Run,floor,stage);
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
            if(!Ready || next==Current || Current.Room.State==RoomState.InCombat || !rooms.ContainsKey(next.Room)) return;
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
            if(arrival is Vector2 position)
            {
                Body.GetComponent<PlayerDodge>().Cancel();
                Body.linearVelocity=Vector2.zero;
                Body.position=position;
                Body.transform.position=new Vector3(position.x,position.y,Body.transform.position.z);
                Physics2D.SyncTransforms();
                view.transform.position=new Vector3(position.x,position.y,view.transform.position.z);
            }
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
            if (Run == null || Run.Ended || room == null || !Run.Stage.Rooms.Contains(room) ||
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
            StartCoroutine(Run.StageNumber==5 ? Travel(Run.Floor+1,1) : Travel(Run.Floor,Run.StageNumber+1));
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
            if (!k.eKey.wasPressedThisFrame) return;
            if(Current.NearMerchant) Rewards.VisitMerchant();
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
            return StartAt(selection,testFloor,testStage);
        }

        [ContextMenu("테스트 / 현재 방 그래프 출력")]
        void PrintGraph()
        {
            if (Run == null) return;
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
