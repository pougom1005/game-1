using System;
using System.Collections.Generic;
using DarkFantasy.Data;

namespace DarkFantasy
{
    public enum ItemSource { General, Shop, Event, Combat, Elite, MiniBoss, Boss, Chest, LevelUp, SkillMerchant, RelicExchange, ImpMerchant }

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

        readonly Entry[] entries = new Entry[EquipmentRules.TotalSlots];
        public const int EquippedCapacity = EquipmentRules.SharedSlotCount;
        public const int StorageCapacity = EquipmentRules.StorageCount;
        public static bool IsEquipped(int slot) => slot >= 0 && slot < EquippedCapacity;
        public int EquippedUsed
        {
            get
            {
                int used = 0;
                for (int i=0;i<EquippedCapacity;i++) if (entries[i]!=null) used++;
                return used;
            }
        }
        public int StoredUsed => Used - EquippedUsed;
        public int FirstEmpty(bool storage) => storage
            ? Array.IndexOf(entries,null,EquippedCapacity,StorageCapacity)
            : Array.IndexOf(entries,null,0,EquippedCapacity);
        // 자동 획득이 들어갈 칸. 장착 칸을 먼저 쓰고, 없으면 보관 칸, 모두 찼으면 -1이다.
        public int FirstEmpty()
        {
            int slot=FirstEmpty(false);
            return slot>=0 ? slot : FirstEmpty(true);
        }
        public IEnumerable<Entry> Equipped(SharedItemType? type=null) => Range(0,EquippedCapacity,type);
        public IEnumerable<Entry> Stored(SharedItemType? type=null) => Range(EquippedCapacity,Capacity,type);
        public int SkillCount(string id, bool equippedOnly=false)
        {
            int count = 0;
            foreach (var entry in equippedOnly ? Equipped() : Items())
                if (entry.Skill != null && entry.Item.id == id) count++;
            return count;
        }
        public int Used { get; private set; }
        public int Capacity => entries.Length;
        public int Free => Capacity - Used;
        public Entry this[int slot] => slot >= 0 && slot < Capacity ? entries[slot] : null;
        public event Action Changed;
        public event Action<SharedItemData, bool> TagsChanged;
        internal event Action<SharedItemData, SharedItemData> TagsReplaced;
        internal event Action<Entry, bool> EquipmentChanged;

        public IEnumerable<Entry> Items(SharedItemType? type = null) => Range(0,Capacity,type);

        IEnumerable<Entry> Range(int start,int end,SharedItemType? type)
        {
            for(int i=start;i<end;i++)
            {
                var entry = entries[i];
                if (entry != null && (!type.HasValue || entry.Item.ItemType == type)) yield return entry;
            }
        }

        public bool Contains(SharedItemType type, string id)
        {
            foreach (var entry in entries)
                if (entry != null && entry.Item.ItemType == type && entry.Item.id == id) return true;
            return false;
        }

        public bool CanAdd(ItemData item, ItemSource source=ItemSource.General) => Free > 0 && CanOffer(item,source);

        public bool CanReplace(int slot, SharedItemData item, ItemSource source=ItemSource.General) => this[slot] != null && CanOffer(item,source);

        // 빈 슬롯이 없어도 교체 후보는 제공한다. 실제 장착 직전에도 같은 검사를 거친다.
        public bool CanOffer(ItemData item, ItemSource source=ItemSource.General)
        {
            if (!item || item is not SharedItemData data ||
                string.IsNullOrWhiteSpace(data.id) || data.tags == null) return false;
            bool chest = source is ItemSource.Chest or ItemSource.Combat or ItemSource.Elite or ItemSource.MiniBoss or ItemSource.Boss;
            if (data is CommonSkillData skill)
                return !chest && source is not (ItemSource.RelicExchange or ItemSource.ImpMerchant) && skill.isCooldownDefined;
            if (source is ItemSource.LevelUp or ItemSource.SkillMerchant) return false;
            if (data is not RelicData relic) return false;
            if (relic.rarity == RelicRarity.Special &&
                source is not (ItemSource.Event or ItemSource.RelicExchange or ItemSource.ImpMerchant)) return false;
            return relic.effects != null &&
                !Array.Exists(relic.effects, e => e == null) && !Contains(SharedItemType.Relic, relic.id);
        }

