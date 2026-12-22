using System;
using System.Collections.Generic;

namespace Labyrinth.Synergy
{
    public readonly struct TierProgress
    {
        public int Current { get; }
        public int ActiveTier { get; }
        public int? NextTarget { get; }
        public bool IsMax => !NextTarget.HasValue;
        public bool IsClose => NextTarget==Current+1;
        public string Display => IsMax ? $"{Current} MAX" : $"{Current}/{NextTarget}";

        public TierProgress(int count,int tier,int? next)
        {
            Current=count;
            ActiveTier=tier;
            NextTarget=next;
        }
    }

    public sealed class SynergyResult
    {
        internal readonly Dictionary<Tag,int> counts=new();
        internal readonly Dictionary<Tag,TierProgress> progress=new();
        internal readonly Dictionary<EffectKind,int> effects=new();
        public IReadOnlyDictionary<Tag,int> TagCounts => counts;
        public IReadOnlyDictionary<Tag,TierProgress> Progress => progress;
        public int ActiveTier(Tag tag) => progress[tag].ActiveTier;
        public int Bonus(EffectKind kind) => effects.TryGetValue(kind,out int amount) ? amount : 0;
    }

    public static class SynergyResolver
    {
        public const int SlotCount=12;

        // Empty slots use -1. Never deduplicate by item ID across different slots.
        public static SynergyResult Resolve(IReadOnlyList<int> slots, SynergyCatalog catalog,
                                            TierMode? modeOverride=null)
        {
            if(slots==null || slots.Count!=SlotCount)
                throw new ArgumentException("Expected exactly 12 equipment slots.",nameof(slots));
            if(!catalog || catalog.definitions==null || catalog.items==null)
                throw new ArgumentException("Missing synergy data.",nameof(catalog));

            var result=new SynergyResult();
            Dictionary<Tag,int> tagCounts=result.counts;
            foreach(var definition in catalog.definitions)
            {
                definition.Validate();
                if(!tagCounts.TryAdd(definition.tag,0))
                    throw new ArgumentException($"Duplicate definition for {definition.tag}");
            }
            var seen=new HashSet<Tag>();
            foreach(int id in slots)
            {
                if(id==-1) continue;
                if(id<0 || id>=catalog.items.Length)
                    throw new ArgumentOutOfRangeException(nameof(slots),id,"Unknown item ID.");
                seen.Clear();
                foreach(var tag in catalog.items[id].tags) seen.Add(tag);
                bool wild=seen.Contains(Tag.Wild);
                foreach(var definition in catalog.definitions)
                    if(wild || seen.Contains(definition.tag)) tagCounts[definition.tag]++;
            }

            var mode=modeOverride ?? catalog.mode;
            foreach(var definition in catalog.definitions)
            {
                int count=tagCounts[definition.tag];
                int tier=0;
                var limits=definition.thresholds;
                while(tier<limits.Length && count>=limits[tier]) tier++;
                int? next=tier<limits.Length ? limits[tier] : (int?)null;
                result.progress[definition.tag]=new TierProgress(count,tier,next);
                if(tier==0) continue;
                int start=mode==TierMode.Cumulative ? 0 : tier-1;
                for(int i=start;i<tier;i++)
                {
                    var effect=definition.effectsPerTier[i];
                    result.effects[effect.kind]=result.Bonus(effect.kind)+effect.amount;
                }
            }
            return result;
        }
    }
}
