using System;
using UnityEngine;

namespace Labyrinth.Synergy
{
    public enum Tag { Fire, Bleed, MultiHit, Dash, Guard, Wild }
    public enum TierMode { HighestOnly, Cumulative }
    public enum EffectKind { BonusDamage, BleedDamage, ExtraHits, DashShots, Shields }

    [Serializable]
    public struct TierEffect
    {
        public EffectKind kind;
        [Min(0)] public int amount;
    }

    [Serializable]
    public sealed class SynergyDefinition
    {
        public Tag tag;
        public int[] thresholds = { 2, 4, 6 };
        public TierEffect[] effectsPerTier = new TierEffect[3];

        public void Validate()
        {
            if(tag==Tag.Wild || thresholds==null || thresholds.Length==0 ||
               effectsPerTier==null || thresholds.Length!=effectsPerTier.Length)
                throw new ArgumentException($"Invalid synergy definition for {tag}");
            int previous=0;
            foreach(int threshold in thresholds)
            {
                if(threshold<=previous || threshold>SynergyResolver.SlotCount)
                    throw new ArgumentException($"Invalid threshold for {tag}: {threshold}");
                previous=threshold;
            }
        }
    }

    [Serializable]
    public sealed class ItemTags
    {
        public string itemName;
        public Tag[] tags=Array.Empty<Tag>();
    }

    [CreateAssetMenu(menuName="Labyrinth/Synergy catalog")]
    public sealed class SynergyCatalog : ScriptableObject
    {
        public TierMode mode=TierMode.HighestOnly;
        public SynergyDefinition[] definitions;
        [Tooltip("Array index is the persistent item ID. Append new entries without reordering.")]
        public ItemTags[] items;
    }
}
