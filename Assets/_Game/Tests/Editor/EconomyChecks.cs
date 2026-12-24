using System;
using System.Linq;
using DarkFantasy.Data;
using UnityEditor;
using UnityEngine;

namespace DarkFantasy.Tests
{
    public static class EconomyChecks
    {
        [MenuItem("Tools/Dark Fantasy/Check Economy")]
        public static void Check() => Debug.Log(Run());

        static void Require(bool condition,string label)
        {
            if (!condition) throw new InvalidOperationException(label);
        }

        public static string Run()
        {
            var data=Resources.Load<RunEconomyData>("RunEconomy");
            Require(data && data.Valid && data.skills && data.relics && data.slotPrefab && data.chestSprite,"경제 설정");
            Require(Enumerable.Range(1,5).Select(data.Required).SequenceEqual(new long[]{100,120,144,173,207}),"필요 경험치");
            Require(Enumerable.Range(1,5).Select(i=>data.Scale(1000,i)).SequenceEqual(new[]{1000,1300,1690,2197,2856}),"층 배율");
            Require(data.Scale(5,2)==7 && data.maxRefreshes==3 && data.shop.refreshCost==100,"반올림 및 리롤 설정");
            var slots=new SharedSlots();
            var skill=data.skills.Registered.First();
            var relic=UnityEngine.Object.Instantiate(data.relics.Registered.First());
            try
            {
                Require(!SkillPool.Allowed(skill,skill.tags) && slots.CanOffer(skill,ItemSource.LevelUp) &&
                    !slots.CanOffer(skill,ItemSource.Chest) && !slots.CanOffer(relic,ItemSource.LevelUp),"획득 경로");
                var prices=new[]{100,300,500,700,1000};
                var grades=new[]{RelicRarity.Normal,RelicRarity.Rare,RelicRarity.Epic,RelicRarity.Legendary,RelicRarity.Special};
                for (int i=0;i<grades.Length;i++)
                {
                    relic.rarity=grades[i];
                    Require(data.Price(relic)==prices[i] && slots.CanOffer(relic,ItemSource.Shop)==(i<4) &&
                        slots.CanOffer(relic,ItemSource.Chest)==(i<4),"유물 가격 및 획득 제한");
                }
                Require(data.Price(skill)==200,"스킬 가격");
            }
            finally { UnityEngine.Object.DestroyImmediate(relic); }

            Require(data.impChance==5 && data.impStock==6 && data.impSprite && data.impCage,"임프 상인 설정");
            Require(Math.Abs(Enumerable.Range(0,100000).Count(i=>data.ImpAppears(i*7919))-5000)<400,"임프 상인 등장률");
            var specials=data.relics.Candidates(slots,ItemSource.ImpMerchant).Count(x=>x.rarity==RelicRarity.Special);
            Require(specials>0 && specials==data.relics.Registered.Count(x=>x.rarity==RelicRarity.Special),"임프 상인 판매 후보");

            // 실제 후보 부족에 따른 하위 등급 대체 전에 원래 추첨 분포를 검사한다.
            var rng=new System.Random(1107);
            var rules=new[]{data.combat,data.elite,data.miniBoss,data.boss};
            int[][] expected={new[]{50,30,15,5},new[]{15,40,30,15},new[]{0,45,30,25},new[]{0,25,40,35}};
            string report="PASS";
            for (int i=0;i<rules.Length;i++)
            {
                var rule=rules[i];
                Require(rule.refreshCost==new[]{50,100,300,500}[i],"상자 리롤 비용");
                int hits=0;
                int[] counts=new int[3], grades=new int[4];
                for (int j=0;j<100000;j++)
                {
                    if (rule.Appears(rng)) hits++;
                    counts[rule.DrawCount(rng)-i-1]++;
                    int index=rule.Roll(rng) switch
                    {
                        RelicRarity.Normal=>0, RelicRarity.Rare=>1, RelicRarity.Epic=>2,
                        RelicRarity.Legendary=>3, _=>throw new InvalidOperationException("스페셜 등장")
                    };
                    grades[index]++;
                }
                Require(i==0 ? Math.Abs(hits-30000)<600 : hits==100000,"상자 등장률");
                Require(counts.All(n=>Math.Abs(n-33333)<600),"상자 수량");
                for (int g=0;g<4;g++)
                    Require(expected[i][g]==0 ? grades[g]==0 : Math.Abs(grades[g]-expected[i][g]*1000)<600,"등급 확률");
                report+=$" | {hits} [{string.Join(",",grades)}]";
            }
            return report;
        }
    }
}
