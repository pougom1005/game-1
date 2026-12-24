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

        // 확정된 수치와 태그만 검사한다. 관통 상한처럼 조정 중인 값은 고정하지 않는다.
        static void CheckCommonSkills()
        {
            var pool=AssetDatabase.LoadAssetAtPath<SkillPool>("Assets/_Game/ScriptableObjects/Skills/TestSkillPool.asset");
            void Check(string id,float damage,float cooldown,SkillExecution execution,AttackTag kind,AttackTag reach)
            {
                var skill=pool.Registered.Single(x=>x.id==id);
                Require(skill.baseDamage==damage && skill.isCooldownDefined && skill.cooldownSeconds==cooldown && skill.execution==execution &&
                    skill.skillPrefab && skill.icon,"공용 스킬 "+id);
                Require(TagCounter.Mask(skill.tags)==((1<<TagCounter.Key(kind))|(1<<TagCounter.Key(reach))|(1<<TagCounter.Key(ElementTag.NonElemental))),"스킬 태그 "+id);
                // 같은 스킬을 세 개 넣어도 태그는 종류당 한 번만 센다.
                var tags=new TagCounter();
                typeof(TagCounter).GetMethod("Recount",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(tags,new object[]{new ItemData[]{skill,skill,skill}});
                Require(tags.Count(kind)==1 && tags.Count(reach)==1 && tags.Count(ElementTag.NonElemental)==1,"태그 집계 "+id);
            }
            Check("ManaBolt",100,5,SkillExecution.Projectile,AttackTag.Magic,AttackTag.Ranged);
            Check("PiercingArrow",150,8,SkillExecution.Projectile,AttackTag.Physical,AttackTag.Ranged);
            Check("KiBurst",200,6,SkillExecution.Area,AttackTag.Magic,AttackTag.Melee);
            void Fire(string id,float damage,float cooldown,SkillExecution execution,AttackTag reach,float radius,float angle)
            {
                var skill=pool.Registered.Single(x=>x.id==id);
                Require(skill.baseDamage==damage && skill.isCooldownDefined && skill.cooldownSeconds==cooldown && skill.execution==execution &&
                    skill.radius==radius && skill.angle==angle && skill.skillPrefab && skill.icon,"불 스킬 "+id);
                Require(skill.statusChance==.2f && !skill.status,"화상 확률 "+id);
                Require(TagCounter.Mask(skill.tags)==((1<<TagCounter.Key(AttackTag.Magic))|(1<<TagCounter.Key(reach))|(1<<TagCounter.Key(ElementTag.Fire))),"스킬 태그 "+id);
            }
            Fire("FireRing",30,12,SkillExecution.PersistentArea,AttackTag.Melee,3,360);
            Fire("FireBreath",25,10,SkillExecution.PersistentArea,AttackTag.Ranged,4,90);
            Fire("Meteor",500,24,SkillExecution.Area,AttackTag.Ranged,3,360);
            CommonSkillData Get(string id)=>pool.Registered.Single(x=>x.id==id);
            Require(Get("ManaBolt").execution==SkillExecution.Projectile && Get("ManaBolt").pierceCount==0 && Get("ManaBolt").tags.attackTags.Contains(AttackTag.Ranged),"마력탄 투사체");
            var arrow=Get("PiercingArrow");
            Require(arrow.pierceCount!=0 && arrow.baseDamage*arrow.PierceMultiplier(0)==150 && arrow.baseDamage*arrow.PierceMultiplier(1)==225,"관통화살 피해");
            Require(Get("KiBurst").radius==3 && Get("KiBurst").angle==360 && Get("KiBurst").targeting==SkillTarget.AroundOwner,"기폭발 범위");
            var circle=Get("FireRing");
            Require(circle.followOwner && circle.duration==6 && circle.tickInterval==1 && circle.targeting==SkillTarget.AroundOwner,"화염고리 6회");
            var breath=Get("FireBreath");
            Require(breath.followOwner && breath.duration==4 && breath.tickInterval==.5f && breath.autoAim && breath.targeting==SkillTarget.Nearest,"브래스 8회와 자동 조준");
            Require(Get("Meteor").impactDelay==1 && Get("Meteor").targeting==SkillTarget.Nearest,"메테오 낙하");
            void Water(string id,float damage,float cooldown,SkillExecution execution,params AttackTag[] kinds)
            {
                var skill=Get(id);
                Require(skill.baseDamage==damage && skill.isCooldownDefined && skill.cooldownSeconds==cooldown && skill.execution==execution &&
                    skill.skillPrefab && skill.icon,"물 스킬 "+id);
                Require(skill.statusChance==.2f && !skill.status,"수압 확률 "+id);
                Require(TagCounter.Mask(skill.tags)==kinds.Aggregate(1<<TagCounter.Key(ElementTag.Water),(mask,tag)=>mask|(1<<TagCounter.Key(tag))),"스킬 태그 "+id);
                var tags=new TagCounter();
                typeof(TagCounter).GetMethod("Recount",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(tags,new object[]{new ItemData[]{skill,skill,skill}});
                Require(tags.Count(ElementTag.Water)==1 && tags.Count(AttackTag.Magic)==1 && tags.Count(AttackTag.Ranged)==(kinds.Contains(AttackTag.Ranged)?1:0) &&
                    tags.Count(AttackTag.Melee)==0,"태그 집계 "+id);
            }
            // 파동 속도, 물줄기의 길이와 폭, 투사체 속도는 미정이라 값을 고정하지 않는다.
            Water("WaterWave",250,14,SkillExecution.Area,AttackTag.Magic);
            Water("WaterCannon",35,12,SkillExecution.PersistentArea,AttackTag.Magic,AttackTag.Ranged);
            Water("WaterBomb",180,10,SkillExecution.Projectile,AttackTag.Magic,AttackTag.Ranged);
            var wave=Get("WaterWave");
            Require(wave.radius==3.5f && wave.waveSpeed>0 && wave.targeting==SkillTarget.AroundOwner,"물의 파동 범위");
            var cannon=Get("WaterCannon");
            Require(cannon.duration==4 && cannon.tickInterval==.5f && cannon.followOwner && cannon.autoAim && cannon.beamWidth>0 && cannon.radius>0,"물대포 8회");
            var bomb=Get("WaterBomb");
            Require(bomb.blastDamage==200 && bomb.blastRadius==2 && bomb.pierceCount==0 && bomb.projectileSpeed>0,"물폭탄 폭발");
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
            CheckCommonSkills();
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
