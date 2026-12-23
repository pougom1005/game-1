using UnityEngine;
using UnityEngine.InputSystem;
using DarkFantasy.Data;

namespace DarkFantasy
{
    // 기존 씬의 직렬화된 장비와 장착·교체 진입점을 유지하고 표시는 Canvas에 위임한다.
    public sealed class InventoryDebugPanel : MonoBehaviour
    {
        [SerializeField] SkillController inventory;
        [SerializeField] SkillPool skills;
        [SerializeField] RelicPool relics;
        [SerializeField] EnemySpawner spawner;
        [SerializeField] RelicData[] initialRelics;
        [SerializeField] InventoryBagView bagPrefab;
        InventoryBagView bag;
        WeaponController weapon;
        int selected = -1, moving = -1;
        bool skillPage, showWeapon, hidden = true;
        float previousScale;
        string notice = "";
        SharedItemData candidate;
        ItemSource source;
        bool placing;
        internal bool RewardOpen { get; set; }
        // 획득 대기 중인 레벨업이나 상자 보상의 주인. 받거나 버리거나 돌아갈 때까지 가방을 닫지 않는다.
        internal RewardController Rewards { get; private set; }
        internal System.Func<int,bool> ConfirmTrade;
        // 획득 때문에 가방이 자동으로 열렸는지와, 결과(획득 여부)를 돌려받을 쪽
        bool autoOpened;
        System.Action<bool> finished;
        SharedSlots.Entry moveOrigin;
        public bool Placing => placing && Comparing;

        public event System.Action<SharedItemData,int> Acquired;
        public bool Comparing => candidate != null;
        public bool DebugControls { get; set; }
        public event System.Action<SharedItemData, SharedItemData> Replaced;
        public bool Hidden
        {
            get => hidden;
            set
            {
                if (hidden == value || !bag || (value && Rewards!=null)) return;
                if (!value)
                {
                    if (inventory.Stats.Health.IsDead || !weapon.isActiveAndEnabled) return;
                    // 히트 스톱을 먼저 해제하여 짧은 히트 스톱 배율이 가방을 닫을 때 복원되지 않게 한다.
                    weapon.hitStop.Stop();
                    previousScale = Time.timeScale;
                    Time.timeScale = 0;
                }
                else
                {
                    if (weapon) weapon.SuppressUiClick();
                    ConfirmTrade=null;
                    selected=-1;
                    showWeapon=false;
                    candidate = null;
                    moveOrigin = null;
                    moving = -1;
                    if (Time.timeScale == 0) Time.timeScale = previousScale;
                }
                hidden = value;
                notice = "";
                bag.SetOpen(!hidden);
                Refresh();
                if (hidden) Finish(false);
            }
        }

        // 상자, 상점, 레벨업 밖의 획득이 함께 쓰는 진입점(이벤트 보상 등).
        // 빈 장착 칸이 있으면 장착하고, 없으면 빈 보관 칸에 넣는다. 모두 찼으면 가방을 열어 교체할 아이템을 고르게 한다.
        // done에는 실제로 획득했는지를 넘긴다. 취소하면 가방은 그대로 남는다.
        public bool Acquire(SharedItemData item,ItemSource origin,System.Action<bool> done=null)
        {
            if (Comparing || RewardOpen || !inventory.CanAcquire(item,origin)) return false;
            if (inventory.Slots.FirstEmpty()>=0)
            {
                if (inventory.Equip(item,origin)<0) return false;
                done?.Invoke(true);
                return true;
            }
            bool opened=Hidden;
            if (!BeginReplacement(item,origin)) return false;
            autoOpened=opened;
            finished=done;
            return true;
        }

        // 자동으로 연 가방은 교체를 확정하거나 취소하면 닫고 게임을 재개한다.
        void Finish(bool acquired)
        {
            var report=finished;
            finished=null;
            if (autoOpened)
            {
                autoOpened=false;
                Hidden=true;
            }
            report?.Invoke(acquired);
        }

        // 배치할 때는 빈 칸이 필요하다. 교체 중에는 빈 칸에 넣을 수도 있다.
        internal bool CanConfirm => Comparing && selected>=0 && (!Placing || inventory.Slots[selected]==null);

        void Start()
        {
            DebugControls = Debug.isDebugBuild && !Campaign.InTown;
            weapon = GetComponent<WeaponController>();
            if(!weapon.InTown) foreach (var item in initialRelics) inventory.Equip(item);
            if (!bagPrefab) bagPrefab = Resources.Load<InventoryBagView>("UI/InventoryBag");
            bag = Instantiate(bagPrefab);
            bag.Bind(this,inventory,weapon);
            inventory.SlotsChanged += Refresh;
            if (inventory.Synergies) inventory.Synergies.Changed += Refresh;
            inventory.Stats.Health.Died += Abort;
        }