        internal int Equip(ItemData item, SkillController owner, int index, ItemSource source)
        {
            if (index < 0 || index >= Capacity || entries[index]!=null || !CanAdd(item,source)) return -1;
            var entry = new Entry((SharedItemData)item, owner, index);
            entries[index] = entry;
            Used++;
            if (IsEquipped(index)) UpdateEquipment(null,entry);
            Changed?.Invoke();
            return index;
        }

        // 검증과 인스턴스 생성을 먼저 끝내고, 빈 슬롯을 거치지 않고 교체한다.
        internal bool Replace(int slot, SharedItemData item, SkillController owner, out SharedItemData previous, ItemSource source)
        {
            previous = null;
            if (!CanReplace(slot, item,source)) return false;
            var old = entries[slot];
            var next = new Entry(item, owner, slot);
            previous = old.Item;
            entries[slot] = next;
            old.MoveTo(-1);
            if (IsEquipped(slot)) UpdateEquipment(old,next);
            Changed?.Invoke();
            return true;
        }

        // 최종 배치를 확정한 뒤 태그 변경을 한 번만 알린다.
        void UpdateEquipment(Entry old, Entry next)
        {
            if (old != null)
            {
                old.Skill?.Deactivate();
                EquipmentChanged?.Invoke(old,false);
            }
            if (next != null)
            {
                next.Skill?.Activate();
                EquipmentChanged?.Invoke(next,true);
            }
            if (old != null && next != null) TagsReplaced?.Invoke(old.Item,next.Item);
            else TagsChanged?.Invoke((old ?? next).Item,next != null);
        }

        internal bool ExchangeSkills(SkillController owner,List<Entry> old,List<CommonSkillData> items)
        {
            if(old.Count!=items.Count) return false;
            var next=new Entry[old.Count];
            for(int i=0;i<old.Count;i++)
            {
                if(this[old[i].Slot]!=old[i] || old[i].Skill==null || !CanOffer(items[i],ItemSource.SkillMerchant)) return false;
                next[i]=new Entry(items[i],owner,old[i].Slot);
            }
            for(int i=0;i<old.Count;i++)
            {
                entries[next[i].Slot]=next[i];
                old[i].MoveTo(-1);
            }
            for(int i=0;i<old.Count;i++)
                if(IsEquipped(next[i].Slot)) UpdateEquipment(old[i],next[i]);
            Changed?.Invoke();
            return true;
        }

        internal bool Remove(int slot)
        {
            var entry = this[slot];
            if (entry == null) return false;
            entries[slot] = null;
            Used--;
            entry.MoveTo(-1);
            if (IsEquipped(slot)) UpdateEquipment(entry,null);
            Changed?.Invoke();
            return true;
        }

        // 빈 칸 이동과 두 항목 교환 모두 런타임 인스턴스 자체를 이동한다.
        public bool Move(int from, int to)
        {
            if (this[from] == null || to < 0 || to >= Capacity || from == to) return false;
            var a = entries[from];
            var b = entries[to];
            if (a.Slot != from || (b != null && b.Slot != to)) return false;
            (entries[from], entries[to]) = (entries[to], entries[from]);
            entries[from]?.MoveTo(from);
            entries[to].MoveTo(to);
            if (IsEquipped(from) != IsEquipped(to))
            {
                if (IsEquipped(from)) UpdateEquipment(a,b);
                else UpdateEquipment(b,a);
            }
            System.Diagnostics.Debug.Assert(entries[from] == b && entries[to] == a && a.Slot == to &&
                (b == null || b.Slot == from));
            Changed?.Invoke();
            return true;
        }
    }
}
