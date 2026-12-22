using UnityEngine;
using UnityEngine.InputSystem;
using DarkFantasy.Data;

namespace DarkFantasy
{
    // 목록은 장착 변경 시에만 다시 만들고 타이머만 낮은 빈도로 갱신한다.
    public sealed class InventoryDebugPanel : MonoBehaviour
    {
        [SerializeField] SkillController inventory;
        [SerializeField] SkillPool skills;
        [SerializeField] RelicPool relics;
        [SerializeField] EnemySpawner spawner;
        [SerializeField] RelicData[] initialRelics;
        WeaponController weapon;
        CharacterStats stats;
        int selected, moving = -1;
        bool skillPage, showWeapon;
        SharedItemData candidate;
        SynergyDebugPanel synergies;
        public bool Comparing => candidate != null;
        public bool Hidden { get; set; }
        public event System.Action<SharedItemData, SharedItemData> Replaced;
        string incoming, incomingTitle, detailTitle;
        string notice = "Tab으로 추가 목록 전환";
        readonly string[] state = new string[EquipmentRules.SharedSlotCount];
        readonly string[] names = new string[EquipmentRules.SharedSlotCount];
        string summary, details, choices, attributes, weaponName;
        float nextRefresh;
        GUIStyle small, heading, slotName;
        static Color Gold => new Color(1,.81f,.46f);
        static Color Aqua => new Color(.41f,.89f,.94f);
        static Color Ink => new Color(.043f,.045f,.094f,.96f);

        void Start()
        {
            stats = inventory.Stats;
            weapon = GetComponent<WeaponController>();
            synergies = GetComponent<SynergyDebugPanel>();
            weaponName = "전용 무기    " + weapon.Equipped.displayName + "     ·    고정     I 상세";
            inventory.SlotsChanged += Rebuild;
            foreach (var item in initialRelics) inventory.Equip(item);
            Page();
            Rebuild();
        }

        void OnDestroy()
        {
            if (inventory) inventory.SlotsChanged -= Rebuild;
            if (small != null && small.font) Destroy(small.font);
        }

        void Page()
        {
            choices = skillPage ? "F1 화염구    F2 서리 칼날    F3 연쇄 번개\nF4 독구름    F5 회전 참격    F6 수압탄" :
                "F1 강철 심장       F2 광전사의 인장\nF3 시간의 모래    F4 수호자의 문장\nF5 생명의 씨앗    F6 폭풍의 파편\nF7 성광의 깃털    F8 심연의 눈";
        }

        void Rebuild()
        {
            var slots = inventory.Slots;
            summary = $"공용 장비     {slots.Used} / {slots.Capacity}     빈칸 {slots.Free}";
            for (int i = 0; i < slots.Capacity; i++)
            {
                names[i] = $"{i+1:00} " + (slots[i]?.Item.displayName ?? "—");
                state[i] = slots[i]?.Skill != null ? "스킬" : "유물";
            }
            Select(selected,showWeapon);
        }

        static string Title(ItemData item) => !item ? "빈 슬롯" :
            (item is WeaponData ? "무기" : item is CommonSkillData ? "스킬" : "유물") + "    " + item.displayName;

        // 비교할 때는 두 아이템 모두 장착 보정 전의 데이터로 표시한다.
        static string Describe(ItemData item)
        {
            if (!item) return "교체하려면 장착된 슬롯을 선택하세요.";
            string tags = string.Join(" · ",item.tags.attackTags) + "    " + string.Join(" · ",item.tags.elementTags);
            if (item is WeaponData w)
                return $"{tags}\n공격력 {w.attackPower:g}   간격 {w.attackInterval:g}초   사거리 {w.range:g}   각도 {w.angle:g}°\n{w.description}";
            if (item is CommonSkillData s)
            {
                string scaling = s.attackCoefficient == 0 ? "" : $" + 공격력 × {s.attackCoefficient:g}";
                return $"{tags}\n기본 피해 {s.baseDamage:g}{scaling}    기본 재사용 {s.cooldownSeconds:g}초\n{s.description}";
            }
            return tags + "\n" + ((RelicData)item).description;
        }

        void Select(int index, bool inspectWeapon = false)
        {
            selected = index;
            showWeapon = inspectWeapon;
            ItemData item = inspectWeapon ? weapon.Equipped : inventory.Slots[index]?.Item;
            detailTitle = (Comparing ? "현재    " : "") + Title(item);
            details = Describe(item);
            nextRefresh = 0;
        }

