using System;
using UnityEngine;
using Random = System.Random;

namespace DarkFantasy.Data
{
    public enum RegionTheme { MixedAbyss, PhysicalDefense, MagicElement }

    [Serializable] public sealed class RegionBias
    {
        public RegionTheme region;
        public TagSet tags=new();
        [Min(.001f)] public float weight=1;
    }

    [Serializable] public sealed class OfferRules
    {
        [Range(0,100)] public int chance;
        [Range(1,6)] public int minimum, maximum;
        [Min(0)] public int refreshCost;
        [Range(0,100)] public int normal, rare, epic, legendary;

        public OfferRules(int chance,int min,int max,int cost,int normal,int rare,int epic,int legendary)
        {
            this.chance=chance;
            minimum=min;
            maximum=max;
            refreshCost=cost;
            this.normal=normal;
            this.rare=rare;
            this.epic=epic;
            this.legendary=legendary;
        }

        public bool Valid => minimum>0 && minimum<=maximum && maximum<=6 && refreshCost>=0 &&
            normal>=0 && rare>=0 && epic>=0 && legendary>=0 && normal+rare+epic+legendary==100;
        public int DrawCount(Random rng) => rng.Next(minimum,maximum+1);
        public bool Appears(Random rng) => rng.Next(100)<chance;
        public RelicRarity Roll(Random rng)
        {
            int roll=rng.Next(100);
            if (roll<normal) return RelicRarity.Normal;
            if (roll<normal+rare) return RelicRarity.Rare;
            return roll<normal+rare+epic ? RelicRarity.Epic : RelicRarity.Legendary;
        }
    }

    [CreateAssetMenu(menuName="Dark Fantasy/Run Economy")]
    public sealed class RunEconomyData : ScriptableObject
    {
        public SkillPool skills;
        public RelicPool relics;
        public BagCell slotPrefab;
        public Sprite chestSprite;
        [Tooltip("방 등급별 상자 외형. 비워 두면 기본 상자를 쓴다. 보상 수량과 확률에는 영향이 없다.")]
        public Sprite eliteChest, miniBossChest, bossChest;
        public Sprite ChestSprite(RoomType type)
        {
            var sprite=type switch { RoomType.Elite=>eliteChest, RoomType.MiniBoss=>miniBossChest, RoomType.Boss=>bossChest, _=>chestSprite };
            return sprite?sprite:chestSprite;
        }
        [Header("임프 상인 구출 · 엘리트 방 클리어")]
        [Tooltip("엘리트 방을 클리어했을 때 갇힌 임프 상인이 나타날 확률(%)"),Range(0,100)] public int impChance=5;
        [Tooltip("임프 상인이 파는 스페셜 유물의 최대 수. 등록된 유물이 모자라거나 이미 가졌으면 그만큼 줄어든다."),Range(1,6)] public int impStock=6;
        public Sprite impSprite, impCage;
        public bool ImpAppears(int seed)=>new Random(seed^0x2F6E2B1).Next(100)<impChance;
        [Header("성장과 가격")]
        [Min(0)] public double floorGrowth=.30;
        [Min(1)] public int firstLevel=100;
        [Min(0)] public double levelGrowth=.20;
        public OfferRules combat=new(30,1,3,50,50,30,15,5);
        public OfferRules elite=new(100,2,4,100,15,40,30,15);
        public OfferRules miniBoss=new(100,3,5,300,0,45,30,25);
        public OfferRules boss=new(100,4,6,500,0,25,40,35);
        public OfferRules shop=new(100,3,3,100,50,30,15,5);
        [Min(0)] public int maxRefreshes=3;
        [Min(0)] public int skillPrice=200, normalPrice=100, rarePrice=300, epicPrice=500, legendaryPrice=700, specialPrice=1000;
        public RegionBias[] regions={
            new(){region=RegionTheme.PhysicalDefense},new(){region=RegionTheme.MagicElement},new(){region=RegionTheme.MixedAbyss}
        };

        public OfferRules Chest(RoomType type) => type switch
        {
            RoomType.Combat=>combat, RoomType.Elite=>elite, RoomType.MiniBoss=>miniBoss, RoomType.Boss=>boss, _=>null
        };
        public int Price(SharedItemData item) => item is RelicData relic ? relic.rarity switch
        {
            RelicRarity.Rare=>rarePrice, RelicRarity.Epic=>epicPrice, RelicRarity.Legendary=>legendaryPrice,
            RelicRarity.Special=>specialPrice, _=>normalPrice
        } : skillPrice;

        // 중간 배율을 반올림하지 않는다. 골드 6.5 등은 가장 가까운 큰 정수로 처리한다.
        public int Scale(int amount,int floor) => (int)Math.Min(int.MaxValue,
            Math.Round(amount*Math.Pow(1+floorGrowth,floor-1),MidpointRounding.AwayFromZero));
        public long Required(int level)
        {
            double value=firstLevel*Math.Pow(1+levelGrowth,level-1);
            return value>=long.MaxValue ? long.MaxValue : Math.Max(1,(long)Math.Round(value,MidpointRounding.AwayFromZero));
        }

        public float Weight(RegionTheme region,RelicData relic)
        {
            int mask=TagCounter.Mask(relic.tags);
            foreach (var bias in regions)
                if (bias.region==region && (mask & TagCounter.Mask(bias.tags))!=0) return Mathf.Max(.001f,bias.weight);
            return 1;
        }

        public bool Valid => skills && relics && slotPrefab && chestSprite &&
            combat.Valid && elite.Valid && miniBoss.Valid && boss.Valid && shop.Valid;
        void OnValidate()
        {
            if (!combat.Valid || !elite.Valid || !miniBoss.Valid || !boss.Valid || !shop.Valid)
                Debug.LogError("상자·상점의 수량 범위와 등급 확률 합계 100%를 확인하세요.",this);
        }
    }
}
