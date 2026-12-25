using UnityEngine;
using UnityEngine.InputSystem;
using DarkFantasy.Data;

namespace DarkFantasy
{
    [RequireComponent(typeof(LabyrinthManager))]
    public sealed class LabyrinthPanel : MonoBehaviour
    {
        LabyrinthManager manager;
        LabyrinthHudView view;
        LabyrinthRunState run;
        InventoryDebugPanel inventory;
        CombatFeedback feedback;
        Health hero, boss;
        PlayerDodge dash;
        BossHealthBar bossBar;
        bool collapsed;
        [SerializeField, Min(.1f)] float promptRadius = 1.2f;

        void Awake()
        {
            manager = GetComponent<LabyrinthManager>();
            hero = manager.player.GetComponent<Health>();
            dash=hero.GetComponent<PlayerDodge>();
            feedback = hero.GetComponent<CombatFeedback>();
            inventory = hero.GetComponent<InventoryDebugPanel>();
            view = new LabyrinthHudView(transform,manager);
        }

        void OnEnable()
        {
            view.Root.gameObject.SetActive(true);
            if (feedback) feedback.HideOverhead = true;
            hero.Changed += LifeChanged;
            manager.HallEntered += EnterHall;
            manager.RoomEntered += Refresh;
            manager.RoomCleared += Refresh;
            manager.OnLabyrinthEnded += End;
            if (manager.Current) Refresh(manager.Current.Room);
            else if (manager.Hall) EnterHall();
        }

        void Start()
        {
            LifeChanged(hero.Current,hero.Maximum);
            if (!manager.Current && !manager.Hall && !manager.Waking)
                view.Result.text = manager.CanEnter(manager.selection) ? "미궁에 입장할 수 없습니다" : "시련의 미궁을 먼저 클리어하세요";
        }

        void OnDisable()
        {
            manager.HallEntered -= EnterHall;
            manager.RoomEntered -= Refresh;
            manager.RoomCleared -= Refresh;
            manager.OnLabyrinthEnded -= End;
            if (hero) hero.Changed -= LifeChanged;
            if (feedback) feedback.HideOverhead = false;
            if (run != null) Unsubscribe();
            run = null;
            if (view.Root) view.Root.gameObject.SetActive(false);
        }

        void OnDestroy() => view?.Release();

        void LifeChanged(float current,float max)
        {
            LabyrinthHudView.Fill(view.HeroFill,max>0 ? current/max : 0);
            view.Life.text = $"{current:0.#} / {max:0.#}";
        }

        void Unsubscribe()
        {
            run.GoldChanged-=ShowGold;
            run.Economy.ProgressChanged-=ShowProgress;
        }

        void ShowProgress()
        {
            var progress=run.Economy;
            LabyrinthHudView.Fill(view.ExperienceFill,(float)progress.Experience/progress.Required);
            view.Experience.text=$"미궁 Lv. {progress.Level}      {progress.Experience:N0} / {progress.Required:N0} EXP";
        }

        void ShowGold(int value) => view.Money.text = value.ToString("N0");

        void EnterHall()
        {
            Follow();
            view.Result.text = "";
            view.Title.text = run.Data.displayName;
            view.Stage.text = $"{run.Floor}층   ·   테마 선택";
        }

        void Follow()
        {
            if (manager.Run != run)
            {
                if (run != null) Unsubscribe();
                run = manager.Run;
                run.GoldChanged += ShowGold;
                run.Economy.ProgressChanged+=ShowProgress;
                ShowProgress();
                ShowGold(run.Gold);
            }
        }

        void Refresh(RoomRuntimeData room)
        {
            Follow();
            view.Result.text = "";
            view.Title.text = run.Data.displayName+" · "+run.Theme.title;
            view.Stage.text = $"{run.Floor}층   ·   {run.StageNumber} 스테이지";
            // 방문한 방과 그 방에 이어진 통로만 표시한다.
            view.Map.Refresh(run.Stage,manager.Current.Room);
            if (run.Ended) End();
        }

        // 기존 보스 체력 보간기를 공유한다. 두 번째 체력바를 생성하지 않는다.
        internal void BindBoss(Health unit,BossHealthBar bar,string displayName)
        {
            boss = unit;
            bossBar = bar;
            view.BossName.text = displayName;
        }

        void End()
        {
            view.Result.text = run.Cleared ? "미궁 클리어" : "미궁 도전 실패";
            if (Campaign.Running) view.Result.text = "";
            else if (run.Cleared && run.Data.kind==LabyrinthKind.TrialLabyrinth)
                view.Result.text += "\n각성의 미궁 해금";
            view.Boss.gameObject.SetActive(false);
            view.Prompt.gameObject.SetActive(false);
            view.Marker.gameObject.SetActive(false);
            view.Sign.gameObject.SetActive(false);
        }

        // 문 위쪽 벽에 그 문의 테마 정보를 띄운다. 다른 창이 열려 있거나 멀어지면 숨긴다.
        void ShowDoor(ThemeHall.Door door)
        {
            view.Sign.gameObject.SetActive(door!=null);
            if (door==null) return;
            view.SignTitle.text = door.Theme.title;
            view.SignRim.color = door.Theme.doorColor;
            view.SignLines[0].text = door.Monsters;
            view.SignLines[1].text = door.MiniBoss;
            view.SignLines[2].text = door.Boss;
            var screen = manager.view.WorldToScreenPoint(door.Point+Vector2.up*3.75f);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(view.Root,screen,null,out var local);
            var half = view.Root.rect.size*.5f-view.Sign.sizeDelta*.5f-Vector2.one*12;
            local += Vector2.up*view.Sign.sizeDelta.y*.5f;
            view.Sign.anchoredPosition = new Vector2(Mathf.Clamp(local.x,-half.x,half.x),Mathf.Clamp(local.y,-half.y,half.y));
        }

