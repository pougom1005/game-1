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
        [Tooltip("테스트 비용표 · 직업별 성장량은 ClassData에서 설정")] public LevelStep[] levels = new LevelStep[MaxLevel-1];
        public ClassGrowth[] classes;
        public ObjectiveData[] objectives=Array.Empty<ObjectiveData>();
        public PassData[] passes=Array.Empty<PassData>();
        [Header("완전 클리어 기본 보상")]
        [Min(1)] public int awakeningReward=50000;
        [Range(20000,30000)] public int trialReward = 25000;

        public ClassGrowth For(ClassData job) => Array.Find(classes,c=>c.job==job);

        void OnValidate()
        {
            if (classes == null || classes.Length == 0) return;
            long total = 0;
            foreach (var step in levels) total += step.cost;
            if (levels.Length!=29 || total!=100000) Debug.LogWarning("29회 성장 비용의 합계를 100,000으로 맞춰 주세요.",this);
        }
    }
}
