using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DarkFantasy.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;

namespace DarkFantasy.Tests
{
    // 전사 무기 3종: 선택 화면, 저장 교체, 능력치 배율, 기본 공격, 우클릭 고유 스킬 검사
    public static partial class WorldChecks
    {
        static bool Near(float a,float b,float gap=.001f)=>Mathf.Abs(a-b)<=gap;
        static WeaponData Arm(string id)=>Campaign.Job.exclusiveWeapons.Single(w=>w.id==id);
        static WeaponSkillVisual Aura()=>Object.FindAnyObjectByType<WeaponSkillVisual>();
        static float Guard(CharacterStats s)=>Read<float>(s.Health,"FinalDamageScale");
        static StatModifier Percent(StatKind kind,float amount)=>
            (StatModifier)Activator.CreateInstance(typeof(StatModifier),Any,null,new object[]{kind,amount},null);

        static IEnumerator TownWeapons()
        {
            var town=Object.FindAnyObjectByType<TownController>();
            var gear=town.player.GetComponent<WeaponController>();
            var skills=town.player.GetComponent<SkillController>();
            var stats=town.player;
            var catalog=AssetDatabase.FindAssets("t:WeaponData").Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<WeaponData>).ToArray();
            Require(catalog.Length==3 && Campaign.Job.id=="warrior" && Campaign.Job.exclusiveWeapons.Select(w=>w.displayName).SequenceEqual(new[]{"철검","방패검","대검"}) &&
                catalog.All(w=>Campaign.Valid(Campaign.Job,w) && w.icon && w.weaponSprite && w.uniqueAbility && w.uniqueAbility.icon && w.uniqueAbility.skillPrefab),"exactly three warrior weapons with complete references");
            Require(gear.Equipped==Arm("iron_sword") && Campaign.Record.weaponId=="iron_sword" && gear.Blade.sprite==gear.Equipped.weaponSprite,"iron sword is the default");

