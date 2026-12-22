using UnityEngine;
namespace DarkFantasy.Data
{
    public enum HazardKind { Collapse, Lava, DeepWater, Ice, Crystal, Wind, Pillar, Spores, Blessing, Curse }
    [System.Serializable]
    public sealed class EnemyVariantData
    {
        public EnemyData original;
        public string title;
        public ElementTag element;
        public Sprite sprite;
        public RuntimeAnimatorController animator;
        public StatusEffectData status;
        public HazardKind[] immune;
        public float attack=1, defense=1, health=1;
        public EnemyData.Style style;
        public void ApplyToCopy(EnemyData copy)
        {
            copy.displayName=title;
            copy.style=style;
            if (sprite) copy.sprite=sprite;
            copy.variant=this;
            copy.attackTags=new TagSet{attackTags=original.attackTags.attackTags,elementTags=new[]{element}};
            copy.attackPower*=attack;
            copy.defense*=defense;
            copy.maxHealth*=health;
        }
    }
}
