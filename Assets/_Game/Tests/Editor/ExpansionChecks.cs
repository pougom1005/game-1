using UnityEditor;
using UnityEngine;
using DarkFantasy.Data;
using System.Linq;
using System.IO;
using System.Collections.Generic;
namespace DarkFantasy.Tests
{
    public static class ExpansionChecks
    {
        [MenuItem("Tools/Dark Fantasy/Check Expansion")]
        public static void Check()=>Debug.Log(Run());
        static void Require(bool value,string label)
        {
            if(!value) throw new System.InvalidOperationException(label);
        }

        public static string Run()
        {
            var growth=AssetDatabase.LoadAssetAtPath<GrowthData>("Assets/_Game/ScriptableObjects/TestGrowth.asset");
            var job=growth.classes[0].job;
            var a=job.AtLevel(1);
            var b=job.AtLevel(30);
            Require(a.attackPower==20 && a.defense==10 && a.maxHealth==100 && a.criticalChance==.05f &&
                a.criticalMultiplier==1.5f && a.moveSpeed==5 && b.attackPower==78 && b.defense==39 && b.maxHealth==390,"전사");
            Require(growth.levels.Sum(x=>x.cost)==100000,"마석 비용");
            var copy=Object.Instantiate(job);
            copy.attackGrowth=7;
            Require(copy.AtLevel(2).attackPower==27 && job.AtLevel(2).attackPower==22,"개별 성장");
            Object.DestroyImmediate(copy);
            Require(DamageCalculator.ApplyDefense(100,100)==50 && Mathf.Abs(DamageCalculator.ApplyDefense(100,1000)-9.09091f)<.001f &&
                DamageCalculator.ApplyDefense(100,-10)==100,"방어");
            var balance=DungeonDifficultyData.Load();
            int[] power={5,10,8,12,8,15,14,12},def={0,5,3,5,5,15,0,25},hp={80,60,40,50,100,90,35,100};
            for(int i=0;i<8;i++)
            {
                var unit=balance.monsters[i];
                Require(unit.attackPower==power[i] && unit.defense==def[i] && unit.maxHealth==hp[i],"몬스터 "+i);
                for(int floor=1;floor<=5;floor++)
                    for(int tier=0;tier<5;tier++)
                    {
                        var scaled=Object.Instantiate(unit);
                        balance.ScaleCopy(scaled,floor,tier);
                        double Round(double x)=>System.Math.Round(x,System.MidpointRounding.AwayFromZero);
                        Require(scaled.attackPower==Round(power[i]*System.Math.Pow(1.2,floor-1)*new[]{1,1.2,1.5,1.8,2.3}[tier]) &&
                            scaled.defense==Round(def[i]*System.Math.Pow(1.1,floor-1)*new[]{1,1.1,1.2,1.35,1.5}[tier]) &&
                            scaled.maxHealth==Round(hp[i]*System.Math.Pow(1.3,floor-1)*new[]{1,1.3,1.7,2.2,3}[tier]),"층/난이도");
                        Object.DestroyImmediate(scaled);
                    }
            }
            Require(EnemyAI.PhaseMask(LabyrinthKind.AwakeningLabyrinth,RoomType.Elite)==2 &&
                EnemyAI.PhaseMask(LabyrinthKind.AwakeningLabyrinth,RoomType.MiniBoss)==5 &&
                EnemyAI.PhaseMask(LabyrinthKind.AwakeningLabyrinth,RoomType.Boss)==7 &&
                EnemyAI.PhaseMask(LabyrinthKind.TrialLabyrinth,RoomType.Boss)==0,"페이즈");
            var rng=new System.Random(753);
            for(int percent=88;percent<=104;percent++)
            {
                int low=percent<=92?4:percent<=96?5:percent<=100?6:7;
                foreach(var type in new[]{RoomType.Combat,RoomType.Elite})
                {
                    var counts=new int[3];
                    for(int i=0;i<30000;i++) counts[RoomController.Count(type,percent,balance,rng)-low]++;
                    Require(counts.All(x=>Mathf.Abs(x-10000)<500),"크기별 생성 수 "+percent);
                }
            }
            Require(RoomController.Count(RoomType.Boss,104,balance,rng)==1 && RoomController.Count(RoomType.MiniBoss,104,balance,rng)==1,"보스 생성 수");
            var themes=Resources.LoadAll<DungeonThemeData>("Themes");
            Require(themes.Length==11 && themes.Select(x=>x.id).Distinct().Count()==11,"테마 수");
            foreach(var theme in themes)
            {
                for(int t=0;t<14;t++)
                {
                    var tag=new TagSet();
                    if(t<4) tag.attackTags=new[]{(AttackTag)t}; else tag.elementTags=new[]{(ElementTag)(t-4)};
                    float expected=theme.id=="Chaos"?1:(TagCounter.Mask(theme.primary)&1<<t)!=0?3:(TagCounter.Mask(theme.secondary)&1<<t)!=0?1.5f:1;
                    Require(theme.Weight(tag)==expected,"태그 "+theme.name);
                }
            }
            Require(themes.First(x=>x.id=="Fire").Weight(new TagSet{elementTags=new[]{ElementTag.Fire},attackTags=new[]{AttackTag.Physical}})==3,"중첩 제한");
            var trial=AssetDatabase.LoadAssetAtPath<LabyrinthData>("Assets/_Game/ScriptableObjects/Labyrinths/TrialLabyrinth.asset");
            for(int seed=0;seed<200;seed++)
            {
                var set=DungeonThemeData.Draw(seed);
                Require(set.Distinct().Count()==5 && set.SequenceEqual(DungeonThemeData.Draw(seed)),"테마 시드");
                int merchants=0;
                for(int stage=1;stage<=5;stage++)
                {
                    var graph=StageGenerator.Generate(trial,seed,1+seed%5,stage);
                    Require(graph.Rooms.All(x=>x.Distance>=0),"고립 방");
                    merchants+=graph.Rooms.Count(x=>x.SkillMerchant);
                }
                Require(merchants==1,"층별 상인");
                var layout=CaveLayout.Generate(seed,false);
                var repeat=CaveLayout.Generate(seed,false);
                Require(layout.Connected() && layout.open.Cast<bool>().SequenceEqual(repeat.open.Cast<bool>()),"지형 시드");
                Require(layout.open.Cast<bool>().Any(x=>!x),"외곽");
            }
            // 실제 프로필과 격리된 임시 경로에서 직전 정상본 복구를 검사한다.
            string dir=Path.Combine(Application.temporaryCachePath,System.Guid.NewGuid().ToString("N"));
            var store=new LocalProgressStore(dir,true);
            var record=new ProgressRecord{jobId=job.id,trialTier=4,awakeningTier=2,diamonds=7};
            record.Hero(job.id).level=30;
            store.Save(record);
            record.diamonds++;
            store.Save(record);
            Require(store.Load().diamonds==8 && new LocalProgressStore(dir,false).Load().diamonds==0,"프로필 분리");
            File.WriteAllText(Path.Combine(dir,"journey-preview.json"),"{}");
            var restored=store.Load();
            Require(restored.diamonds==7 && restored.level==30 && restored.trialTier==4 && restored.awakeningTier==2,"백업");
            return $"PASS 200 stat combinations, 1000 graphs, 200 caves, 154 tags, save recovery, enemy count by room size";
        }
    }
}