            // 예전 무기를 저장한 파일을 읽어 들인다.
            string folder=System.IO.Path.Combine(Application.temporaryCachePath,"weapon-"+Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(folder);
            var old=new ProgressRecord{mana=1234,awakening=56,jobId="warrior",weaponId="black_iron_greatsword"};
            old.level=7;
            new LocalProgressStore(folder,true).Save(old);
            var keep=Campaign.Record;
            var store=typeof(Campaign).GetField("store",Any);
            var home=store.GetValue(null);
            var reader=new LocalProgressStore(folder,true);
            var loaded=reader.Load();
            Require(loaded.weaponId=="black_iron_greatsword","old save read");
            typeof(Campaign).GetProperty("Record",Any).SetValue(null,loaded);
            store.SetValue(null,reader);
            typeof(Campaign).GetMethod("Arrive",Any).Invoke(null,new object[]{Campaign.Rules});
            var again=new LocalProgressStore(folder,true).Load();
            Require(Campaign.Weapon==Arm("iron_sword") && again.weaponId=="iron_sword" && again.mana==1234 && again.awakening==56 && again.level==7 && again.jobId=="warrior",
                "removed weapon in a save becomes the iron sword, everything else kept");
            typeof(Campaign).GetProperty("Record",Any).SetValue(null,keep);
            store.SetValue(null,home);
            typeof(Campaign).GetMethod("Arrive",Any).Invoke(null,new object[]{Campaign.Rules});
            Call(town,"Refresh");

            // 선택 화면
            var gate=town.facilities.Single(f=>f.kind==FacilityKind.Gate);
            Call(town,"Visit",gate);
            yield return Frames(3);
            Require(Find("무기 변경") && TextHas("철검     ·     우클릭  신속"),"gate shows the chosen weapon");
            yield return Shot("weapon_gate");
            Click("무기 변경");
            yield return Frames(3);
            foreach(var w in Campaign.Job.exclusiveWeapons)
            {
                var a=w.uniqueAbility;
                Require(TextHas(w.displayName) && TextHas($"×{w.attackScale:0.##}") && TextHas($"×{w.attackSpeedScale:0.##}") && TextHas($"×{w.defenseScale:0.##}") &&
                    TextHas("우클릭  "+a.displayName) && TextHas(a.description) && TextHas($"쿨타임 {a.cooldownSeconds:0.#}초   ·   지속 {a.duration:0.#}초"),"card "+w.displayName);
            }
            yield return Shot("weapon_select");
            Require(!Find("장착 중").interactable,"equipped card is locked");

            // 능력치 배율은 교체할 때마다 새 무기 것만 남는다.
            var extra=new[]{Percent(StatKind.AttackSpeed,.2f),Percent(StatKind.Attack,.1f),Percent(StatKind.Defense,.5f)};
            foreach(var e in extra) Call(stats,"SetModifier",e,true);
            var iron=stats.Final;
            foreach(var (id,attack,speed,defense) in new[]{("greatsword",1.5f,.65f,1f),("shield_sword",.75f,1f,1.2f),("greatsword",1.5f,.65f,1f),("iron_sword",1f,1f,1f),("shield_sword",.75f,1f,1.2f)})
            {
                var w=Arm(id);
                Click(w.displayName+" 장착");
                yield return Frames(2);
                var v=stats.Final;
                Require(gear.Equipped==w && Campaign.Record.weaponId==id && Near(v.TotalAttack(w.attackPower)/iron.TotalAttack(20),attack) && Near(v.attackPower/iron.attackPower,attack) &&
                    Near(v.attackSpeed/iron.attackSpeed,speed) && Near(v.defense/iron.defense,defense) && Near(stats.Health.Defense,v.defense) && v.maxHealth==iron.maxHealth && v.moveSpeed==iron.moveSpeed,
                    $"{w.displayName}: attack {v.TotalAttack(w.attackPower):0.0}, speed {v.attackSpeed:0.00}, defense {v.defense:0.0}");
                Require(gear.Blade.sprite==w.weaponSprite && (bool)gear.Offhand==(bool)w.offhandSprite && (!gear.Offhand || gear.Offhand.sprite==w.offhandSprite),"looks change to "+w.displayName);
            }
            foreach(var e in extra) Call(stats,"SetModifier",e,false);
            Click("미궁 입구로");
            yield return Frames(3);
            Require(town.Opened==gate && TextHas("방패검     ·     우클릭  보호막"),"back at the gate with the new weapon");
            town.Close();
            Call(town,"Visit",town.facilities.Single(f=>f.kind==FacilityKind.Forge));
            yield return Frames(2);
            Require(!Find("미궁 입구로") && Find("철검 장착"),"forge opens the same page");
            town.Close();

            // 마을에서도 기본 공격과 고유 스킬을 쓰되 아무것도 다치지 않는다.
            var body=town.player.GetComponent<Rigidbody2D>();
            Vector2 start=town.startPoint.position;
            body.position=start;
            town.player.transform.position=start;
            yield return Frames(40);
            var units=Object.FindObjectsByType<Health>();
            int harmed=0;
            foreach(var unit in units) unit.Damaged+=_=>harmed++;
            var center=new Vector2(Screen.width,Screen.height)*.5f;
            foreach(var w in Campaign.Job.exclusiveWeapons)
            {
                Campaign.Choose(Campaign.Job,w);
                yield return Frames(20);
                yield return Shot("town_idle_"+w.id,3.2f,body.position);
                int swings=0;
                void Count(Vector2 _)=>swings++;
                gear.Attacked+=Count;
                yield return Click(center+Vector2.right*Screen.width*.2f,MouseButton.Left);
                yield return Until(()=>gear.Sweep>.5f,400,null);
                yield return Shot("town_attack_"+w.id,3.6f,body.position);
                yield return Until(()=>!gear.Striking,400,null);
                yield return Frames(70);
                yield return Click(center+Vector2.right*Screen.width*.2f,MouseButton.Right);
                yield return Frames(6);
                var active=skills.WeaponSkill;
                Require(swings==1 && Aura() && active.Data==w.uniqueAbility && active.EffectRemaining>w.uniqueAbility.duration-1 && active.Remaining>w.uniqueAbility.cooldownSeconds-1 &&
                    TextHas(w.uniqueAbility.displayName+"\n지속 "),"town attack and "+w.uniqueAbility.displayName);
                yield return Shot("town_skill_"+w.id,3.6f,body.position);
                if(w.id=="iron_sword") yield return Shot("town_skill_hud");
                // 지속 중에 무기를 바꾸면 효과가 바로 사라진다.
                var next=Campaign.Job.exclusiveWeapons.First(x=>x!=w);
                Campaign.Choose(Campaign.Job,next);
                yield return Frames(2);
                Require(!Aura() && !gear.Spinning && active.EffectRemaining==0 && !active.Active && Guard(stats)==1 && stats.Modifiers.Count==0 &&
                    Near(stats.Final.attackSpeed,next.attackSpeedScale),"changing weapon ends "+w.uniqueAbility.displayName);
                gear.Attacked-=Count;
            }
            Require(harmed==0 && units.All(u=>u && u.Current==u.Maximum),"no damage in town");

            // 고른 무기를 들고 미궁에 들어간다.
            pointer=default;
            Campaign.Choose(Campaign.Job,Arm("greatsword"));
            Require(Campaign.Enter(LabyrinthKind.TrialLabyrinth),"enter with the greatsword");
            while(Campaign.Loading) yield return null;
            yield return Frames(8);
            m=Object.FindAnyObjectByType<LabyrinthManager>();
            var inside=m.player.GetComponent<WeaponController>();
            Require(inside.Equipped==Arm("greatsword") && inside.Blade.sprite==inside.Equipped.weaponSprite && !inside.InTown && Near(m.player.Stats.Final.attackSpeed,.65f) &&
                m.player.WeaponSkill.Data.id=="whirlwind" && m.player.TagSources().Count()==1+m.player.Slots.Used,"the chosen weapon is carried into the labyrinth and uses no slot");
            Call(inside,"SetWeapon",Arm("iron_sword"));
            Require(inside.Equipped==Arm("greatsword"),"weapon is locked inside the labyrinth");
            yield return Shot("labyrinth_greatsword");
        }

