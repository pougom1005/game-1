using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using DarkFantasy.Data;

namespace DarkFantasy
{
    // 전용 시험 아이템은 후보 풀에 넣지 않고 이 씬에서만 고유 ID로 복제한다.
    public sealed class SynergyDebugPanel : MonoBehaviour
    {
        [SerializeField] RelicData[] samples;
        [SerializeField] ElementDebugPanel elements;
        readonly List<RelicData> copies = new();
        readonly string[] rows = new string[TagCounter.Kinds];
        readonly Sprite[] icons = new Sprite[TagCounter.Kinds];
        const int PageSize = 4;
        int count, page;
        InventoryDebugPanel panel;
        readonly string[] labels = {
            "공격력","치명타","스킬 피해","크기","방어 관통","근접 피해","투사체","원거리 피해",
            "기본 공격","화상 상한","화상 피해","수압 획득","수압 피해","빙결 시간","빙결 피해",
            "연쇄/스택","감전 피해","원소 피해","확산 반경","붕괴 감소율","중독 간격 감소","중독 피해","주는 피해","저주 증가율"
        };
        SkillController inventory;
        SynergyController synergy;
        int selected;
        string title, testHint;

        void Start()
        {
            panel = GetComponent<InventoryDebugPanel>();
            inventory = GetComponent<SkillController>();
            synergy = GetComponent<SynergyController>();
            if (elements) elements.HidePanel = true;
            synergy.Changed += Refresh;
            Refresh();
        }

        void OnDestroy()
        {
            if (synergy) synergy.Changed -= Refresh;
            if (elements) elements.HidePanel = false;
            foreach (var copy in copies) if (copy) Destroy(copy);
        }

        public bool AddSample(int key)
        {
            if (inventory.Slots.Free == 0) return false;
            var copy = Instantiate(samples[key]);
            copy.id += "_" + copies.Count;
            copy.displayName += (copies.Count + 1).ToString();
            if (inventory.Equip(copy) < 0) { Destroy(copy); return false; }
            copies.Add(copy);
            return true;
        }

        void RemoveSample()
        {
            foreach (var e in inventory.Slots.Items(SharedItemType.Relic))
            {
                if (!copies.Contains((RelicData)e.Item) || (TagCounter.Mask(e.Item.tags) & (1 << selected)) == 0) continue;
                inventory.Unequip(e.Slot);
                return;
            }
        }

        void Update()
        {
            var k = Keyboard.current;
            if (k == null || (panel && panel.Hidden)) return;
            if (elements && k.vKey.wasPressedThisFrame) elements.HidePanel = !elements.HidePanel;
            if (k.bKey.wasPressedThisFrame && count > PageSize)
            {
                page = (page + 1) % Pages;
                Refresh();
            }
            if (panel && panel.Comparing) return;
            if (k.commaKey.wasPressedThisFrame || k.periodKey.wasPressedThisFrame)
            {
                selected = (selected + (k.commaKey.wasPressedThisFrame ? 13 : 1)) % TagCounter.Kinds;
                Refresh();
            }
            if (k.jKey.wasPressedThisFrame) AddSample(selected);
            if (k.kKey.wasPressedThisFrame) RemoveSample();
            if (k.yKey.wasPressedThisFrame)
                while (synergy.Tags.Count(selected) < 6 && AddSample(selected)) { }
        }

        string Describe(SynergyTierData tier)
        {
            if (tier == null) return "—";
            var builder = new StringBuilder();
            foreach (var e in tier.effects)
            {
                if (builder.Length > 0) builder.Append("   ");
                string amount = e.unit == EffectUnit.Count ? $"+{e.value:0}" :
                    $"+{e.value*100:0.#}%" + (e.unit == EffectUnit.Points ? "p" : "");
                builder.Append(labels[(int)e.effect]).Append(' ').Append(amount);
            }
            return builder.ToString();
        }

        int Pages => Mathf.Max(1, (count + PageSize - 1) / PageSize);

        // 14개 태그의 내부 집계와 인벤토리에 보이는 활성 목록을 분리한다.
        void Refresh()
        {
            count = 0;
            foreach (var data in synergy.Active)
            {
                var tier = synergy.Current(data.Key);
                icons[count] = data.icon;
                rows[count++] = $"{data.displayName}  {synergy.Tags.Count(data.Key)}개  ·  {tier.tier}단계     {Describe(tier)}";
            }
            page = Mathf.Min(page, Pages - 1);
            title = $"활성 시너지   {count}" + (Pages > 1 ? $"      {page+1}/{Pages}   B 다음 페이지" : "");
            testHint = $"시험 유물  , . 선택  [{samples[selected].displayName.TrimEnd('·')}]    J 추가   K 제거   Y 채우기";
        }

        // 인벤토리 패널 안에서만 그린다. 비활성 항목은 행을 차지하지 않는다.
        internal void DrawInventory(InventoryDebugPanel view, float offset)
        {
            view.Label(16,421+offset,510,title,Color.white,29,true);
            for (int i=page*PageSize; i<Mathf.Min(count,(page+1)*PageSize); i++)
            {
                float y=454+offset+29*(i%PageSize);
                if (icons[i]) GUI.DrawTexture(new Rect(16,y,24,24),icons[i].texture,ScaleMode.ScaleToFit);
                view.Label(48,y,483,rows[i],new Color(.53f,.93f,.87f));
            }
            if (count == 0) view.Label(16,462+offset,500,"같은 태그를 2개 모으면 활성화됩니다.",Color.gray);
            if (!view.Comparing) view.Label(16,572,515,testHint,Color.white);
        }
    }
}