        internal void BeginRewards(RewardController desk)
        {
            Hidden = false;
            if (Hidden) return;
            Rewards = desk;
            Refresh();
        }
        internal void EndRewards()
        {
            if (Rewards==null) return;
            Rewards = null;
            Hidden = true;
        }

        public void Close() => Hidden = true;
        // 사망이나 장면 종료처럼 더 진행할 수 없을 때는 보상 처리 중이어도 닫는다.
        void Abort() { Rewards = null; Close(); }
        void OnDisable() => Abort();
        void OnDestroy()
        {
            if (inventory)
            {
                inventory.SlotsChanged -= Refresh;
                if (inventory.Synergies) inventory.Synergies.Changed -= Refresh;
                if (inventory.Stats && inventory.Stats.Health) inventory.Stats.Health.Died -= Abort;
            }
            if (bag) Destroy(bag.gameObject);
        }

        public void Refresh()
        {
            if (moving >= 0 && inventory.Slots[moving] != moveOrigin)
            {
                moving = -1;
                moveOrigin = null;
                notice = "";
            }
            if (!Comparing && !showWeapon && inventory.Slots[selected]==null) selected=-1;
            if (!hidden && bag) bag.Render(selected,showWeapon,candidate,moving,notice);
        }

        public void Select(int index,bool inspectWeapon=false)
        {
            if(!Comparing && moving<0 && (inspectWeapon ? showWeapon : !showWeapon && selected==index))
            { CloseDetails(); return; }
            if (index<0 || index>=inventory.Slots.Capacity || (Comparing && inspectWeapon)) return;
            if (moving >= 0)
            {
                var slots = inventory.Slots;
                if (inspectWeapon || slots[moving] != moveOrigin || !slots.Move(moving,index))
                {
                    notice = "다른 공용 슬롯을 선택하세요.";
                    Refresh();
                    return;
                }
                moving = -1;
                moveOrigin = null;
            }
            selected = !inspectWeapon && !Comparing && inventory.Slots[index]==null ? -1 : index;
            showWeapon = inspectWeapon;
            notice = "";
            Refresh();
        }

        public void CloseDetails()
        {
            selected=-1;
            showWeapon=false;
            CancelReplacement();
        }

        internal bool HasDetails=>showWeapon || selected>=0;
        internal SharedSlots.Entry Selected=>showWeapon ? null : inventory.Slots[selected];
        internal bool CanDrag => !Hidden && !Comparing && moving<0;

        internal void Drop(int from,int to,SharedSlots.Entry expected)
        {
            var slots=inventory.Slots;
            if (!CanDrag || expected==null || slots[from]!=expected || from==to) return;
            // 드래그 중에는 데이터를 건드리지 않고 유효한 슬롯에 놓을 때만 한 번 이동한다.
            bool follow=selected==from && !showWeapon;
            bool swapped=selected==to && !showWeapon;
            if (!slots.Move(from,to)) return;
            if (follow || swapped) Select(follow ? to : from);
        }

        public void BeginMove()
        {
            if (Hidden || Comparing || showWeapon || moving>=0) return;
            moveOrigin = inventory.Slots[selected];
            if (moveOrigin == null) return;
            moving = selected;
            notice = "이동하거나 맞바꿀 슬롯을 선택하세요.";
            Refresh();
        }

        // 획득 경로를 확정까지 유지해 상자 제한과 중복 여부를 다시 검증한다.
        public bool BeginAcquisition(SharedItemData item,ItemSource origin) =>
            BeginOffer(item,origin,inventory.Slots.Free>0);

        public bool BeginReplacement(SharedItemData item,ItemSource origin=ItemSource.General) => BeginOffer(item,origin,false);

        bool BeginOffer(SharedItemData item,ItemSource origin,bool place)
        {
            var slots = inventory.Slots;
            if (!inventory.CanAcquire(item,origin) || Comparing || Rewards!=null || (!place && slots.Used==0)) return false;
            Hidden = false;
            if (Hidden) return false;
            moving = -1;
            moveOrigin = null;
            source = origin;
            candidate = item;
            placing = place;
            if (place)
            {
                selected = slots.FirstEmpty();
            }
            else if (slots[selected] == null)
                foreach (var entry in slots.Items()) { selected = entry.Slot; break; }
            Select(selected);
            return true;
        }

