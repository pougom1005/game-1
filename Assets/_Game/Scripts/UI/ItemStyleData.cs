using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    [CreateAssetMenu(menuName="Dark Fantasy/Item UI Style")]
    public sealed class ItemStyleData : ScriptableObject
    {
        [Header("유물 등급")]
        public Color common = new Color32(164,164,164,255);
        public Color uncommon = new Color32(84,182,109,255);
        public Color rare = new Color32(73,143,234,255);
        public Color epic = new Color32(164,107,229,255);
        public Color legendary = new Color32(233,182,75,255);
        public bool legendaryGlow = true;
        [Range(0,1)] public float glowStrength = .35f;
        [Range(1,5)] public float relicBorder = 3;
        [Header("스킬 카드")]
        public Color cardEdge = new Color32(155,122,74,255);
        public Color corner = new Color32(234,197,128,255);
        [Range(1,4)] public float cardBorder = 2;
        [Tooltip("TagCounter 키 순서로 연결한 기존 시너지 아이콘")]
        public Sprite[] tagIcons = new Sprite[TagCounter.Kinds];

        public Color Tint(RelicRarity grade) => grade switch
        {
            RelicRarity.Uncommon => uncommon, RelicRarity.Rare => rare,
            RelicRarity.Epic => epic, RelicRarity.Legendary => legendary, _ => common
        };
        public static string NameOf(RelicRarity grade) => grade switch
        {
            RelicRarity.Uncommon => "고급", RelicRarity.Rare => "희귀",
            RelicRarity.Epic => "영웅", RelicRarity.Legendary => "전설", _ => "일반"
        };
    }
}
