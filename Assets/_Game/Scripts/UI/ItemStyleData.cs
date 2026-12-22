using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    [CreateAssetMenu(menuName="Dark Fantasy/Item UI Style")]
    public sealed class ItemStyleData : ScriptableObject
    {
        [Header("유물 등급")]
        public Color common = new Color32(164,164,164,255);
        public Color special = new Color32(235,66,74,255);
        public Color rare = new Color32(73,143,234,255);
        public Color epic = new Color32(164,107,229,255);
        public Color legendary = new Color32(233,182,75,255);
        public bool legendaryGlow = true;
        [Range(0,1)] public float glowStrength = .35f;
        [Range(1,5)] public float relicBorder = 3;
        [Header("스킬 카드")]
        public Color nonElemental = new Color32(181,184,192,255);
        public Color fire = new Color32(239,98,69,255);
        public Color water = new Color32(56,127,223,255);
        public Color ice = new Color32(140,222,245,255);
        public Color lightning = new Color32(234,203,69,255);
        public Color wind = new Color32(98,213,183,255);
        public Color earth = new Color32(184,138,81,255);
        public Color nature = new Color32(100,185,67,255);
        public Color light = new Color32(255,240,176,255);
        public Color darkness = new Color32(156,89,212,255);
        [Range(1,4)] public float cardBorder = 2;
        [Tooltip("TagCounter 키 순서로 연결한 기존 시너지 아이콘")]
        public Sprite[] tagIcons = new Sprite[TagCounter.Kinds];

        public Color Tint(ElementTag element) => element switch
        {
            ElementTag.Fire => fire,
            ElementTag.Water => water,
            ElementTag.Ice => ice,
            ElementTag.Lightning => lightning,
            ElementTag.Wind => wind,
            ElementTag.Earth => earth,
            ElementTag.Nature => nature,
            ElementTag.Light => light,
            ElementTag.Darkness => darkness,
            _ => nonElemental
        };

        public Color Tint(RelicRarity grade) => grade switch
        {
            RelicRarity.Special => special, RelicRarity.Rare => rare,
            RelicRarity.Epic => epic, RelicRarity.Legendary => legendary, _ => common
        };
        public static string NameOf(RelicRarity grade) => grade switch
        {
            RelicRarity.Special => "스페셜", RelicRarity.Rare => "레어",
            RelicRarity.Epic => "에픽", RelicRarity.Legendary => "레전더리", _ => "노말"
        };
    }
}
