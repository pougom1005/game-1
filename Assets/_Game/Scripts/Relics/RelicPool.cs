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
        public List<RelicData> Candidates(SharedSlots slots = null)
        {
            var options = new List<RelicData>();
            foreach (var item in relics)
                if (item && !string.IsNullOrWhiteSpace(item.id) && (slots == null || slots.CanAdd(item)))
                    options.Add(item);
            return options;
        }

        public RelicData Pick(SharedSlots slots = null)
        {
            var options = Candidates(slots);
            return options.Count == 0 ? null : options[Random.Range(0, options.Count)];
        }
    }
}
