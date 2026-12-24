using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DarkFantasy.Data;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DarkFantasy.Tests
{
    // 시너지 14종의 단계 표와 피해 계산식을 실제 에셋과 실제 계산기로 확인한다. 플레이 모드가 필요 없다.
    public static class SynergyChecks
    {
        const BindingFlags Any=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
        const string Folder="Assets/_Game/ScriptableObjects/";
        [MenuItem("Tools/Dark Fantasy/Check Synergies")]
        public static void Check()=>Debug.Log(Run());
        static void Require(bool value,string label) { if(!value) throw new InvalidOperationException(label); }
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<=Mathf.Max(.0005f,Mathf.Abs(b)*.00001f);
        static object Call(object o,string name,params object[] args)=>o.GetType().GetMethods(Any).First(m=>m.Name==name && m.GetParameters().Length==args.Length).Invoke(o,args);
        static SynergyData Syn(string id)=>AssetDatabase.LoadAssetAtPath<SynergyData>(Folder+"Synergies/"+id+".asset");
        static StatusEffectData Status(string id)=>AssetDatabase.LoadAssetAtPath<StatusEffectData>(Folder+"StatusEffects/"+id+".asset");

        // 지정한 시너지만 켠 보정 묶음
        static SynergyModifiers Mods(params (string id,int tier)[] on)
        {
            var mods=(SynergyModifiers)Activator.CreateInstance(typeof(SynergyModifiers),Any,null,new object[]{null},null);
            foreach(var (id,tier) in on)
            {
                var data=Syn(id);
                Call(mods,"Replace",data,null,data.tiers.Single(t=>t.tier==tier));
            }
            return mods;
        }
        static TagSet Tags(AttackTag[] attack,params ElementTag[] element)=>new(){attackTags=attack,elementTags=element};
        static float Hit(SynergyModifiers mods,ItemData item,TagSet tags,StatusEffectData status=null,float curse=0,float defense=0,float power=100,float multiplier=1)
            => DamageCalculator.Calculate(new DamageInfo(null,null,Faction.Player,tags,power,multiplier,0,1,status,item:item,snapshot:mods),defense,0,curse).FinalDamage;
        static StatusEffectInstance Afflict(string status,SynergyModifiers mods,int count)
        {
            var data=Status(status);
            var effect=(StatusEffectInstance)Activator.CreateInstance(typeof(StatusEffectInstance),Any,null,new object[]{data,null},null);
            Call(effect,"Add",new StatusEffectContext(new DamageInfo(null,null,Faction.Player,new TagSet(),1,1,0,1,snapshot:mods)),count);
            return effect;
        }

        public static string Run()
        {
            string[] elements={"NonElemental","Fire","Water","Ice","Lightning","Wind","Earth","Nature","Light","Darkness"},attacks={"Physical","Magic","Melee","Ranged"};
            foreach(var id in elements.Concat(attacks))
            {
                var data=Syn(id);
                bool elemental=elements.Contains(id);
                Require(data.elemental==elemental && (data.At(0)!=null)==elemental && data.tiers.Length==(elemental?11:10),"0단계 "+id);
                for(int tags=0;tags<=30;tags++)
                {
                    int want=Mathf.Min(10,tags/2);
                    var tier=data.At(tags);
                    Require(want==0 && !elemental?tier==null:tier!=null && tier.tier==want && tier.required==want*2,$"단계 {id} {tags}개");
                }
                Require(data.Next(20)==null && data.Next(0).required==2,"다음 단계 "+id);
            }

            // 같은 스킬은 한 번만, 서로 다른 스킬은 각각 센다.
            var pool=AssetDatabase.LoadAssetAtPath<SkillPool>(Folder+"Skills/TestSkillPool.asset").Registered;
            var counter=new TagCounter();
            var fires=pool.Where(s=>s.tags.elementTags.Contains(ElementTag.Fire)).ToArray();
            Call(counter,"Recount",(IEnumerable<ItemData>)new ItemData[]{fires[0],fires[0],fires[0],fires[1]});
            Require(counter.Count(ElementTag.Fire)==2,"동일 스킬 중복 집계");
            // 유물은 태그 수와 별개로 단계를 올리고, 빼면 되돌아가며, 10단계를 넘지 않는다.
            var charm=ScriptableObject.CreateInstance<RelicData>();
            charm.synergyTiers=new[]{new SynergyTierBonus{synergy=Syn("Fire"),tiers=1},new SynergyTierBonus{synergy=Syn("Physical"),tiers=2}};
            Call(counter,"Change",charm,true);
            int fireKey=TagCounter.Key(ElementTag.Fire),bodyKey=TagCounter.Key(AttackTag.Physical);
            Require(counter.Count(fireKey)==2 && Syn("Fire").At(2,counter.Raised(fireKey)).tier==2 && Syn("Physical").At(0,counter.Raised(bodyKey)).tier==2 &&
                Syn("Fire").At(16,2).tier==10 && Syn("Fire").At(20,3).tier==10 && Syn("Fire").At(0,1).tier==1,"유물 단계 상승");
            Call(counter,"Change",charm,false);
            Require(counter.Raised(fireKey)==0 && counter.Raised(bodyKey)==0,"유물 해제");
            Object.DestroyImmediate(charm);
            // 유물의 심장: 태그 없이 14개 시너지를 모두 2단계 올린다.
            var heart=AssetDatabase.LoadAssetAtPath<RelicData>(Folder+"Relics/HeartOfRelics.asset");
            Require(heart && heart.icon && heart.rarity==RelicRarity.Legendary && heart.allSynergyTiers==2 && TagCounter.Mask(heart.tags)==0 &&
                AssetDatabase.LoadAssetAtPath<RelicPool>(Folder+"Relics/TestRelicPool.asset").Registered.Count(r=>r==heart)==1,"유물의 심장 등록");
            Call(counter,"Change",heart,true);
            Require(Enumerable.Range(0,TagCounter.Kinds).All(k=>counter.Raised(k)==2),"모든 시너지 상승");
            Call(counter,"Change",heart,false);
            Require(Enumerable.Range(0,TagCounter.Kinds).All(k=>counter.Raised(k)==0),"유물의 심장 해제");
            // 레어 룬: 시너지마다 하나씩 있고 자기 시너지만 1단계 올린다.
            var registered=AssetDatabase.LoadAssetAtPath<RelicPool>(Folder+"Relics/TestRelicPool.asset").Registered;
            var runes=registered.Where(r=>r.id.StartsWith("Rune")).ToArray();
            Require(runes.Length==TagCounter.Kinds && runes.Select(r=>r.icon).Distinct().Count()==TagCounter.Kinds && runes.All(r=>r.icon && r.rarity==RelicRarity.Rare && r.synergyTiers.Length==1),"룬 등록");
            Require(runes.Select(r=>r.synergyTiers[0].synergy.Key).Distinct().Count()==TagCounter.Kinds,"룬 시너지 종류");
            foreach(var rune in runes)
            {
                var target=rune.synergyTiers[0].synergy;
                Call(counter,"Change",rune,true);
                Require(rune.displayName==(rune.id=="RuneNonElemental"?"무":target.displayName)+"의 룬" && Enumerable.Range(0,TagCounter.Kinds).All(k=>counter.Raised(k)==(k==target.Key?1:0)),"룬 효과 "+rune.id);
                Call(counter,"Change",rune,false);
                Require(counter.Raised(target.Key)==0,"룬 해제 "+rune.id);
            }
            Require(EquipmentRules.SharedSlotCount==15 && EquipmentRules.StorageCount==10,"장착 슬롯");

            var weapon=AssetDatabase.LoadAssetAtPath<WeaponData>(Folder+"Weapons/IronSword.asset");
            var magicSkill=pool.First(s=>s.tags.attackTags.Contains(AttackTag.Magic));
            TagSet physical=Tags(new[]{AttackTag.Physical}),magic=Tags(new[]{AttackTag.Magic}),melee=Tags(new[]{AttackTag.Melee}),ranged=Tags(new[]{AttackTag.Ranged});
            var fire=Tags(new[]{AttackTag.Magic},ElementTag.Fire);

            // 단계별 표
            float[] basic={1.1f,1.25f,1.45f,1.7f,2,2.5f,3,3.7f,4.5f,5.2f,6},wind={1.05f,1.08f,1.11f,1.14f,1.17f,1.2f,1.24f,1.28f,1.33f,1.4f,1.5f},
                spread={1.5f,1.85f,2.2f,2.55f,2.9f,3.25f,3.6f,3.95f,4.3f,4.65f,5},
                earth={.05f,.1f,.15f,.2f,.25f,.3f,.35f,.4f,.45f,.5f,.6f},glow={.1f,.2f,.3f,.4f,.5f,.6f,.7f,.8f,.9f,1,2};
            int[] shots={0,1,1,2,2,3,3,4,4,5,6},caps={50,100,200,300,400,500,600,700,800,900,1000};
            foreach(var (id,amount) in new[]{("Burn",100),("Poison",100),("Freeze",100),("Shock",150),("Pressure",150)})
                Require(Status(id).amount==amount && Status(id).sharedCap,"중첩당 피해 "+id);
            for(int t=0;t<=10;t++)
            {
                Require(Near(Hit(Mods(("NonElemental",t)),weapon,weapon.tags),100*basic[t]) && Near(Hit(Mods(("NonElemental",t)),magicSkill,magic),100),"무속성 "+t);
                Require(Near(Hit(Mods(("Wind",t)),magicSkill,fire),100*wind[t]) && Near(Hit(Mods(("Wind",t)),magicSkill,magic),100) &&
                    Near(1+Mods(("Wind",t)).Value(SynergyEffect.SpreadRadius),spread[t]),"바람 "+t);
                Require(Near(Hit(Mods(("Light",t)),magicSkill,magic),100*(1+glow[t])),"빛 "+t);

                var burn=Afflict("Burn",Mods(("Fire",t)),5000);
                Require(burn.Stacks==caps[t] && burn.DamageBonus==0 && burn.TickStacks==Mathf.CeilToInt(caps[t]/20f) && burn.Interval==.2f,"화상 "+t);
                var poison=Afflict("Poison",Mods(("Nature",t)),5000);
                Require(poison.Stacks==caps[t] && poison.DamageBonus==0 && poison.TickStacks==caps[t]/10 && Near(poison.Interval,1-.05f*t),"독 "+t);
                var water=Afflict("Pressure",Mods(("Water",t)),5000);
                Require(water.Stacks==caps[t] && water.DamageBonus==0 && water.Duration==5,"수압 "+t);
                var frost=Afflict("Freeze",Mods(("Ice",t)),5000);
                Require(frost.Stacks==caps[t] && frost.DamageBonus==0 && Near(frost.Duration,1+.2f*t),"빙결 "+t);
                var bolt=Afflict("Shock",Mods(("Lightning",t)),5000);
                Require(bolt.Stacks==caps[t] && bolt.DamageBonus==0 && bolt.Remaining>1e9f,"감전 "+t);
                Require(Near(Status("Collapse").amount+Afflict("Collapse",Mods(("Earth",t)),1).Bonus(SynergyEffect.CollapseRate),earth[t]),"땅 "+t);
                Require(Near(Status("Curse").amount+Afflict("Curse",Mods(("Darkness",t)),1).Bonus(SynergyEffect.CurseRate),glow[t]),"어둠 "+t);
                if(t==0) continue;
                // 공격력은 공격력 부분에, 치명타 확률은 물리 공격에 더한다.
                Require(Near(Hit(Mods(("Physical",t)),weapon,physical),100*(1+.2f*t)) &&
                    Near(DamageCalculator.CriticalChance(new DamageInfo(null,null,Faction.Player,physical,1,1,.05f,1,item:weapon,snapshot:Mods(("Physical",t)))),.05f+.05f*t),"물리 "+t);
                Require(Near(Hit(Mods(("Magic",t)),magicSkill,magic),100*(1+.1f*t)) && Near(Mods(("Magic",t)).Value(SynergyEffect.SkillSize,EffectScope.Skill,TagCounter.Mask(magic)),.2f*t),"마법 "+t);
                Require(Near(Hit(Mods(("Melee",t)),weapon,melee),100*(1+.1f*t)) &&
                    Near(Hit(Mods(("Melee",t)),weapon,melee,defense:100),100*(1+.1f*t)*100/(100+100*(1-.02f*t))),"근접 "+t);
                Require(Near(Hit(Mods(("Ranged",t)),magicSkill,ranged),100*(1+.1f*t)) &&
                    Mods(("Ranged",t)).Value(SynergyEffect.ExtraShots,EffectScope.Skill,TagCounter.Mask(ranged))==shots[t],"원거리 "+t);
            }

            // 10단계 최대 중첩 폭발. 상태이상 피해는 데이터에서 고른 보정만 받는다.
            var everything=Mods(elements.Concat(attacks).Select(id=>(id,10)).ToArray());
            foreach(var (id,want) in new[]{("Pressure",150000f),("Freeze",100000f),("Shock",150000f)})
            {
                var effect=Afflict(id,everything,5000);
                Require(Near(Hit(everything,null,fire,effect.Data,power:effect.Data.amount*effect.Stacks,multiplier:1+effect.DamageBonus),want),"최대 폭발 "+id);
            }
            var copy=Object.Instantiate(Status("Pressure"));
            foreach(var (flag,want) in new[]{(StatusBonus.None,100f),(StatusBonus.Curse,150),(StatusBonus.Light,300),(StatusBonus.Element,150),(StatusBonus.Basic,600),(StatusBonus.Element|StatusBonus.Light|StatusBonus.Curse,525)})
            {
                copy.bonuses=flag;
                Require(Near(Hit(everything,null,fire,copy,curse:.5f),want),"상태이상 보정 "+flag);
            }
            Object.DestroyImmediate(copy);

            // 빛과 어둠은 더하고, 나머지 종류는 서로 곱한다.
            Require(Near(Hit(Mods(("Light",10)),magicSkill,magic,curse:2),500),"빛과 어둠 5배");
            Require(Near(Hit(Mods(("Light",10),("Wind",10)),magicSkill,fire,curse:2),750),"바람은 곱연산");
            Require(Near(Hit(Mods(("NonElemental",10),("Melee",10),("Light",10)),weapon,melee),100*6*2*3),"근접은 곱연산");
            Require(Near(Hit(Mods(("Magic",10),("Ranged",10)),magicSkill,Tags(new[]{AttackTag.Magic,AttackTag.Ranged})),400),"원거리는 곱연산");

            var rules=ScriptableObject.CreateInstance<CombatRulesData>();
            Require(rules.Round(10.5f,Faction.Enemy)==11 && rules.Round(.2f,Faction.Enemy)==1 && rules.Round(0,Faction.Enemy)==0 && rules.Round(10.4f,Faction.Player)==10.4f && rules.Round(1500000,Faction.Enemy)==1500000,"정수 변환");
            Object.DestroyImmediate(rules);
            foreach(var id in new[]{"FoeBurn","FoePoison","FoeCollapse","FoeCurse"}) Require(Status(id).consumeRate==0,"몬스터가 거는 값 "+id);
            return "PASS 14 synergies x 11 tiers, tag counting, stack caps, explosions 150k/100k/150k, damage order, rounding";
        }
    }
}