        public void CancelReplacement()
        {
            ConfirmTrade=null;
            moving = -1;
            moveOrigin = null;
            candidate = null;
            notice = "";
            Refresh();
            Finish(false);
        }

        public bool ConfirmReplacement()
        {
            if (!CanConfirm) return false;
            var next = candidate;
            SharedItemData previous = null;
            var trade=ConfirmTrade;
            if (trade!=null) previous=inventory.Slots[selected]?.Item;
            bool success = trade!=null ? trade(selected) : inventory.Slots[selected]==null ? inventory.AcquireAt(selected,next,source)>=0 :
                inventory.TryReplace(selected,next,out previous,source);
            if (!success)
            {
                notice = "슬롯 위치와 획득 조건을 확인하세요.";
                Refresh();
                return false;
            }
            ConfirmTrade=null;
            candidate = null;
            // 선택을 정리하는 과정에서 취소로 보고되지 않도록 결과 통지를 잠시 떼어 둔다.
            int slot=selected;
            var report=finished;
            bool close=autoOpened;
            finished=null;
            autoOpened=false;
            Select(slot);
            if (previous) Replaced?.Invoke(previous,next);
            Acquired?.Invoke(next,slot);
            finished=report;
            autoOpened=close;
            Finish(true);
            return true;
        }

        bool Available(SharedItemData item) => inventory.CanAcquire(item,ItemSource.General);
        int PageCount => Mathf.Min(8,skillPage ? skills.Registered.Count : relics.Registered.Count);
        SharedItemData Option(int index) => skillPage ? skills.Registered[index] : relics.Registered[index];

        internal string DebugInfo()
        {
            var list = new System.Text.StringBuilder("Tab 전환    Shift 교체    H 초기화    ");
            for (int i=0;i<PageCount;i++)
                if (Available(Option(i))) list.Append($" F{i+1} {Option(i).displayName}  ");
            if (TryGetComponent<SynergyDebugPanel>(out var samples)) list.Append("\n").Append(samples.Hint);
            return list.ToString();
        }

        void Update()
        {
            var keys = Keyboard.current;
            if (Hidden || keys == null || bag.Confirming) return;
            string old = notice;
            ReadInput(keys);
            if (old != notice) Refresh();
        }

        void ReadInput(Keyboard keys)
        {
            var slots = inventory.Slots;
            if (RewardOpen && !Comparing) return;
            if (keys.leftBracketKey.wasPressedThisFrame) Select(selected<=0 ? slots.Capacity-1 : selected-1);
            if (keys.rightBracketKey.wasPressedThisFrame) Select((selected+1)%slots.Capacity);
            if (Comparing)
            {
                if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame) bag.RequestConfirm();
                return;
            }
            if (keys.iKey.wasPressedThisFrame) Select(Mathf.Max(0,selected),!showWeapon);
            if (DebugControls && keys.tabKey.wasPressedThisFrame) { skillPage = !skillPage; Refresh(); }
            for (int i=0; DebugControls && i<PageCount; i++)
            {
                if (!keys[(Key)((int)Key.F1+i)].wasPressedThisFrame) continue;
                var data = Option(i);
                if (!Available(data)) { notice = "현재 획득할 수 없는 아이템입니다."; return; }
                if (slots.Free == 0 || keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed)
                {
                    if (!BeginReplacement(data)) notice = "교체할 장착 아이템이 없습니다.";
                    return;
                }
                BeginAcquisition(data,ItemSource.General);
                return;
            }
            if (showWeapon && (keys.mKey.wasPressedThisFrame || keys.backspaceKey.wasPressedThisFrame))
            {
                notice = "미궁에서는 전용 무기를 변경할 수 없습니다.";
                return;
            }
            if (keys.mKey.wasPressedThisFrame)
            {
                if (moving<0) BeginMove(); else CancelReplacement();
            }
            if (DebugControls && keys.backspaceKey.wasPressedThisFrame)
            {
                CancelReplacement();
                notice = inventory.Unequip(selected) ? "해제 완료" : "빈 슬롯";
            }
            if (DebugControls && keys.hKey.wasPressedThisFrame)
            {
                CancelReplacement();
                inventory.ResetRun();
                notice = "공용 인벤토리 초기화 완료";
            }
            if (DebugControls && spawner && keys.qKey.wasPressedThisFrame)
            {
                if (spawner.IsSpawning) spawner.StopSpawning(); else spawner.StartSpawning();
            }
        }


    }
}
