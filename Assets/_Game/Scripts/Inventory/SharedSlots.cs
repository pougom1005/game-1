using System;
using System.Collections.Generic;
using DarkFantasy.Data;

namespace DarkFantasy
{
    public sealed class SharedSlots
    {
        public sealed class Entry
        {
            public readonly SharedItemData Item;
            public readonly SkillInstance Skill;
            public readonly RelicInstance Relic;
            public int Slot { get; private set; }

            internal Entry(SharedItemData item, SkillController owner, int slot)
            {
                Item = item;
                if (item is CommonSkillData skill) Skill = new SkillInstance(skill, owner, slot);
                if (item is RelicData relic) Relic = new RelicInstance(relic, owner.Stats);
                MoveTo(slot);
            }

            internal void MoveTo(int slot)
            {
                Slot = slot;
                if (Skill != null) Skill.Slot = slot;
                if (Relic != null) Relic.Slot = slot;
            }
        }

        readonly Entry[] entries = new Entry[EquipmentRules.SharedSlotCount];
        public int Used { get; private set; }
        public int Capacity => entries.Length;
        public int Free => Capacity - Used;
        public bool AllowDuplicates { get; set; }
        public Entry this[int slot] => slot >= 0 && slot < Capacity ? entries[slot] : null;
        public event Action Changed;
        public event Action<SharedItemData, bool> TagsChanged;
        internal event Action<SharedItemData, SharedItemData> TagsReplaced;
        internal event Action<Entry, bool> EquipmentChanged;

        public IEnumerable<Entry> Items(SharedItemType? type = null)
        {
            foreach (var entry in entries)
                if (entry != null && (!type.HasValue || entry.Item.ItemType == type)) yield return entry;
        }

        public bool CanAdd(ItemData item) => Free > 0 && Valid(item);

        public bool CanReplace(int slot, SharedItemData item) => this[slot] != null &&
            item && this[slot].Item.id != item.id && Valid(item);

        bool Valid(ItemData item)
        {
            if (!item || item is not SharedItemData data ||
                string.IsNullOrWhiteSpace(data.id) || data.tags == null) return false;
            if (data is CommonSkillData skill && !skill.isCooldownDefined) return false;
            if (data is RelicData relic && (relic.effects == null || Array.Exists(relic.effects, e => e == null))) return false;
            if (data is not CommonSkillData && data is not RelicData) return false;
            if (!AllowDuplicates)
                foreach (var entry in entries)
                    if (entry != null && entry.Item.id == data.id) return false;
            return true;
        }

        internal int Equip(ItemData item, SkillController owner)
        {
            if (!CanAdd(item)) return -1;
            int index = Array.IndexOf(entries, null);
            var entry = new Entry((SharedItemData)item, owner, index);
            entries[index] = entry;
            Used++;
            EquipmentChanged?.Invoke(entry, true);
            TagsChanged?.Invoke(entry.Item, true);
            Changed?.Invoke();
            return index;
        }

        // 검증과 인스턴스 생성을 먼저 끝내고, 빈 슬롯을 거치지 않고 교체한다.
        internal bool Replace(int slot, SharedItemData item, SkillController owner, out SharedItemData previous)
        {
            previous = null;
            if (!CanReplace(slot, item)) return false;
            var old = entries[slot];
            var next = new Entry(item, owner, slot);
            previous = old.Item;
            entries[slot] = next;
            Detach(old);
            EquipmentChanged?.Invoke(next, true);
            TagsReplaced?.Invoke(previous, item);
            Changed?.Invoke();
            return true;
        }

        void Detach(Entry entry)
        {
            entry.MoveTo(-1);
            entry.Skill?.Deactivate();
            EquipmentChanged?.Invoke(entry, false);
        }

        internal bool Remove(int slot)
        {
            var entry = this[slot];
            if (entry == null) return false;
            entries[slot] = null;
            Used--;
            Detach(entry);
            TagsChanged?.Invoke(entry.Item, false);
            Changed?.Invoke();
            return true;
        }

        // 빈 칸 이동과 두 항목 교환 모두 런타임 인스턴스 자체를 이동한다.
        public bool Move(int from, int to)
        {
            if (this[from] == null || to < 0 || to >= Capacity || from == to) return false;
            (entries[from], entries[to]) = (entries[to], entries[from]);
            entries[from]?.MoveTo(from);
            entries[to].MoveTo(to);
            Changed?.Invoke();
            return true;
        }
    }
}