        // 향후 보상이나 상점에서도 후보를 전달할 수 있다. 확정 전에는 장착 상태를 변경하지 않는다.
        public bool BeginReplacement(SharedItemData item)
        {
            if (!item || Comparing || inventory.Slots.Used == 0) return false;
            moving = -1;
            candidate = item;
            incomingTitle = "신규    " + Title(item);
            incoming = Describe(item);
            if (inventory.Slots[selected] == null)
                foreach (var entry in inventory.Slots.Items()) { selected = entry.Slot; break; }
            Select(selected);
            notice = "[ ] 대상 선택     Enter 교체 확정     Esc 취소";
            return true;
        }

        public void CancelReplacement()
        {
            candidate = null;
            Select(selected);
            notice = "교체 취소";
        }

        public bool ConfirmReplacement()
        {
            if (!Comparing) return false;
            var next = candidate;
            if (!inventory.TryReplace(selected, next, out var previous))
            {
                notice = inventory.Slots[selected] == null ? "빈 슬롯입니다. 다른 슬롯을 선택하세요." : "중복 또는 장착 불가 · Esc 취소";
                return false;
            }
            candidate = null;
            Select(selected);
            notice = previous.displayName + " → " + next.displayName + " 교체 완료";
            Replaced?.Invoke(previous, next);
            return true;
        }

        void ReadInput(Keyboard keys)
        {
            var slots = inventory.Slots;
            if (keys.leftBracketKey.wasPressedThisFrame) Select((selected+slots.Capacity-1)%slots.Capacity);
            if (keys.rightBracketKey.wasPressedThisFrame) Select((selected+1)%slots.Capacity);
            if (Comparing)
            {
                if (keys.escapeKey.wasPressedThisFrame) CancelReplacement();
                else if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame) ConfirmReplacement();
                return;
            }
            if (keys.iKey.wasPressedThisFrame) Select(selected,!showWeapon);
            if (keys.tabKey.wasPressedThisFrame) { skillPage = !skillPage; Page(); }
            int count = skillPage ? skills.Registered.Count : relics.Registered.Count;
            for (int i=0; i<Mathf.Min(count,8); i++)
            {
                if (!keys[(Key)((int)Key.F1+i)].wasPressedThisFrame) continue;
                SharedItemData data = skillPage ? skills.Registered[i] : relics.Registered[i];
                if (slots.Free == 0 || keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed)
                {
                    if (!BeginReplacement(data)) notice = "교체할 장착 아이템이 없습니다.";
                    return;
                }
                int index = inventory.Equip(data);
                if (index >= 0) Select(index);
                notice = index >= 0 ? data.displayName + " 장착" : "중복 또는 장착 불가";
                return;
            }
            if (showWeapon && (keys.mKey.wasPressedThisFrame || keys.backspaceKey.wasPressedThisFrame))
            {
                notice = "미궁에서는 전용 무기를 변경할 수 없습니다.";
                return;
            }
            if (keys.mKey.wasPressedThisFrame)
            {
                if (moving < 0)
                {
                    if (slots[selected] != null) moving = selected;
                    notice = moving >= 0 ? $"{moving+1}번 선택 · 목적지에서 M" : "빈칸은 이동할 수 없습니다";
                }
                else
                {
                    notice = slots.Move(moving,selected) ? "슬롯 이동 완료" : "이동 취소";
                    moving = -1;
                }
            }
            if (keys.backspaceKey.wasPressedThisFrame)
            {
                moving = -1;
                notice = inventory.Unequip(selected) ? "해제 완료" : "빈 슬롯";
            }
            if (keys.hKey.wasPressedThisFrame)
            {
                moving = -1;
                inventory.ResetRun();
                notice = "공용 인벤토리 초기화 완료";
            }
            if (spawner && keys.qKey.wasPressedThisFrame)
            {
                if (spawner.IsSpawning) spawner.StopSpawning(); else spawner.StartSpawning();
            }
        }

        void Update()
        {
            if (Hidden) return;
            if (Keyboard.current != null) ReadInput(Keyboard.current);
            var slots = inventory.Slots;
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + .12f;
            foreach (var entry in slots.Items())
            {
                if (entry.Skill != null)
                {
                    state[entry.Slot] = entry.Skill.Remaining > 0 ? $"스킬   {entry.Skill.Remaining:0.0}s" :
                        entry.Skill.Ready ? "스킬   준비" : "스킬   정지";
                    continue;
                }
                var relic = entry.Relic;
                bool applied = false, condition = false;
                float cd = 0, left = 0;
                foreach (var effect in relic.Effects)
                {
                    applied |= effect.Applied;
                    condition |= effect.Data.trigger <= RelicTrigger.PlayerState;
                    cd = Mathf.Max(cd,effect.Cooldown);
                    left = Mathf.Max(left,effect.Remaining);
                }
                state[entry.Slot] = "유물   " + (!relic.Active ? "정지" : left>0 ? $"활성 {left:0.0}s" :
                    applied ? "활성" : cd>0 ? $"대기 {cd:0.0}s" : condition ? "비활성" : $"준비 ×{relic.TriggerCount}");
            }
            var v = stats.Final;
            attributes = $"HP {stats.CurrentHealth:0.#}/{v.maxHealth:0.#}     공격 {v.TotalAttack(weapon.Equipped.attackPower):0.##}     방어 {stats.Health.EffectiveDefense:0.##}\n" +
                $"이동 {v.moveSpeed:0.##}    공속 {v.attackSpeed:0.##}    치명타 {v.criticalChance*100:0.#}% ×{v.criticalMultiplier:0.##}\n" +
                $"스킬 감소 {100*Mathf.Clamp01(v.cooldownReduction+stats.SkillCooldownBonus):0.#}%" +
                (spawner ? $"    생성기 {(spawner.IsSpawning?"ON":"OFF")}  {spawner.AliveCount}마리" : "");
        }

