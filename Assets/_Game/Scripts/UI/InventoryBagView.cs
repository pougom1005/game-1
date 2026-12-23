using System.Text;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using DarkFantasy.Data;

namespace DarkFantasy
{
    // 게임 입력을 읽기 전에 가방의 일시정지를 처리한다.
    [DefaultExecutionOrder(-150)]
    public sealed partial class InventoryBagView : MonoBehaviour
    {
        [System.Serializable]
        public sealed class Card
        {
            [System.NonSerialized] public BagCell preview;
            public GameObject root;
            public Image icon;
            public Text category, title, tags, description;
        }

        public GameObject overlay;
        public RectTransform window;
        public GameObject detailHeader;
        public Button closeDetail;
        public Button close, confirm, cancel, previous, next;
        public BagCell weapon;
        public BagCell[] slots, synergies;
        public Card equipped, incoming;
        public Text storedCount, actionLabel, occupancy, message, debug, synergyTitle, effect, pageLabel;
        BagCell ghost;
        SharedSlots.Entry dragged;
        int dragIndex=-1, pointer;
        InventoryDebugPanel owner;
        SkillController inventory;
        WeaponController gear;
        Font font;
        int page, count, pinned = -1;
        readonly SynergyData[] active = new SynergyData[TagCounter.Kinds];
        static readonly string[] names = { "물리","마법","원거리","근접","무속성","불","물","얼음","번개","바람","땅","풀","빛","어둠" };
        static readonly Color32 gold = new(236,193,117,255), cyan = new(112,206,221,255);

        public void Bind(InventoryDebugPanel panel,SkillController skills,WeaponController controller)
        {
            owner = panel;
            inventory = skills;
            gear = controller;
            font = Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Arial"},24);
            foreach (var label in GetComponentsInChildren<Text>(true)) label.font = font;
            if (!EventSystem.current && !FindAnyObjectByType<EventSystem>())
            {
                var events = new GameObject("Bag Input",typeof(EventSystem),typeof(InputSystemUIInputModule));
                events.transform.SetParent(transform,false);
            }
            // 슬롯 프리팹을 그대로 재사용한다. 미리보기에는 아이템 인스턴스나 입력 처리가 없다.
            LayoutBag();
            ghost=Preview(overlay.transform);
            equipped.preview=Preview(equipped.root.transform);
            incoming.preview=Preview(incoming.root.transform);
            closeDetail.onClick.AddListener(owner.CloseDetails);
            close.onClick.AddListener(owner.Close);
            cancel.onClick.AddListener(owner.CancelReplacement);
            confirm.onClick.AddListener(()=>
            {
                if (owner.Comparing) RequestConfirm();
                else owner.BeginMove();
            });
            previous.onClick.AddListener(()=>ChangePage(-1));
            next.onClick.AddListener(()=>ChangePage(1));
            weapon.Click = ()=>owner.Select(0,true);
            for (int i=0;i<slots.Length;i++)
            {
                int index=i;
                slots[i].Bag=this;
                slots[i].Index=i;
                slots[i].Click = ()=>owner.Select(index);
            }
            for (int i=0;i<synergies.Length;i++)
            {
                int index=i;
                synergies[i].Hover = ()=>Describe(index);
                synergies[i].Leave = ()=>Describe(pinned);
                synergies[i].Click = ()=>{pinned=index; DrawSynergies();};
            }
            SetOpen(false);
        }

        BagCell Preview(Transform parent)
        {
            var cell=Instantiate(slots[0],parent,false);
            cell.gameObject.name="Item Preview";
            cell.gameObject.AddComponent<CanvasGroup>().blocksRaycasts=false;
            cell.caption.font=font;
            var rect=(RectTransform)cell.transform;
            rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.up;
            rect.sizeDelta=new Vector2(100,138);
            rect.anchoredPosition=Vector2.zero;
            cell.gameObject.SetActive(false);
            return cell;
        }

        internal void StartDrag(int index,PointerEventData e)
        {
            if (!owner.CanDrag || dragged!=null || inventory.Slots[index]==null) return;
            owner.CloseDetails();
            dragged=inventory.Slots[index];
            pointer=e.pointerId;
            dragIndex=index;
            ghost.ShowItem(dragged.Item);
            ghost.gameObject.SetActive(true);
            ghost.transform.SetAsLastSibling();
            FollowDrag(index,e);
        }

        internal void FollowDrag(int index,PointerEventData e)
        {
            if (dragIndex!=index || pointer!=e.pointerId) return;
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle((RectTransform)overlay.transform,
                e.position,e.pressEventCamera,out var point))
            {
                var rect=(RectTransform)ghost.transform;
                rect.pivot=Vector2.one*.5f;
                rect.position=point;
            }
            MarkTrash(OnTrash(e));
        }

