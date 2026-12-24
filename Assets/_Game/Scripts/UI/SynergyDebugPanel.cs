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
        int selected;
        InventoryDebugPanel panel;
        static string Label(SynergyEffect effect) => effect switch
        {
            SynergyEffect.Attack => "공격력", SynergyEffect.Critical => "치명타", SynergyEffect.SkillDamage => "스킬 피해",
            SynergyEffect.SkillSize => "크기", SynergyEffect.Penetration => "방어 관통", SynergyEffect.MeleeDamage => "근접 피해",
            SynergyEffect.ExtraShots => "투사체", SynergyEffect.RangedDamage => "원거리 피해", SynergyEffect.BasicDamage => "기본 공격",
            SynergyEffect.FreezeDuration => "빙결 시간", SynergyEffect.ChainTargets => "연쇄 대상", SynergyEffect.ElementDamage => "원소 피해",
            SynergyEffect.SpreadRadius => "확산 반경", SynergyEffect.CollapseRate => "붕괴 감소율", SynergyEffect.PoisonSpeed => "중독 간격 감소",
            SynergyEffect.Outgoing => "주는 피해", SynergyEffect.CurseRate => "저주 증가율", _ => effect.ToString()
        };
        SkillController inventory;
        SynergyController synergy;
        internal string Hint => $"시험 태그  , . 선택  [{samples[selected].displayName.TrimEnd('·')}]    J 추가   K 제거   Y 채우기";

        void Start()
        {
            panel = GetComponent<InventoryDebugPanel>();
            inventory = GetComponent<SkillController>();
            synergy = GetComponent<SynergyController>();
            if (elements) elements.HidePanel = true;

        }

        void OnDestroy()
        {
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
            if (k == null || !panel || !panel.DebugControls) return;
            if (elements && k.f11Key.wasPressedThisFrame) elements.HidePanel = !elements.HidePanel;
            if (panel.Hidden || panel.Comparing) return;
            if (k.commaKey.wasPressedThisFrame || k.periodKey.wasPressedThisFrame)
            {
                selected = (selected + (k.commaKey.wasPressedThisFrame ? 13 : 1)) % TagCounter.Kinds;
                panel.Refresh();
            }
            if (k.jKey.wasPressedThisFrame) AddSample(selected);
            if (k.kKey.wasPressedThisFrame) RemoveSample();
            if (k.yKey.wasPressedThisFrame)
                while (synergy.Next(selected) != null && AddSample(selected)) { }
        }

        internal static string Describe(SynergyData data, SynergyTierData tier)
        {
            if (tier == null) return "—";
            var builder = new StringBuilder();
            var status = data.elemental && ElementEffectResolver.Catalog ? ElementEffectResolver.Catalog.Find(data.element) : null;
            if (status && status.sharedCap)
                builder.Append(status.displayName).Append(" 최대 ").Append(CombatRulesData.Load().StackCap(tier.tier)).Append("중첩");
            foreach (var e in tier.effects)
            {
                // 저주와 붕괴는 상태이상의 기본값에 더해지므로 실제로 적용되는 합계를 적는다.
                bool total = status && (e.effect is SynergyEffect.CurseRate or SynergyEffect.CollapseRate);
                float value = total ? e.value + status.amount : e.value;
                if (value == 0) continue;
                if (builder.Length > 0) builder.Append("   ");
                string amount = total ? $"{value*100:0.#}%" : e.unit == EffectUnit.Count ? $"+{value:0}" :
                    $"+{value*100:0.#}%" + (e.unit == EffectUnit.Points ? "p" : "");
                builder.Append(Label(e.effect)).Append(' ').Append(amount);
            }
            return builder.Length > 0 ? builder.ToString() : "기본 효과";
        }

    }
}