        static void Fill(float x,float y,float w,float h,Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        internal void Label(float x,float y,float width,string value,Color color,int height=25,bool big=false)
        {
            GUI.color = color;
            GUI.Label(new Rect(x,y,width,height),value,big?heading:small);
            GUI.color = Color.white;
        }

        GUI.WindowFunction drawWindow;

        void OnGUI()
        {
            if (Hidden || !weapon || !weapon.Equipped || Screen.width == 0 || Screen.height == 0) return;
            // 창은 월드의 체력 및 피해량 표시를 그린 뒤에 합성한다.
            var saved = GUI.matrix;
            float scale = Mathf.Min(Screen.width/1580f,Screen.height/870f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
            GUI.Window(GetEntityId().GetHashCode(),new Rect(Screen.width/scale-552,12,540,846),
                drawWindow ??= DrawInventory,GUIContent.none,GUIStyle.none);
            GUI.matrix=saved;
        }

        void DrawInventory(int windowId)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (small == null)
            {
                var font = Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Arial"},15);
                small = new GUIStyle(GUI.skin.label){font=font,fontSize=15,fontStyle=FontStyle.Bold,wordWrap=true};
                heading = new GUIStyle(small){fontSize=19};
                slotName = new GUIStyle(small){fontSize=14,wordWrap=false};
            }
            Fill(0,0,540,846,Ink);
            Label(16,8,505,summary,Gold,30,true);
            Fill(12,42,516,40,showWeapon ? new Color(.29f,.22f,.14f) : new Color(.15f,.13f,.18f));
            if (weapon.Equipped.icon) GUI.DrawTexture(new Rect(22,47,48,30),weapon.Equipped.icon.texture,ScaleMode.ScaleToFit);
            Label(82,49,437,weaponName,Gold);
            for (int i=0;i<names.Length;i++)
            {
                float x=12+(i%3)*173,y=89+(i/3)*52;
                var entry=inventory.Slots[i];
                bool focus = !showWeapon && i==selected;
                Fill(x,y,169,48,focus?new Color(.24f,.23f,.34f):new Color(.105f,.11f,.18f));
                if(focus || i==moving) Fill(x,y,3,48,i==moving?Aqua:Gold);
                if(entry?.Item.icon) GUI.DrawTexture(new Rect(x+6,y+8,31,31),entry.Item.icon.texture,ScaleMode.ScaleToFit);
                GUI.Label(new Rect(x+37,y+1,132,24),names[i],slotName);
                if(entry!=null) Label(x+39,y+22,130,state[i],entry.Skill!=null?Aqua:Gold);
            }
            Fill(12,302,516,110,new Color(.10f,.10f,.17f));
            Label(20,305,498,detailTitle,Gold,27,true);
            Label(20,335,498,details,Color.white,76);
            if (Comparing)
            {
                Fill(12,418,516,110,new Color(.08f,.16f,.19f));
                Label(20,421,498,incomingTitle,Aqua,27,true);
                Label(20,451,498,incoming,Color.white,76);
            }
            if (synergies) synergies.DrawInventory(this, Comparing ? 116 : 0);
            if (Comparing)
            {
                Fill(12,700,516,1,Gold);
                Label(16,744,510,"장착 전 기본 수치 비교   ·   무기 교체 불가",Color.white);
            }
            else
            {
                Fill(12,600,516,1,Gold);
                Label(16,604,510,skillPage?"Tab   공용 스킬     F키 추가    Shift + F키 교체":"Tab   유물     F키 추가    Shift + F키 교체",Gold);
                Label(16,630,510,choices,Color.white,86);
                Label(16,744,510,"[ ] 선택   M 이동   Backspace 해제   H 초기화" +
                    (spawner ? "   Q 생성기" + (synergies ? "   V 상태" : "") : "   V 닫기"),Color.white);
            }
            Label(16,717,510,notice,Aqua);
            Label(16,773,510,attributes,Gold,72);
        }
    }
}
