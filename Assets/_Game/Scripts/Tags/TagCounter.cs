using System;
using System.Collections.Generic;
using DarkFantasy.Data;

namespace DarkFantasy
{
    public sealed class TagCounter
    {
        // 기존 두 열거형을 서로 겹치지 않는 비트 위치로 변환한다.
        public const int AttackKinds = 4, Kinds = 14;
        public static int Key(AttackTag tag) => (int)tag;
        public static int Key(ElementTag tag) => AttackKinds + (int)tag;
        readonly List<ItemData>[] sources = new List<ItemData>[Kinds];
        // 유물이 태그와 별개로 올려 주는 단계
        readonly int[] raised = new int[Kinds];
        readonly Dictionary<string, (CommonSkillData source, int count)> skills = new();
        public event Action<int> Changed;

        public TagCounter()
        {
            for (int i = 0; i < Kinds; i++) sources[i] = new List<ItemData>(EquipmentRules.SharedSlotCount + 1);
        }

        public int Count(AttackTag tag) => Count(Key(tag));
        public int Count(ElementTag tag) => Count(Key(tag));
        public int Count(int key) => sources[key].Count;
        public int Raised(int key) => raised[key];
        public IReadOnlyList<ItemData> Contributors(int key) => sources[key];
        public int[] Counts()
        {
            var counts = new int[Kinds];
            for (int i = 0; i < Kinds; i++) counts[i] = Count(i);
            return counts;
        }

        public static int Mask(TagSet tags)
        {
            if (tags == null) return 0;
            int bits = 0;
            foreach (var tag in tags.attackTags) bits |= 1 << Key(tag);
            foreach (var tag in tags.elementTags) bits |= 1 << Key(tag);
            return bits;
        }

        internal void Change(ItemData item, bool added)
        {
            int changed = Apply(item, added);
            if (changed != 0) Changed?.Invoke(changed);
        }

        // 공통 태그가 교체 도중 일시적으로 비활성화되지 않도록 최종 상태만 알린다.
        internal void Replace(SharedItemData previous, SharedItemData next)
        {
            int changed = Apply(previous, false) | Apply(next, true);
            if (changed != 0) Changed?.Invoke(changed);
        }

        int Apply(ItemData item, bool added)
        {
            // 실행 인스턴스 수와 태그 기여도를 분리한다. 같은 ID의 다른 에셋 참조도 처리한다.
            if (item is CommonSkillData skill)
            {
                skills.TryGetValue(skill.id, out var held);
                int count = held.count + (added ? 1 : -1);
                if (count < 0) return 0;
                if (count == 0)
                {
                    skills.Remove(skill.id);
                    item = held.source;
                }
                else
                {
                    skills[skill.id] = (held.source ?? skill, count);
                    if (held.count > 0) return 0;
                }
            }
            int bits = Mask(item.tags);
            for (int i = 0; i < Kinds; i++)
            {
                if ((bits & (1 << i)) == 0) continue;
                if (added) sources[i].Add(item);
                else sources[i].Remove(item);
            }
            if (item is RelicData relic)
            {
                foreach (var bonus in relic.synergyTiers)
                {
                    if (!bonus.synergy) continue;
                    raised[bonus.synergy.Key] += added ? bonus.tiers : -bonus.tiers;
                    bits |= 1 << bonus.synergy.Key;
                }
                if (relic.allSynergyTiers > 0)
                {
                    for (int i = 0; i < Kinds; i++) raised[i] += added ? relic.allSynergyTiers : -relic.allSynergyTiers;
                    bits = (1 << Kinds) - 1;
                }
            }
            return bits;
        }

        internal void Recount(IEnumerable<ItemData> items)
        {
            skills.Clear();
            Array.Clear(raised, 0, Kinds);
            foreach (var list in sources) list.Clear();
            if (items != null) foreach (var item in items) Apply(item, true);
            Changed?.Invoke((1 << Kinds) - 1);
        }
    }
}