        internal void ReleaseDrag(int index,PointerEventData e)
        {
            if (dragIndex!=index || pointer!=e.pointerId) return;
            var hit=e.pointerCurrentRaycast.gameObject;
            var target=hit ? hit.GetComponentInParent<BagCell>() : null;
            var original=dragged;
            StopDrag();
            if (OnTrash(e)) AskTrash(original);
            else if (target && target.Bag==this) owner.Drop(index,target.Index,original);
        }

        void StopDrag()
        {
            dragged=null;
            dragIndex=-1;
            if (ghost) ghost.gameObject.SetActive(false);
            MarkTrash(false);
        }

        void OnDestroy() { if (font) Destroy(font); }
        void OnDisable() { if (owner) owner.Close(); }
        void Update()
        {
            if (Campaign.Loading || !owner || !owner.isActiveAndEnabled || Keyboard.current == null) return;
            var k=Keyboard.current;
            if (owner.Hidden && (owner.RewardOpen || Time.timeScale==0)) return;
            if(!owner.Hidden && BagInput(k)) return;
            if (k.vKey.wasPressedThisFrame) owner.Hidden = !owner.Hidden;
            else if (!owner.Hidden && k.escapeKey.wasPressedThisFrame) owner.Close();
            else if (!owner.Hidden && k.bKey.wasPressedThisFrame && count>synergies.Length)
                ChangePage(page+1<Pages ? 1 : -page);
        }

        public void SetOpen(bool value)
        {
            overlay.SetActive(value);
            if (!value)
            {
                StopDrag();
                Dismiss();
                page=0;
                pinned=-1;
                detailHeader.SetActive(false);
                equipped.root.SetActive(false);
                incoming.root.SetActive(false);
            }
        }

        internal static string ElementName(ElementTag element) => names[TagCounter.Key(element)];

        internal static string Tags(ItemData item)
        {
            int mask = TagCounter.Mask(item.tags);
            var result = new StringBuilder();
            for (int i=0;i<names.Length;i++)
                if ((mask & (1<<i))!=0)
                {
                    if (result.Length>0) result.Append("  ·  ");
                    result.Append(names[i]);
                }
            return result.ToString();
        }

        static string State(RelicInstance relic)
        {
            if (!relic.Active) return "정지";
            bool conditional=false, applied=false;
            float left=0, cooldown=0;
            foreach (var e in relic.Effects)
            {
                conditional |= e.Data.trigger<=RelicTrigger.PlayerState;
                applied |= e.Applied;
                left=Mathf.Max(left,e.Remaining);
                cooldown=Mathf.Max(cooldown,e.Cooldown);
            }
            if (left>0) return $"활성  {left:0.0}초";
            if (applied) return "활성";
            if (cooldown>0) return $"대기  {cooldown:0.0}초";
            return conditional ? "조건 미충족" : "발동 준비";
        }

        void Detail(Card card,ItemData item,RelicInstance relic,string prefix,bool stored=false)
        {
            bool compare=owner.Comparing && item is SharedItemData;
            card.preview.gameObject.SetActive(compare);
            card.icon.gameObject.SetActive(!compare);
            if (compare)
            {
                card.preview.ShowItem((SharedItemData)item);
                card.preview.transform.localScale=Vector3.one*.86f;
            }
            var tagRect=card.tags.rectTransform;
            tagRect.anchoredPosition=new Vector2(compare?92:0,-80);
            tagRect.sizeDelta=new Vector2(compare?226:318,44);
            card.root.SetActive(item);
            if (!item)
            {
                card.icon.sprite=null;
                card.title.text=card.category.text=card.tags.text=card.description.text="";
                return;
            }
            card.title.text=item.displayName;
            card.tags.text=Tags(item);
            card.category.color=item is CommonSkillData ? cyan : gold;
            if (item is WeaponData w)
            {
                card.icon.sprite=w.icon;
                card.category.text="전용 무기   ·   잠김";
                card.description.text=$"공격력  {w.attackPower:g}     공격 간격  {w.attackInterval:g}초\n범위  {w.range:g}     각도  {w.angle:g}°\n\n{w.description}";
                var a=w.uniqueAbility;
                card.description.text+="\n\n고유 스킬 (우클릭)   "+(a ? a.displayName+"\n"+a.description+
                    (a.isCooldownDefined?$"\n재사용 대기시간  {a.cooldownSeconds:g}초":"\n재사용 대기시간  미정") : "미지정");
                return;
            }
            var data=(SharedItemData)item;
            card.icon.sprite=data.icon;
            if (data is CommonSkillData skill)
            {
                card.category.text=prefix+"공용 스킬 · "+ElementName(skill.CardElement);
                card.category.color=slots[0].style.Tint(skill.CardElement);
                string scaling=skill.attackCoefficient==0 ? "" : $" + 공격력 × {skill.attackCoefficient:g}";
                string basic=$"피해량  {skill.baseDamage:g}{scaling}\n재사용 대기시간  {skill.cooldownSeconds:g}초";
                string applied="효과 및 시너지 비활성";
                if (!stored)
                {
                    float damage=DamageCalculator.Preview(inventory.Damage(skill,null));
                    applied=$"현재 적용  {damage:0.##} 피해   ·   {inventory.Cooldown(skill):0.##}초";
                }
                card.description.text=basic+"\n"+applied+"\n\n"+skill.description+"\n\n발동 조건  자동 시전 · "+TargetName(skill.targeting)
                    +(skill.status?"\n특수 효과  "+skill.status.displayName:"");
            }
            else if (data is RelicData relicData)
            {
                card.category.text=prefix+ItemStyleData.NameOf(relicData.rarity)+" 유물";
                card.category.color=slots[0].style.Tint(relicData.rarity);
                string state=stored ? "효과 및 시너지 비활성" : relic==null ? "" : "효과 상태   "+State(relic);
                card.description.text=(state.Length>0?state+"\n\n":"")+data.description+"\n";
                // 효과가 여러 개여도 같은 발동 조건은 한 번만 적는다.
                foreach(var line in relicData.effects.Select(fx=>"\n발동 조건  "+TriggerName(fx)
                    +(fx.chance<1?$" · {fx.chance:P0}":"")+(fx.duration>0?$" · {fx.duration:g}초":"")
                    +(fx.cooldown>0?$" · 재사용 {fx.cooldown:g}초":"")).Distinct()) card.description.text+=line;
            }
        }

