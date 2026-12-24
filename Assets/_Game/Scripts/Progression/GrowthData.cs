using System;
using UnityEngine;

namespace DarkFantasy.Data
{
    [Serializable] public struct LevelStep
    {
        [Min(1)] public int cost;
        [HideInInspector] public float health, attack, defense;
    }

    [Serializable] public struct PassiveRank
    {
        [Min(1)] public int cost;
        public float totalBonus;
    }

    [Serializable] public sealed class ClassPassive
    {
        public string id, title, description;
        public StatKind stat;
        public ModifierMode mode;
        public PassiveRank[] ranks;
    }

    [Serializable] public sealed class ClassGrowth
    {
        public ClassData job;
        public ClassPassive[] passives;
    }

    [CreateAssetMenu(menuName="Dark Fantasy/Growth")]
    public sealed class GrowthData : ScriptableObject
    {
        public const int MaxLevel = 30;
        [Tooltip("구간 총액에 맞춘 임시 배분 · 직업별 성장량은 ClassData에서 설정")] public LevelStep[] levels = new LevelStep[MaxLevel-1];
        public bool provisionalCosts=true;
        public ClassGrowth[] classes;
        public ObjectiveData[] objectives=Array.Empty<ObjectiveData>();
        public PassData[] passes=Array.Empty<PassData>();
        [Tooltip("마을에서 고를 수 있는 펫. 새 펫은 여기에 등록한다")] public PetData[] pets=Array.Empty<PetData>();
        [Header("길드 · 일일, 주간, 월간 순서")]
        public GuildTable[] guild={
            new(new[]{1,50,3,3,1},new[]{1000,5000,2000,10000,50}),
            new(new[]{5,250,15,15,5},new[]{5000,25000,10000,50000,250}),
            new(new[]{20,1000,60,60,20},new[]{20000,100000,40000,200000,1000})
        };

        [Header("모의 구매 상품 원화 가격 · 다이아 5원당 1개, 월석 10원당 1개")]
        public int[] diamondPrices={1000,3000,5000,10000,20000,50000};
        public int[] moonPrices={1000,3000,5000,10000,20000};

        public ClassGrowth For(ClassData job) => Array.Find(classes,c=>c.job==job);

        void OnValidate()
        {
            if (classes == null || classes.Length == 0) return;
            int[] targets={2000,5000,10000,18000,25000,40000};
            if(levels.Length!=29) {Debug.LogWarning("성장 비용 29개가 필요합니다.",this);return;}
            int index=0;
            for(int i=0;i<targets.Length;i++)
            {
                long sum=0;
                while(index<(i+1)*5-1) sum+=levels[index++].cost;
                if(sum!=targets[i]) Debug.LogWarning($"{(i+1)*5}레벨 구간 비용 합계를 확인해 주세요.",this);
            }
        }
    }
}