        static void Wield(string id)
        {
            var gear=m.player.GetComponent<WeaponController>();
            Set(gear,"InTown",true);
            Call(gear,"SetWeapon",Arm(id));
            Set(gear,"InTown",false);
            m.player.enabled=true;
            Set(m.player.WeaponSkill,"Remaining",0f);
        }

        static IEnumerator WarriorAttacks()
        {
            yield return Stand();
            Fill(0);
            var gear=m.player.GetComponent<WeaponController>();
            var stats=m.player.Stats;
            var dummy=Monsters().First(k=>k.name=="GoblinData");
            EnemyController Target(float angle,float away)
            {
                var unit=Foe(dummy,middle+(Vector2)(Quaternion.Euler(0,0,angle)*Vector2.right)*away,m.Hero,d=>d.defense=0);
                unit.GetComponent<EnemyAI>().enabled=false;
                foreach(var part in unit.GetComponentsInChildren<Rigidbody2D>()) part.constraints=RigidbodyConstraints2D.FreezeAll;
                return unit;
            }
            var damage=new Dictionary<string,float>();
            var pace=new Dictionary<string,float>();
            var length=new Dictionary<string,float>();
            var width=new Dictionary<string,int>();
            var times=new List<float>();
            void Log(Vector2 _)=>times.Add(Time.time);
            gear.Attacked+=Log;
            IEnumerator Pace(string key)
            {
                yield return Until(()=>!gear.Striking,400,null);
                yield return Frames(80);
                times.Clear();
                float began=0,ended=0;
                while(times.Count<5)
                {
                    if(gear.TryAttack(Vector2.right,Time.time) && began==0) began=Time.time;
                    yield return null;
                    if(began>0 && ended==0 && !gear.Striking) ended=Time.time;
                }
                pace[key]=(times[4]-times[0])/4;
                length[key]=ended-began;
            }
            foreach(string id in new[]{"iron_sword","shield_sword","greatsword"})
            {
                Wield(id);
                Place(middle);
                // 같은 거리의 여러 각도에 적을 세워 맞는 수로 휘두르는 폭을 잰다.
                var ring=Enumerable.Range(-4,9).Select(i=>Target(i*20,1.05f)).ToArray();
                var far=Target(0,gear.Equipped.Reach+.1f);
                var near=Target(0,gear.Equipped.Reach-.1f);
                var all=ring.Append(near).Append(far).ToArray();
                float dealt=0;
                near.Health.Damaged+=r=>dealt=r.IsCritical?r.FinalDamage/1.5f:r.FinalDamage;
                yield return Frames(2);
                Place(middle);
                Require(gear.TryAttack(Vector2.right,Time.time),"swing "+id);
                yield return Until(()=>gear.Sweep>.55f,400,null);
                yield return Shot("attack_"+id,3.6f,middle);
                yield return Until(()=>!gear.Striking,400,null);
                Require(dealt>0 && far.Health.Current==far.Health.Maximum,"reach of "+id+" "+gear.Equipped.range);
                damage[id]=dealt;
                width[id]=ring.Count(u=>u.Health.Current<u.Health.Maximum);
                foreach(var u in all) Object.Destroy(u.gameObject);
                yield return Pace(id);
            }
            Require(Near(damage["shield_sword"]/damage["iron_sword"],.75f,.03f) && Near(damage["greatsword"]/damage["iron_sword"],1.5f,.03f),"damage "+string.Join(", ",damage));
            Require(Near(pace["iron_sword"],.8f,.03f) && Near(pace["shield_sword"],.8f,.03f) && Near(pace["greatsword"],.8f/.65f,.03f),"attack interval "+string.Join(", ",pace));
            Require(length["greatsword"]>length["iron_sword"]*1.5f,"swing length "+string.Join(", ",length));
            Require(width["greatsword"]>width["iron_sword"] && width["iron_sword"]>=width["shield_sword"],"targets in one swing "+string.Join(", ",width));

            // 신속: 즉시 시작, 다른 공격 속도 보너스와 합산, 다시 써도 중첩되지 않음
            Wield("iron_sword");
            m.Hero.RestoreFull();
            var skill=m.player.WeaponSkill;
            yield return Pace("plain");
            yield return Until(()=>!gear.Striking,400,null);
            Require(gear.TrySkill(Vector2.right,Time.time) && Near(stats.Final.attackSpeed,1.3f) && Near(skill.Remaining,12) && Near(skill.EffectRemaining,6),"swiftness starts at once");
            float since=Time.time;
            yield return Pace("swift");
            Require(Near(pace["swift"],.8f/1.3f,.03f) && length["swift"]<length["plain"]*.85f,$"interval {pace["swift"]:0.000}, swing {length["plain"]:0.00} -> {length["swift"]:0.00}");
            Require(!gear.TrySkill(Vector2.right,Time.time),"no reuse during the cooldown");
            var relic=Percent(StatKind.AttackSpeed,.2f);
            Call(stats,"SetModifier",relic,true);
            Require(Near(stats.Final.attackSpeed,1.5f),"adds to other attack speed bonuses");
            Call(stats,"SetModifier",relic,false);
            yield return Until(()=>skill.EffectRemaining==0,400,null);
            Require(Near(Time.time-since,6,.05f) && Near(stats.Final.attackSpeed,1) && !Aura() && Near(skill.Remaining,6,.05f),$"ends after {Time.time-since:0.00}s, cooldown {skill.Remaining:0.0}s left");
            for(int i=0;i<4;i++)
            {
                Set(skill,"Remaining",0f);
                if(!gear.TrySkill(Vector2.right,Time.time)) throw new Exception("recast");
                yield return Frames(30);
            }
            Require(Near(stats.Final.attackSpeed,1.3f) && stats.Modifiers.Count==1 && Object.FindObjectsByType<WeaponSkillVisual>().Length==1 && skill.EffectRemaining>5,"recasting refreshes without stacking");
            yield return Until(()=>skill.EffectRemaining==0,400,null);
            Require(stats.Final.attackSpeed==1 && stats.Modifiers.Count==0,"speed returns to normal");

            // 보호막: 방어력 계산 뒤 최종 피해만 30% 감소
            Wield("shield_sword");
            skill=m.player.WeaponSkill;
            var burn=ElementEffectResolver.Catalog.Find(ElementTag.Fire);
            float Take(StatusEffectData status=null,bool environment=false)
            {
                m.Hero.RestoreFull();
                return m.Hero.TakeDamage(new DamageInfo(null,m.Hero,Faction.Enemy,new TagSet(),50,1,0,1,status,environment:environment)).FinalDamage;
            }
            float open=Take(),dot=Take(burn),zone=Take(null,true),guardDefense=stats.Final.defense;
            Require(Near(guardDefense,12) && Near(open,50*100/112f,.01f),$"defense {guardDefense} always applies, {open:0.00} damage");
            float maximum=m.Hero.Maximum;
            Require(gear.TrySkill(Vector2.right,Time.time) && Near(skill.Remaining,10) && Near(skill.EffectRemaining,4),"barrier starts");
            Require(Near(Take()/open,.7f) && Near(Take(burn)/dot,.7f) && Near(Take(null,true)/zone,.7f) && stats.Final.defense==guardDefense && m.Hero.Maximum==maximum,"final damage x0.7, no extra health or defense");
            var taken=Percent(StatKind.DamageTaken,-.05f);
            Call(stats,"SetModifier",taken,true);
            Require(Near(Take()/open,.95f*.7f),"multiplies once with other reductions");
            Call(stats,"SetModifier",taken,false);
            yield return Frames(20);
            Require(gear.TryAttack(Vector2.right,Time.time),"attacks behind the barrier");
            yield return Until(()=>gear.Sweep>.5f,400,null);
            yield return Shot("barrier",3.6f,middle);
            Set(skill,"Remaining",0f);
            Require(gear.TrySkill(Vector2.right,Time.time) && Near(Take()/open,.7f) && skill.Running.Count==1,"recast does not stack");
            since=Time.time;
            yield return Until(()=>skill.EffectRemaining==0,300,null);
            Require(Near(Time.time-since,4,.05f) && !Aura() && Near(Take(),open) && stats.Final.defense==guardDefense,$"barrier gone after {Time.time-since:0.00}s, defense stays");
            Set(skill,"Remaining",0f);
            gear.TrySkill(Vector2.right,Time.time);
            Require(Guard(stats)<1,"barrier before leaving");
            m.player.enabled=false;
            Require(Guard(stats)==1 && skill.Running.Count==0,"disabling the caster ends the effect");
            m.player.enabled=true;
            gear.Attacked-=Log;
            m.Hero.RestoreFull();
        }

