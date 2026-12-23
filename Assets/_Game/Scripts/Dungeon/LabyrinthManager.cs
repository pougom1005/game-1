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
                Enter(graph.Entrance,Vector2Int.zero);
                return true;
            }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException)
            {
                Debug.LogError(e.Message,this);
                return false;
            }
            finally { changing = false; }
        }

        void Enter(RoomRuntimeData room,Vector2Int from)
        {
            movedFrame = Time.frameCount;
            if (Current)
            {
                Current.gameObject.SetActive(false);
                Destroy(Current.gameObject);
            }
            // 투사체와 장판이 다른 방의 적에게 닿지 않도록 서로 다른 월드 좌표를 쓴다.
            Vector3 center = new Vector3(room.Cell.x*40 + ((Run.Floor-1)*5+Run.StageNumber-1)*800,room.Cell.y*40,0);
            Current = Instantiate(Run.Data.template,center,Quaternion.identity,transform);
            var position = Current.Enter(this,room,from);
            Body.GetComponent<PlayerDodge>().Cancel();
            Body.linearVelocity = Vector2.zero;
            Body.position = position;
            Body.transform.position = position;
            view.transform.position = new Vector3(position.x,position.y,view.transform.position.z);
            RoomEntered?.Invoke(room);
            if (room.Type==RoomType.Event && room.Interaction==InteractionState.Pending)
            {
                room.Interaction = InteractionState.Running;
                EventRequested?.Invoke(room);
            }

        }

        bool Ready => Run != null && !Run.Ended && !changing && !Hero.IsDead && movedFrame!=Time.frameCount &&
            (!inventory || inventory.Hidden) && !Rewards.Active && Run.Economy.Waiting==0;

        public bool TryMove(RoomDoor door)
        {
            if (!Ready || !door || !door.Open || Current.Door(door.direction)!=door ||
                Current.Room.State==RoomState.InCombat) return false;
            var next = Current.Room.Neighbor(door.direction);
            if (next==null) return false;
            changing = true;
            try { Enter(next,-door.direction); }
            finally { changing = false; }
            return true;
        }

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
            if (Run.Economy.Pending!=null)
            {
                Rewards.Show(Run.Economy.Pending);
                return false;
            }
            Run.Payout.ClearFloor(Run);
            if (Run.Final) Finish(true);
            else if (Run.StageNumber==5) return Load(Run,Run.Floor+1,1);
            else return Load(Run,Run.Floor,Run.StageNumber+1);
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
            Current.gameObject.SetActive(false);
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
            if (debugMode && Ready && k.f10Key.wasPressedThisFrame && Current.Room.State!=RoomState.InCombat && Run.Stage.ExitReady)
            {
                Enter(Run.Stage.Exit,Vector2Int.zero);
                return;
            }
#endif
            if (!Ready) return;
            if(Campaign.Running && k.rKey.wasPressedThisFrame) { Retire(); return; }
            if (!k.eKey.wasPressedThisFrame) return;
            if(Current.NearMerchant) Rewards.VisitMerchant();
            else if (Current.NearChest) Rewards.Show(Current.Room.Chest);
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