        public void Render(int selected,bool inspectWeapon,SharedItemData candidate,int moving,string notice)
        {
            var data=inventory.Slots;
            if (dragged!=null && (!owner.CanDrag || data[dragIndex]!=dragged)) StopDrag();
            occupancy.text=$"{data.EquippedUsed}  /  {SharedSlots.EquippedCapacity}";
            storedCount.text=$"{data.StoredUsed}  /  {SharedSlots.StorageCapacity}";
            weapon.Paint(gear.Equipped.icon,gear.Equipped.displayName,"전용 무기",gold,inspectWeapon);
            for (int i=0;i<slots.Length;i++)
                slots[i].ShowItem(data[i]?.Item,!inspectWeapon&&selected==i,!SharedSlots.IsEquipped(i));

            var entry=data[selected];
            bool details=inspectWeapon || entry!=null || candidate;
            detailHeader.SetActive(false);
            bool stored=!SharedSlots.IsEquipped(selected);
            Detail(equipped,inspectWeapon ? gear.Equipped : entry?.Item,entry?.Relic,stored?"보관   ·   ":"장착   ·   ",stored);
            Detail(incoming,candidate,null,"신규   ·   ");
            ShowPopup(candidate?incoming:equipped,details,inspectWeapon?weapon:selected>=0?slots[selected]:weapon,candidate);
            confirm.gameObject.SetActive(candidate);
            cancel.gameObject.SetActive(candidate || moving>=0);
            actionLabel.text=!candidate ? "이동 · 교환" : owner.Placing ? "획득 확정" : owner.Discarding ? "버리고 획득" : "교체 확정";
            confirm.interactable=!candidate || (owner.Placing ? entry==null : entry!=null);
            message.text=notice.Length>0 ? notice : owner.Placing ? "빈 장착 또는 보관 슬롯을 선택하세요." :
                !candidate ? "" : entry==null ? "대상 아이템을 선택하세요." :
                (owner.Discarding ? "버릴 아이템   ·   " : "교체 대상   ·   ")+entry.Item.displayName;
            debug.gameObject.SetActive(false);
            count=0;
            if (inventory.Synergies)
                foreach (var s in inventory.Synergies.Active) active[count++]=s;
            page=Mathf.Min(page,Pages-1);
            DrawSynergies();
        }

        int Pages => Mathf.Max(1,(count+synergies.Length-1)/synergies.Length);
        void ChangePage(int delta)
        {
            page=Mathf.Clamp(page+delta,0,Pages-1);
            pinned=-1;
            DrawSynergies();
        }

        void DrawSynergies()
        {
            int offset=page*synergies.Length;
            if (offset+pinned>=count) pinned=-1;
            synergyTitle.text=$"활성 시너지   {count}";
            pageLabel.text=Pages>1 ? $"{page+1} / {Pages}" : "";
            previous.gameObject.SetActive(page>0);
            next.gameObject.SetActive(page+1<Pages);
            for (int i=0;i<synergies.Length;i++)
            {
                var row=synergies[i];
                row.gameObject.SetActive(offset+i<count);
                if (offset+i>=count) continue;
                var s=active[offset+i];
                row.Paint(s.icon,s.displayName,$"{inventory.Synergies.Tags.Count(s.Key)}개   {inventory.Synergies.Current(s.Key).tier}단계",gold,i==pinned);
            }
            Describe(pinned);
        }

        void Describe(int index)
        {
            if (count==0) { effect.text="활성화된 시너지가 없습니다."; return; }
            int i=page*synergies.Length+Mathf.Max(0,index);
            if (i>=count) return;
            var data=active[i];
            string effects=SynergyDebugPanel.Describe(inventory.Synergies.Current(data.Key));
            effect.text=data.displayName+"\n"+effects.Replace("   ","\n");
        }
    }
}