        static IEnumerator Whirlwinds()
        {
            yield return Stand();
            Fill(0);
            Wield("greatsword");
            var gear=m.player.GetComponent<WeaponController>();
            var stats=m.player.Stats;
            var data=gear.Equipped.uniqueAbility;
            var dummy=Monsters().First(k=>k.name=="GoblinData");
            var log=new Dictionary<EnemyController,List<(float time,float damage)>>();
            Vector2 from=m.Body.position;
            EnemyController Target(Vector2 offset)
            {
                var unit=Foe(dummy,from+offset,m.Hero,d=>d.defense=0);
                unit.GetComponent<EnemyAI>().enabled=false;
                foreach(var part in unit.GetComponentsInChildren<Rigidbody2D>()) part.constraints=RigidbodyConstraints2D.FreezeAll;
                var list=log[unit]=new();
                unit.Health.Damaged+=r=>{ if(!r.Info.IsStatusDamage) list.Add((Time.time,r.IsCritical?r.FinalDamage/stats.Final.criticalMultiplier:r.FinalDamage)); };
                return unit;
            }
            var close=new[]{Vector2.up*.84f,Vector2.left*1.1f,Vector2.up*1.4f,Vector2.down*1.26f}.Select(Target).ToArray();
            var away=Target(Vector2.left*(data.radius*CombatRulesData.Reach+.5f));
            yield return Frames(3);
            var skill=m.player.WeaponSkill;
            // 휘두르던 중에도 회전으로 이어지고 끊긴 공격은 맞지 않는다.
            gear.TryAttack(Vector2.right,Time.time);
            yield return Frames(4);
            float since=Time.time;
            Require(gear.TrySkill(Vector2.right,Time.time) && gear.Spinning && !gear.Striking && Near(skill.Remaining,8) && Near(skill.EffectRemaining,3),"whirlwind starts");
            Press(Key.D);
            var angles=new HashSet<int>();
            bool refused=true,turned=false;
            var visual=stats.transform.Find("Visual").GetComponent<SpriteRenderer>();
            for(int i=0;i<12;i++)
            {
                angles.Add(Mathf.FloorToInt(gear.SpinAngle/45));
                turned|=visual.flipX;
                refused&=!gear.TryAttack(Vector2.right,Time.time);
                yield return null;
            }
            Press();
            yield return Frames(2);
            Vector2 to=m.Body.position;
            Require(to.x-from.x>.5f && refused && turned && angles.Count>=4,$"moves {to.x-from.x:0.00} while spinning, basic attack waits, blade passes {angles.Count} directions");
            Place(from);
            yield return Shot("whirlwind",4.2f,from);
            yield return Until(()=>!gear.Spinning,300,null);
            float lasted=Time.time-since;
            Require(Near(lasted,3,.05f) && !Aura() && skill.Remaining>4.9f,$"lasts {lasted:0.00}s, cooldown continues {skill.Remaining:0.0}s");
            float expected=stats.Final.TotalAttack(20)*data.attackCoefficient;
            // 빛 0단계의 주는 피해 증가가 늘 적용된다.
            float dealt=expected*(1+m.player.Synergies.Bonuses.Value(SynergyEffect.Outgoing));
            foreach(var u in close)
            {
                var list=log[u];
                var gaps=list.Zip(list.Skip(1),(a,b)=>b.time-a.time).ToArray();
                if(list.Count!=6 || gaps.Any(g=>g<data.tickInterval-.002f || g>data.tickInterval+.03f) || list.Any(h=>!Near(h.damage,dealt,.5f)))
                    throw new Exception($"hits {list.Count} gaps {string.Join(" ",gaps)} damage {string.Join(" ",list.Select(h=>h.damage))} expected {expected}");
            }
            Require(log[away].Count==0 && Near(expected,60*.6f,.01f),$"4 enemies hit 6 times each every {data.tickInterval}s for {expected:0.0}, outside radius {data.radius} untouched");
            Require(gear.TryAttack(Vector2.right,Time.time),"basic attack returns");
            yield return Until(()=>!gear.Striking,400,null);

            // 재사용 대기시간이 아주 짧아져도 같은 적은 정해진 간격보다 자주 맞지 않는다.
            foreach(var list in log.Values) list.Clear();
            for(int i=0;i<40;i++)
            {
                Set(skill,"Remaining",0f);
                if(!gear.TrySkill(Vector2.right,Time.time)) throw new Exception("recast "+i);
                yield return Frames(3);
            }
            Require(log[close[0]].Count is 4 or 5 && log[close[0]].Zip(log[close[0]].Skip(1),(a,b)=>b.time-a.time).All(g=>g>=data.tickInterval-.002f) &&
                skill.Running.Count==1,$"40 recasts in 2s still hit {log[close[0]].Count} times");

            var dodge=m.Body.GetComponent<PlayerDodge>();
            dodge.TryStart(Vector2.right);
            yield return Frames(3);
            Require(gear.Spinning && dodge.IsDodging,"spin continues through the dash");
            // 무기를 바꾸면 판정도 즉시 멈춘다.
            Place(from);
            Wield("iron_sword");
            foreach(var list in log.Values) list.Clear();
            yield return Frames(60);
            Require(!gear.Spinning && !Aura() && log.Values.All(l=>l.Count==0),"no hits after changing weapon");
            Wield("greatsword");
            m.Hero.RestoreFull();
            gear.TrySkill(Vector2.right,Time.time);
            yield return Frames(3);
            foreach(var u in log.Keys) Object.Destroy(u.gameObject);
            Require(gear.Spinning,"spin before death");
            m.Hero.TakeDamage(new DamageInfo(null,m.Hero,Faction.Enemy,new TagSet(),1e7f,1,0,1));
            yield return Frames(2);
            Require(m.Hero.IsDead && !gear.Spinning && !Aura(),"death ends the spin");
        }
    }
}
