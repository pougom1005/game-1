using UnityEngine;
using System.Collections.Generic;
using DarkFantasy.Data;

namespace DarkFantasy
{
    [CreateAssetMenu(menuName = "Dark Fantasy/Relic Pool")]
    public sealed class RelicPool : ScriptableObject
    {
        [SerializeField] RelicData[] relics = System.Array.Empty<RelicData>();
        public IReadOnlyList<RelicData> Registered => relics;

        // 직업의 스킬 제한은 유물에 적용하지 않는다.
        public List<RelicData> Candidates(SharedSlots slots, ItemSource source=ItemSource.General)
        {
            var options = new List<RelicData>();
            if (slots == null) return options;
            var seen = new HashSet<string>();
            foreach (var item in relics)
                if (slots.CanOffer(item,source) && seen.Add(item.id))
                    options.Add(item);
            return options;
        }

        public RelicData Pick(SharedSlots slots, ItemSource source=ItemSource.General)
        {
            var options = Candidates(slots,source);
            return options.Count == 0 ? null : options[Random.Range(0, options.Count)];
        }
    }
}
