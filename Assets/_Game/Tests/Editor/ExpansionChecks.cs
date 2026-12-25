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
        // 봉인된 늑대의 배치와 확정된 수치
        static void CheckFenrir(LabyrinthData trial,DungeonDifficultyData balance)
        {
            for(int floor=1;floor<=5;floor++) for(int stage=1;stage<=5;stage++)
                Require((trial.Difficulty(floor,stage).boss.fenrir!=null)==(floor==1 && stage==5),$"펜리르 배치 {floor}-{stage}");
            var boss=trial.Difficulty(1,5).boss;
            var rules=boss.fenrir;
            var dash=boss.specials.Single(s=>s.step==StrikeStep.Lunge);
            var claw=boss.specials.Single(s=>s.shape==StrikeShape.Arc);
            var slam=boss.specials.Single(s=>s.step==StrikeStep.Skyfall);
            var crack=boss.specials.Single(s=>s.step==StrikeStep.Barrage);
            Require(boss.rank==EnemyRank.Boss && boss.Unmovable && boss.prefab && boss.sprite && boss.windupPose && boss.strikePose,"펜리르 기본 설정");
            Require(dash.range==8 && dash.travel==8 && dash.damage==1.5f && dash.windup==1.5f && dash.cooldown==7,"펜리르 돌진");
            Require(claw.range==3 && claw.size==120 && claw.count==2 && claw.damage==.8f && claw.windup==1.2f && claw.cooldown==5 && Mathf.Abs(claw.gap+claw.strike-.4f)<.001f,"펜리르 할퀴기");
            Require(slam.range==3 && slam.shape==StrikeShape.Burst && slam.damage==1.8f && slam.windup==2.25f && slam.cooldown==10,"펜리르 내려찍기");
            Require(crack.cooldown==15 && rules.shards==5 && rules.shard.range==2 && rules.shard.damage==1 && rules.shard.windup==1 && rules.shardInterval==.6f,"펜리르 균열");
            Require(rules.crackBelow==.7f && rules.resistBelow==.5f && rules.eclipseBelow==.3f && rules.moveBonus==.15f && rules.windupScale==.7f && rules.eclipseSeconds==1.5f,"펜리르 체력 조건");
            Require(rules.shardSprite && boss.frames && rules.layers.All(l=>l.body && l.fur && l.eyes && l.seal && l.fur.rect.size==l.body.rect.size) &&
                boss.frames.idle.Concat(boss.frames.walk).Concat(boss.frames.clips.SelectMany(c=>c.ready.Concat(c.strike).Concat(c.settle))).Append(boss.sprite).Append(boss.windupPose).Append(boss.strikePose).All(s=>rules.layers.Any(l=>l.body==s)),"펜리르 그림");
            // 3배로 커진 몸에도 예고와 판정의 거리는 적힌 칸 수에 화면 배율만 곱한 값이다.
            Require(boss.specials.All(s=>Mathf.Approximately(boss.Fit(s).range,s.range*EnemyData.Span) && Mathf.Approximately(boss.Fit(s).travel,s.travel*EnemyData.Span)) && boss.Size==balance.SizeOf(boss) && boss.Size==3,"펜리르 범위");
        }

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

        // 층별 테마 목록, 문 수, 보스 연결과 진행 저장
        static void CheckThemes(DungeonThemeData[] themes,LabyrinthData trial,DungeonDifficultyData balance)
        {
            var catalog=FloorThemeData.Load();
            Require(catalog && catalog.floors.Length==5 && themes.Select(x=>x.id).Distinct().Count()==themes.Length,"테마 목록");
            for(int floor=1;floor<=5;floor++)
            {
                var list=catalog.For(floor);
                Require(list.Count is >=1 and <=FloorThemeData.MaximumDoors && list.All(x=>catalog.Find(floor,x.id)==x) && catalog.Find(floor,"none")==null,"층별 문 "+floor);
                foreach(var theme in list)
                    foreach(var type in new[]{RoomType.MiniBoss,RoomType.Boss})
                        Require(theme.Guardians(trial,balance,floor,type).All(x=>x && x.prefab),"테마 보스 "+theme.title);
            }
            void Theme(string title,string monster,string middle,string last)
            {
                var theme=catalog.For(1).Single(x=>x.title==title);
                Require(theme.monsters.Single().displayName==monster && balance.RaceOf(theme.monsters[0]) &&
                    theme.Guardians(trial,balance,1,RoomType.MiniBoss).Single().displayName==middle &&
                    theme.Guardians(trial,balance,1,RoomType.Boss).Single().displayName==last,"1층 테마 "+title);
            }
            Require(catalog.For(1).Count==3,"1층 문 3개");
            Theme("고블린 부락","고블린","고블린 주술사","고블린 로드");
            Theme("점액 동굴","슬라임","거대 슬라임","슬라임 킹");
            Theme("늑대 숲","늑대","늑대왕","봉인된 늑대");
            // 슬라임 킹의 수치는 조정할 수 있으므로 값이 아니라 구성만 확인한다.
            var king=catalog.For(1).Single(x=>x.id=="SlimeCave").bosses.Single();
            var rules=king.slimeKing;
            Require(king.Unmovable && king.sprite && king.windupPose && king.strikePose && king.projectile && !king.fenrir && rules && rules.glob &&
                rules.minion && rules.minion.prefab && !rules.minion.slimeKing && rules.rageBelow<rules.splitBelow,"슬라임 킹 설정");
            Require(king.specials.Length==5 && king.specials.All(s=>!s.Harmless && s.windup>=.6f && s.cooldown>0 && Mathf.Approximately(king.Fit(s).range,s.range*EnemyData.Span)) &&
                king.specials.Count(s=>s.step==StrikeStep.Skyfall)==1 && king.specials.Count(s=>s.shape==StrikeShape.Burst && s.Spread>1)==1,"슬라임 킹 공격");
            // 고블린 주술사와 로드도 값이 아니라 구성과 그림만 확인한다.
            var village=catalog.For(1).Single(x=>x.id=="GoblinVillage");
            foreach(var chief in village.miniBosses.Concat(village.bosses))
            {
                var plan=chief.goblinBoss;
                Require(chief.Unmovable && plan && plan.minion && plan.minion.prefab && !plan.minion.goblinBoss && plan.rageBelow<plan.callBelow && plan.lob &&
                    plan.splash.Length>0 && plan.splash.Concat(plan.blast).Concat(plan.quake).All(x=>x),"고블린 보스 설정 "+chief.displayName);
                Require(chief.specials.Length==5 && chief.specials.All(s=>s.cooldown>0 && (s.Harmless || s.windup>=.6f && Mathf.Approximately(chief.Fit(s).range,s.range*EnemyData.Span))) &&
                    chief.specials.Count(s=>s.shape==StrikeShape.Burst && s.Spread>1)==1,"고블린 보스 공격 "+chief.displayName);
                var art=chief.frames;
                Require(art && art.idle.Length>0 && art.walk.Length>0 && art.down && art.idle.Concat(art.walk).All(x=>x) &&
                    chief.specials.Select(s=>s.title).Append(plan.callTitle).Append(plan.rageTitle).All(t=>art.Find(t,0,out var clip) &&
                        clip.ready.Length>0 && clip.strike.Length>0 && clip.settle.Length>0 && clip.ready.Concat(clip.strike).Concat(clip.settle).All(x=>x)),"고블린 보스 모션 "+chief.displayName);
            }
            Require(village.miniBosses.Single().Grade==EnemyGrade.MiniBoss && village.miniBosses.Single().goblinBoss.sacrifice>0,"주술사의 의식");
            Require(balance.themeChance==.7f && balance.variantChance==.3f,"테마 70%, 변이 30%");
            Require(plainFinal(5)==balance.finalBoss,"5층 최종 보스");
            EnemyData plainFinal(int floor)=>catalog.For(floor)[0].Guardians(trial,balance,floor,RoomType.Boss).Single();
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
            var plain=DungeonThemeData.Load();
            Require(plain.title=="기본 동굴" && plain.monsters.Length==11 && plain.monsters.All(x=>x),"기본 동굴");
            var trial=AssetDatabase.LoadAssetAtPath<LabyrinthData>("Assets/_Game/ScriptableObjects/Labyrinths/TrialLabyrinth.asset");
            var warrior=AssetDatabase.LoadAssetAtPath<ClassData>("Assets/_Game/ScriptableObjects/Classes/Warrior.asset").motion;
            var skins=AssetDatabase.LoadAssetAtPath<ClassData>("Assets/_Game/ScriptableObjects/Classes/Warrior.asset").skins;
            Require(skins.Length==5 && skins.All(s=>s.motion && s.sprite==s.motion.idle),"스킨마다 자기 그림과 모션");
            Require(skins.Select(s=>s.motion).Append(warrior).Distinct().Count()==6,"스킨 모션이 서로 다름");
            foreach(var look in skins.Select(s=>s.motion).Append(warrior))
                Require(look && look.Valid && look.dash && look.walk.Concat(look.windup.walk).Concat(look.swing.walk).Concat(look.follow.walk)
                    .Append(look.idle).Append(look.dash).Append(look.windup.stand).Append(look.swing.stand).Append(look.follow.stand)
                    .All(s=>s.rect.size==new Vector2(86,84) && s.pixelsPerUnit==52 && Mathf.Abs(s.bounds.min.y+8.5f/14)<.001f),look?look.name:"전사 모션과 발밑 위치");
            // 몬스터 그림의 한 칸은 화면에서 전사의 한 칸과 같은 크기여야 한다.
            foreach(var foe in AssetDatabase.FindAssets("t:EnemyData",new[]{"Assets/_Game/ScriptableObjects"}).Select(g=>AssetDatabase.LoadAssetAtPath<EnemyData>(AssetDatabase.GUIDToAssetPath(g))).Where(d=>d.prefab))
                Require(new[]{foe.sprite,foe.windupPose,foe.strikePose}.All(s=>s && Mathf.Abs(foe.VisualScale*26/s.pixelsPerUnit-1)<.01f && s.pivot.y>0),"픽셀 크기 "+foe.name);
            CheckFenrir(trial,balance);
            CheckThemes(themes,trial,balance);
            for(int seed=0;seed<200;seed++)
            {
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
            record.run=new ProgressRecord.SavedRun{active=true,id="run",floor=2,stage=4,seed=99,themes=new[]{"WolfForest","NonElemental",null,null,null}};
            record.run.items.Add(new(){slot=17,id="ManaBolt"});
            record.Hero(job.id).level=30;
            store.Save(record);
            record.diamonds++;
            store.Save(record);
            Require(store.Load().diamonds==8 && new LocalProgressStore(dir,false).Load().diamonds==0,"프로필 분리");
            File.WriteAllText(Path.Combine(dir,"journey-preview.json"),"{}");
            var restored=store.Load();
            Require(restored.diamonds==7 && restored.level==30 && restored.trialTier==4 && restored.awakeningTier==2,"백업");
            Require(restored.run.active && restored.run.floor==2 && restored.run.stage==4 && restored.run.themes[0]=="WolfForest" &&
                restored.run.items.Single().slot==17,"도전 저장");
            return $"PASS 200 stat combinations, 1000 graphs, 200 caves, save recovery, enemy count by room size";
        }
    }
}