        void Update()
        {
            bool ready=run!=null && !run.Ended && manager.Current && !Campaign.Loading;
            view.Atlas.Tick(!ready || manager.MapBlocked || (inventory && !inventory.Hidden));
        }

        void LateUpdate()
        {
            bool debug = false;
#if UNITY_EDITOR
            debug = manager.debugMode;
            Diagnostics(debug);
#endif
            if (inventory) inventory.DebugControls = debug;
            bool open = (inventory && !inventory.Hidden) || manager.Rewards?.Active==true;
            if (Keyboard.current?.lKey.wasPressedThisFrame == true) collapsed = !collapsed;
            bool live = run != null && !run.Ended && manager.Current;
            view.Ability.gameObject.SetActive(live && !open);
            view.MapHint.gameObject.SetActive(live && !open && manager.Current.Room.State!=RoomState.InCombat);
            if(live) view.Map.Track(manager.Body.position-(Vector2)manager.Current.transform.position);
            view.Map.gameObject.SetActive(live && !open && !collapsed && !view.Atlas.Open);
            view.Wallet.gameObject.SetActive(run != null && !open);
            bool showBoss = live && boss && boss.isActiveAndEnabled && !boss.IsDead &&
                manager.Current.Room.State == RoomState.InCombat;
            view.Boss.gameObject.SetActive(showBoss);
            if (live && dash) LabyrinthHudView.Fill(view.DashFill,dash.Gauge);
            if (showBoss) LabyrinthHudView.Fill(view.BossFill,bossBar.Displayed);
            ShowDoor(open ? null : manager.NearDoor);
            if (!live)
            {
                view.Prompt.gameObject.SetActive(false);
                view.Marker.gameObject.SetActive(false);
                return;
            }

            Interaction(open,debug);
        }

        void Interaction(bool inventoryOpen,bool debug)
        {
            var current = manager.Current;
            var room = current.Room;
            bool exit = current.ExitPortal != null;
            bool landmark = room.Type is RoomType.Rest or RoomType.Shop ||
                (room.Type == RoomType.Event && !room.Cleared);
            bool usable = exit ? run.Stage.ExitReady : landmark && (room.Type != RoomType.Event || debug);
            var target = current.ExitPortal;
            Vector3 position = target ? target.transform.position : current.spawnPoint.position;
            bool near = exit ? manager.InsideExit :
                (manager.Body.position-(Vector2)position).sqrMagnitude <= promptRadius*promptRadius;
            if (current.MerchantReady && !near)
            {
                position=current.MerchantPoint;
                landmark=true;
                usable=true;
                near=current.NearMerchant;
            }
            else if (current.ImpMarker && !near)
            {
                position=current.ImpMarker.position;
                landmark=true;
                usable=true;
                near=current.NearImp;
            }
            if(current.NearMerchant) {position=current.MerchantPoint; near=usable=true;}
            else if (current.NearChest)
            {
                position=current.ChestMarker.position;
                near=usable=true;
            }
            else if (current.NearImp)
            {
                position=current.ImpMarker.position;
                near=usable=true;
            }
            bool prompt = !inventoryOpen && usable && near;
            bool marker = !inventoryOpen && landmark && !prompt;
            view.Prompt.gameObject.SetActive(prompt);
            view.Marker.gameObject.SetActive(marker);
            if (!prompt && !marker) return;
            // 방 중앙 또는 출구의 월드 위치를 기준으로 카메라 이동을 따라간다.
            var screen = manager.view.WorldToScreenPoint(position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(view.Root,screen,null,out var local);
            if (prompt)
            {
                // 입력을 처리하는 LabyrinthManager.Update와 같은 우선순위로 안내한다.
                view.Key.text = current.NearMerchant ? "F - 대화" : current.NearChest ? "F - 열기" :
                    current.NearImp ? "F - 대화" : exit ? "F - 입장" : "F - 이용";
                view.Prompt.anchoredPosition = local + Vector2.up*130;
            }
            if (marker)
            {
                var markerType=current.MerchantReady || current.ImpMarker?RoomType.Shop:room.Type;
                if (view.Marker.marker != markerType)
                {
                    view.Marker.marker = markerType;
                    view.Marker.SetVerticesDirty();
                }
                view.Marker.rectTransform.anchoredPosition = local + Vector2.up*90;
            }
        }

#if UNITY_EDITOR
        float nextReport;
        void Diagnostics(bool visible)
        {
            view.Diagnostics.gameObject.SetActive(visible);
            if (!visible || run == null || Time.unscaledTime < nextReport) return;
            nextReport = Time.unscaledTime+.2f;
            var stage = run.Stage;
            var room = manager.Current;
            var remaining = room.Spawner ? room.Spawner.Remaining : 0;
            view.Diagnostics.text = $"시드 {run.Seed}    방 {stage.Rooms.Count}개    목적지 {stage.Destination.Distance}칸\n" +
                $"{room.Room.Type}  ·  {room.Room.State}    남은 적 {remaining}\n" +
                $"보스 {(stage.Guardian==null?"없음":stage.Guardian.Cleared?"처치":"미처치")}   출구 {(stage.ExitReady?"활성":"잠김")}\n" +
                "F9 재생성\nE 인벤토리    L 지도    F 상호작용";
        }
#endif
    }
}
