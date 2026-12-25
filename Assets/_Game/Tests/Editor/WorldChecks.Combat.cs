using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DarkFantasy.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace DarkFantasy.Tests
{
    // 몬스터 공격 동작, 장애물 없는 전투방, 신규 유물 20종 검사
    public static partial class WorldChecks
    {
        // 직업 고블린은 WorldChecks.Goblins, 나머지 변이는 WorldChecks.Variants에서 따로 검사한다.
        static EnemyData[] Monsters()=>AssetDatabase.FindAssets("t:EnemyData",new[]{"Assets/_Game/ScriptableObjects"})
            .Select(AssetDatabase.GUIDToAssetPath).Where(p=>!p.Contains("/Goblins/") && !p.Contains("/Monsters/"))
            .Select(AssetDatabase.LoadAssetAtPath<EnemyData>)
            .Where(d=>d.prefab).OrderBy(d=>d.name).ToArray();

        // 보상 정산에 들어가지 않는 시험용 몬스터
        static EnemyController Foe(EnemyData source,Vector2 at,Health target,Action<EnemyData> edit=null,Transform room=null)
        {
            var data=Object.Instantiate(source);
            data.detectionRange=40;
            data.maxHealth=1e6f;
            edit?.Invoke(data);
            var unit=Object.Instantiate(data.prefab,at,Quaternion.identity,room?room:m.Current.transform);
            Call(unit,"ApplyData",data);
            unit.GetComponent<EnemyAI>().SetTarget(target);
            return unit;
        }

        // 몸이 맞닿지 않으면서 기본 공격이 닿는 거리
        static float Gap(EnemyData kind)=>Mathf.Max(Mathf.Min(1.1f,kind.Reach*.9f),kind.Radius+.41f);

        static void Arena()
        {
            foreach(var r in m.Run.Stage.Rooms) Set(r,"State",RoomState.Cleared);
            m.player.enabled=false;
        }

        static Vector2 middle;
        static int hits;
        static IEnumerator Stand()
        {
            int seed=300;
            while(!StageGenerator.Generate(m.trial,seed,1,3).Rooms.Any(r=>r.Type==RoomType.MiniBoss)) seed++;
            // 여러 몬스터를 늘어놓는 시험장이므로 실제 보스방보다 넓게 만든다.
            float usual=m.bossScale;
            m.bossScale=3;
            Restart(seed,1,3);
            m.bossScale=usual;
            yield return Frames(4);
            Arena();
            var room=m.Run.Stage.Rooms.First(r=>r.Type==RoomType.MiniBoss);
            middle=Origin(room)+Vector2.one*.5f;
            Place(middle);
            yield return Frames(6);
            m.Hero.Damaged-=CountHit;
            m.Hero.Damaged+=CountHit;
        }
        static void CountHit(DamageResult r) { if(r.Info.SourceTeam==Faction.Enemy && !r.Info.IsStatusDamage && r.FinalDamage>0) hits++; }

        static IEnumerator Attacks(int first,int end)
        {
            yield return Stand();
            var hero=m.Hero;
            var kinds=Monsters();
            Require(kinds.Length==13 && kinds.Select(k=>(k.motion,k.weapon,k.attackAngle)).Distinct().Count()>=11,$"{kinds.Length} monsters with their own attack motion");
            foreach(var kind in kinds.Skip(first).Take(end-first))
            {
                hero.RestoreFull();
                hero.Effects.Clear();
                Place(middle);
                // 접촉: 공격을 하지 않는 몬스터와 겹쳐 있어도 피해가 없다.
                var unit=Foe(kind,middle+Vector2.right*.5f,hero);
                var ai=unit.GetComponent<EnemyAI>();
                var view=unit.GetComponent<EnemyAttackView>();
                var body=unit.GetComponentsInChildren<SpriteRenderer>().First(s=>s.name=="Visual");
                ai.enabled=false;
                hits=0;
                for(int i=0;i<60;i++) { Place(middle);yield return null; }
                if(hits>0) throw new Exception("contact damage "+kind.name);
                ai.enabled=true;

                // 사거리 안에 가만히 서 있으면 공격 한 번에 한 번만, 공격 동작의 타격 시점에 맞는다.
                var side=kind.name is "Orc" or "Wraith" or "Boss"?Vector2.left:Vector2.right;
                unit.transform.position=middle-side*Gap(kind);
                Vector3 anchor=default;
                float last=-10,lastHit=-10,drift=0,moved=0,shortest=99;
                int strikes=0,telegraphed=0;
                bool warned=false;
                var was=EnemyState.Idle;
                for(int i=0;i<900 && strikes<3;i++)
                {
                    hits=0;
                    Place(middle);
                    yield return null;
                    hero.RestoreFull();
                    hero.Effects.Clear();
                    if(ai.State!=was)
                    {
                        if(ai.State==EnemyState.Windup) { anchor=unit.transform.position;warned=false; }
                        if(ai.State==EnemyState.Attack && was!=EnemyState.Windup) throw new Exception("attack without windup "+kind.name);
                        was=ai.State;
                    }
                    if(ai.State==EnemyState.Windup)
                    {
                        warned|=view.Telegraphing;
                        if(body.flipX!=(side.x<0)) throw new Exception("not facing "+kind.name);
                    }
                    if(ai.State is EnemyState.Windup or EnemyState.Attack)
                    {
                        drift=Mathf.Max(drift,(unit.transform.position-anchor).magnitude);
                        moved=Mathf.Max(moved,body.transform.localPosition.magnitude+Mathf.Abs(body.transform.localScale.y-1));
                    }
                    if(hits==0) continue;
                    if(hits>1 || !ai.Struck || ai.State is not (EnemyState.Attack or EnemyState.Recovery)) throw new Exception($"hit outside the blow {kind.name} {ai.State} {hits}");
                    if(ai.State==EnemyState.Attack && ai.Progress<ai.Strike.hitPoint-.001f) throw new Exception("early hit "+kind.name);
                    if(lastHit>0) shortest=Mathf.Min(shortest,Time.time-lastHit);
                    lastHit=last=Time.time;
                    strikes++;
                    if(warned) telegraphed++;
                }
                if(strikes<3 || telegraphed<3 || drift>.06f || moved<.1f || shortest<kind.attackCooldown/kind.attackSpeed-.02f)
                    throw new Exception($"{kind.name} strikes {strikes} telegraph {telegraphed} drift {drift} moved {moved} interval {shortest}");

                // 회피: 방향이 고정된 뒤 범위 밖으로, 또는 등 뒤로 빠지면 맞지 않는다.
                foreach(bool behind in new[]{false,true})
                {
                    if(behind && kind.motion!=AttackMotion.Shoot && kind.attackAngle>=300) continue;
                    yield return Until(()=>ai.State==EnemyState.Chase,400,null);
                    unit.transform.position=middle-side*Gap(kind);
                    for(int i=0;i<400 && !(ai.State==EnemyState.Windup && ai.Progress>.68f);i++) { Place(middle);yield return null; }
                    var strike=ai.Strike;
                    var aim=ai.Aim;
                    Vector2 from=unit.transform.position;
                    var escape=behind?from-aim*Mathf.Max(1,kind.Radius+.45f):from+aim*(strike.range+.6f);
                    hits=0;
                    for(int i=0;i<60 && ai.State is EnemyState.Windup or EnemyState.Attack;i++) { Place(escape);yield return null; }
                    if(hits>0) throw new Exception($"dodged but hit {kind.name} behind {behind} strike {strike.title}");
                    Place(middle);
                }

                // 사망: 준비 중이든 휘두르는 중이든 예고와 판정이 즉시 사라진다.
                foreach(var phase in new[]{EnemyState.Windup,EnemyState.Attack})
                {
                    var victim=phase==EnemyState.Windup?unit:Foe(kind,middle-side*Gap(kind),hero);
                    var mind=victim.GetComponent<EnemyAI>();
                    if(phase==EnemyState.Windup) { yield return Until(()=>mind.State==EnemyState.Chase,400,null);victim.transform.position=middle-side*Gap(kind); }
                    for(int i=0;i<400 && !(mind.State==phase && !mind.Struck);i++) { Place(middle);yield return null; }
                    if(mind.State!=phase) throw new Exception("no phase "+phase+" "+kind.name);
                    hits=0;
                    var parts=victim.GetComponent<EnemyAttackView>();
                    victim.Health.TakeDamage(new DamageInfo(null,victim.Health,Faction.Player,new TagSet(),1e9f,1,0,1));
                    if(mind.Strike!=null) throw new Exception("strike survives death");
                    yield return null;
                    if(parts.Telegraphing || parts.Posed) throw new Exception("telegraph survives death "+kind.name);
                    for(int i=0;i<40;i++) { Place(middle);yield return null; }
                    if(hits>0 || victim) throw new Exception("hit after death "+kind.name);
                }
                Debug.Log($"WORLD OK {kind.name} {kind.motion}: hit only at the blow, interval {shortest:0.00}s, body drift {drift:0.000}, dodge and death cancel");
            }

            m.player.enabled=true;
        }

        static IEnumerator Bosses()
        {
            yield return Stand();
            var hero=m.Hero;
            var kinds=Monsters();
            // 빙결도 진행 중인 공격을 취소한다.
            var frozen=Foe(kinds.First(k=>k.name=="Orc"),middle+Vector2.left,hero);
            var cold=frozen.GetComponent<EnemyAI>();
            for(int i=0;i<200 && cold.State!=EnemyState.Windup;i++) { Place(middle);yield return null; }
            hits=0;
            var freeze=ElementEffectResolver.Catalog.Find(ElementTag.Ice);
            frozen.Health.Effects.Apply(freeze,new StatusEffectContext(new DamageInfo(null,frozen.Health,Faction.Player,new TagSet(),1,1,0,1)));
            for(int i=0;i<40;i++) { Place(middle);yield return null; }
            Require(cold.State==EnemyState.Frozen && cold.Strike==null && hits==0,"freeze cancels the attack");
            Object.Destroy(frozen.gameObject);

            // 중간보스의 고유 공격은 시련의 미궁에서도 나오며 범위가 서로 다르다.
            var chief=Foe(kinds.First(k=>k.name=="MiniBoss"),middle+Vector2.left*1.1f,hero);
            var plan=chief.GetComponent<EnemyAI>();
            var seen=new Dictionary<string,StrikeShape>();
            for(int i=0;i<1500 && seen.Count<3;i++)
            {
                Place(middle);
                hero.RestoreFull();
                yield return null;
                if(plan.Strike==null) continue;
                if(seen.TryAdd(plan.Strike.title,plan.Strike.shape)) Debug.Log($"WORLD OK mini boss uses {plan.Strike.title} {plan.Strike.shape} {plan.Strike.range}");
            }
            Require(seen.Values.Distinct().Count()==3,"mini boss: basic, circle and line attacks");
            Object.Destroy(chief.gameObject);

            // 각성 보스의 기존 체력 구간 패턴은 고정한 지점을 때리며, 벗어나면 맞지 않는다.
            var lord=Foe(kinds.First(k=>k.name=="Boss"),middle+Vector2.left*1.7f,hero,d=>d.allowedPhases=7);
            var rage=lord.GetComponent<EnemyAI>();
            lord.Health.TakeDamage(new DamageInfo(null,lord.Health,Faction.Player,new TagSet(),8.5e5f,1,0,1));
            var radii=new HashSet<float>();
            int struck=0,avoided=0;
            for(int i=0;i<2400 && (radii.Count<3 || avoided==0);i++)
            {
                bool flee=radii.Count>=2 && rage.Strike?.shape==StrikeShape.Ground;
                Place(flee?middle+Vector2.right*3:middle);
                hero.RestoreFull();
                hits=0;
                yield return null;
                if(rage.Strike?.shape!=StrikeShape.Ground) continue;
                if(hits>0) struck++;
                if(flee && hits>0) throw new Exception("pattern hits outside its area");
                if(rage.Struck && radii.Add(rage.Strike.range) || rage.Struck && flee) avoided+=flee?1:0;
            }
            Require(lord.Health.Current<3e5f && radii.SetEquals(lord.Data.patternRadius.Select(r=>r*EnemyData.Span)) && struck>0 && avoided>0,"boss keeps its three phase patterns with the slam motion");
            Object.Destroy(lord.gameObject);
            yield return Frames(3);

            // 몬스터별 준비 자세와 타격 순간을 한 화면에 모아 찍는다.
            foreach(bool blow in new[]{false,true})
            {
                Place(middle+new Vector2(0,-11));
                var group=new List<(EnemyController unit,EnemyAI ai,Health dummy)>();
                for(int i=0;i<kinds.Length;i++)
                {
                    var at=middle+new Vector2((i%5-2)*6f,(1-i/5)*5.4f);
                    var dummy=new GameObject("Dummy").AddComponent<Health>();
                    Set(dummy,"Team",Faction.Player);
                    dummy.transform.position=at+new Vector2(i%2==0?Gap(kinds[i]):-Gap(kinds[i]),0);
                    var unit=Foe(kinds[i],at,dummy,d=>{ d.windup=.5f*EnemyData.Pace;d.strikeSeconds=.3f;d.hitPoint=.5f;d.attackSpeed=1;d.specials=Array.Empty<EnemyStrike>(); });
                    group.Add((unit,unit.GetComponent<EnemyAI>(),dummy));
                }
                bool Ready(EnemyAI ai)=>blow?ai.Struck:ai.State==EnemyState.Windup && ai.Progress>.9f;
                for(int i=0;i<200 && !group.All(g=>Ready(g.ai));i++) yield return null;
                if(!group.All(g=>Ready(g.ai))) throw new Exception("group shot");
                Time.timeScale=0;
                yield return Shot(blow?"attack_blow":"attack_ready",8.6f,middle);
                Time.timeScale=1;
                foreach(var g in group) { Object.Destroy(g.unit.gameObject);Object.Destroy(g.dummy.gameObject); }
                yield return Frames(3);
            }
            var big=Foe(kinds.First(k=>k.name=="MiniBoss"),middle+Vector2.left,hero);
            var brain=big.GetComponent<EnemyAI>();
            var shots=new HashSet<string>();
            for(int i=0;i<1500 && shots.Count<4;i++)
            {
                Place(middle);
                hero.RestoreFull();
                yield return null;
                if(brain.Strike==null || brain.Strike.shape==StrikeShape.Arc) continue;
                bool hit=brain.Struck;
                if(!hit && (brain.State!=EnemyState.Windup || brain.Progress<.85f)) continue;
                if(!shots.Add(brain.Strike.shape+(hit?"_blow":"_ready"))) continue;
                Time.timeScale=0;
                yield return Shot("chief_"+brain.Strike.shape+(hit?"_blow":"_ready"),7f,middle);
                Time.timeScale=1;
            }
            Require(shots.Count==4,"mini boss screenshots");
            Object.Destroy(big.gameObject);
            m.player.enabled=true;
            yield return Frames(3);
        }

        // ---------------------------------------------------------------- 장애물 없는 전투방

        static IEnumerator OpenRooms()
        {
            int rooms=0,straight=0;
            for(int seed=500;seed<506;seed++) foreach(int stage in new[]{1,3,5})
            {
                Restart(seed,1+seed%5,stage);
                yield return Frames(2);
                foreach(var c in m.GetComponentsInChildren<RoomController>())
                {
                    var box=(Vector2)c.Room.Cave.half*2;
                    foreach(var hit in Physics2D.OverlapBoxAll(c.transform.position,box,0))
                    {
                        if(hit.isTrigger || hit.GetComponentInParent<Health>() || hit.GetComponentInParent<RoomDoor>()) continue;
                        if(hit.name!="Cave walls") throw new Exception($"blocking object {hit.name} in {c.Room.Type}");
                    }
                    // 생성된 충돌체로도 방 중앙에서 바닥 칸까지 가로막는 외딴 물체가 없는지 확인한다.
                    var cave=c.Room.Cave;
                    if(cave.Islands().Count>0) throw new Exception("rock island");
                    for(int y=1;y<cave.H-1;y++) for(int x=1;x<cave.W-1;x++)
                        if(cave.open[x,y] && Physics2D.OverlapPointAll((Vector2)c.transform.position+cave.Center(x,y)).Any(h=>h.name=="Cave walls")) throw new Exception("collider on floor");
                    rooms++;
                    if(c.Room.Combat) straight++;
                }
            }
            Require(rooms>80 && straight>40,$"{rooms} rooms ({straight} combat) hold no blocking object besides cave walls and doors");
        }

        // ---------------------------------------------------------------- 신규 유물

        static readonly (string id,string title,RelicRarity grade)[] added=
        {
            ("WornScabbard","낡은 검집",RelicRarity.Normal),("ManaShard","마력의 조각",RelicRarity.Normal),
            ("WindFeather","바람의 깃털",RelicRarity.Normal),("SmallLifeStone","작은 생명의 돌",RelicRarity.Normal),
            ("HeartOfFlame","화염의 심장",RelicRarity.Rare),("FrozenCrystal","얼어붙은 수정",RelicRarity.Rare),
            ("LightningRing","번개의 반지",RelicRarity.Rare),("ViperFang","독사의 송곳니",RelicRarity.Rare),
            ("WarriorsOath","전사의 맹세",RelicRarity.Epic),("MageEye","마도사의 눈",RelicRarity.Epic),
            ("StormEmblem","폭풍의 문장",RelicRarity.Epic),("EarthGuardianStone","대지의 수호석",RelicRarity.Epic),
            ("ImmortalHeart","불멸의 심장",RelicRarity.Legendary),("CrownOfRuin","파멸의 왕관",RelicRarity.Legendary),
            ("TimeFragment","시간의 파편",RelicRarity.Legendary),("AbyssalPact","심연의 계약",RelicRarity.Legendary),
            ("AncientDragonHeart","고대 용의 심장",RelicRarity.Special),("ChaosCrystal","혼돈의 결정",RelicRarity.Special),
            ("ShadowLordSeal","그림자 군주의 인장",RelicRarity.Special),("StarBlessing","별의 축복",RelicRarity.Special)
        };

        static IEnumerator Relics()
        {
            Restart(11,1,1);
            yield return Frames(4);
            Arena();
            m.player.enabled=true;
            Fill(0);
            var all=AssetDatabase.FindAssets("t:RelicData",new[]{"Assets/_Game"}).Select(g=>AssetDatabase.LoadAssetAtPath<RelicData>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
            Require(all.Select(r=>r.id).Distinct().Count()==all.Length,$"{all.Length} relic ids unique");
            RelicData Relic(string id)=>all.Single(r=>r.id==id);
            var pool=m.economyData.relics;
            foreach(var (id,title,grade) in added)
            {
                var r=Relic(id);
                if(r.displayName!=title || r.rarity!=grade || !r.icon || r.description.Length<5 || TagCounter.Mask(r.tags)==0 || r.effects.Length==0) throw new Exception("relic data "+id);
                if(pool.Registered.Count(x=>x==r)!=1) throw new Exception("pool "+id);
                bool special=grade==RelicRarity.Special;
                if(pool.Candidates(m.player.Slots,ItemSource.Chest).Contains(r)==special || pool.Candidates(m.player.Slots,ItemSource.Shop).Contains(r)==special ||
                    !pool.Candidates(m.player.Slots,ItemSource.Event).Contains(r)) throw new Exception("source rule "+id);
            }
            Require(added.Length==20 && added.Select(a=>Relic(a.id).icon).Distinct().Count()==20,"20 relics registered with their own icons, special ones only from events");

            // 실제 보상 생성: 등급 비율은 그대로이고 스페셜과 중복은 나오지 않는다.
            var found=new HashSet<string>();
            var rolled=new Dictionary<RelicRarity,int>();
            int drawn=0;
            for(int i=0;i<4000;i++)
            {
                var type=new[]{RoomType.Combat,RoomType.Elite,RoomType.MiniBoss,RoomType.Boss}[i%4];
                var offer=(RewardOffer)Activator.CreateInstance(typeof(RewardOffer),Any,null,new object[]{ItemSource.Chest,m.economyData.Chest(type),"시험",0,0},null);
                Set(offer,"Requested",1);
                var items=(List<SharedItemData>)Call(m.Run.Economy,"Generate",offer);
                foreach(RelicData r in items)
                {
                    if(r.rarity==RelicRarity.Special) throw new Exception("special in chest");
                    found.Add(r.id);
                    if(type==RoomType.Combat) { rolled[r.rarity]=rolled.GetValueOrDefault(r.rarity)+1;drawn++; }
                }
            }
            float Part(RelicRarity g)=>rolled.GetValueOrDefault(g)/(float)drawn;
            Require(added.Where(a=>a.grade!=RelicRarity.Special).All(a=>found.Contains(a.id)),"all 16 normal to legendary relics drop from chests");
            Require(Mathf.Abs(Part(RelicRarity.Normal)-.5f)<.06f && Mathf.Abs(Part(RelicRarity.Rare)-.3f)<.06f && Mathf.Abs(Part(RelicRarity.Epic)-.15f)<.05f && Mathf.Abs(Part(RelicRarity.Legendary)-.05f)<.03f,
                $"combat chest grades {Part(RelicRarity.Normal):P0} {Part(RelicRarity.Rare):P0} {Part(RelicRarity.Epic):P0} {Part(RelicRarity.Legendary):P0}");

            var stats=m.player.Stats;
            var hero=m.Hero;
            var foe=Foe(Monsters().First(k=>k.name=="GoblinData"),m.Body.position+Vector2.right*3,hero,d=>d.defense=0);
            foe.GetComponent<EnemyAI>().enabled=false;
            var weapon=m.player.GetComponent<WeaponController>().Equipped;
            var plain=(SynergyModifiers)Activator.CreateInstance(typeof(SynergyModifiers),Any,null,new object[]{null},null);
            TagSet Tags(AttackTag[] a,params ElementTag[] e)=>new(){attackTags=a,elementTags=e};
            // 시너지를 뺀 피해. 유물 자체의 배율만 비교한다.
            float Hit(ItemData item,TagSet tags,StatusEffectData status=null)=>DamageCalculator.Preview(
                new DamageInfo(m.player.gameObject,foe.Health,Faction.Player,tags,100,1,0,1,status,item:item,snapshot:plain));
            CommonSkillData Skill(string id)=>AssetDatabase.LoadAssetAtPath<CommonSkillData>("Assets/_Game/ScriptableObjects/Skills/"+id+".asset");
            var fireball=Skill("Fireball");
            var slash=Skill("SpinningSlash");
            var catalog=ElementEffectResolver.Catalog;
            StatusEffectInstance Afflict(ElementTag element,int count=1)
            {
                foe.Health.Effects.Clear();
                foe.Health.RestoreFull();
                var data=catalog.Find(element);
                foe.Health.Effects.Apply(data,new StatusEffectContext(new DamageInfo(m.player.gameObject,foe.Health,Faction.Player,new TagSet(),1,1,0,1,snapshot:plain)),count);
                return foe.Health.Effects.Get(data.effectType);
            }
            float Size(CommonSkillData d)
            {
                var s=new SkillEntry(d,m.player);
                return s.Size/CombatRulesData.Reach-(m.player.Synergies.SkillBonus(SynergyEffect.SkillSize,d));
            }
            var physical=new[]{AttackTag.Physical,AttackTag.Melee};
            var magic=new[]{AttackTag.Magic,AttackTag.Ranged};
            var pure=new[]{AttackTag.Magic};
            // 측정 항목. 유물이 없을 때의 값을 기준으로 비율을 잰다.
            var gauges=new Dictionary<string,Func<float>>
            {
                ["weapon"]=()=>Hit(weapon,weapon.tags),
                ["ranged"]=()=>Hit(null,Tags(new[]{AttackTag.Ranged})),
                ["magic"]=()=>Hit(fireball,Tags(pure,ElementTag.NonElemental)),
                ["fire"]=()=>Hit(null,Tags(pure,ElementTag.Fire)),
                ["ice"]=()=>Hit(null,Tags(pure,ElementTag.Ice)),
                ["light"]=()=>Hit(null,Tags(pure,ElementTag.Light)),
                ["dark"]=()=>Hit(null,Tags(pure,ElementTag.Darkness)),
                ["burn"]=()=>{ var s=Afflict(ElementTag.Fire);return 1+s.DamageBonus; },
                ["shock"]=()=>{ var s=Afflict(ElementTag.Lightning);return 1+s.DamageBonus; },
                ["poison"]=()=>{ var s=Afflict(ElementTag.Nature);return 1+s.DamageBonus; },
                ["freeze"]=()=>Afflict(ElementTag.Ice).Remaining,
                ["curse"]=()=>{ Afflict(ElementTag.Darkness);return foe.Health.TotalTakenIncrease; },
                ["health"]=()=>stats.Final.maxHealth,
                ["speed"]=()=>stats.Final.moveSpeed,
                ["cooldown"]=()=>m.player.Cooldown(fireball),
                ["area"]=()=>Size(slash),
                ["magicArea"]=()=>Size(fireball),
                ["shot"]=()=>new SkillEntry(fireball,m.player).Speed,
                ["taken"]=()=>{ hero.RestoreFull();return hero.TakeDamage(new DamageInfo(null,hero,Faction.Enemy,new TagSet(),10,1,0,1)).FinalDamage; },
            };
            Dictionary<string,float> Measure()=>gauges.ToDictionary(g=>g.Key,g=>g.Value());
            var expected=new Dictionary<string,(string,float)[]>
            {
                ["WornScabbard"]=new[]{("weapon",1.05f)},
                ["ManaShard"]=new[]{("magic",1.05f)},
                ["WindFeather"]=new[]{("speed",1.05f)},
                ["SmallLifeStone"]=new[]{("health",1.05f)},
                ["HeartOfFlame"]=new[]{("burn",1.15f)},
                ["FrozenCrystal"]=new[]{("freeze",1.15f)},
                ["LightningRing"]=new[]{("shock",1.15f)},
                ["ViperFang"]=new[]{("poison",1.15f)},
                ["WarriorsOath"]=new[]{("weapon",1.2f)},
                ["MageEye"]=new[]{("magicArea",1.2f)},
                ["StormEmblem"]=new[]{("shot",1.2f),("ranged",1.1f)},
                ["EarthGuardianStone"]=new[]{("health",1.15f),("taken",.95f)},
                ["ImmortalHeart"]=new[]{("health",1.3f)},
                ["CrownOfRuin"]=new[]{("weapon",1.2f),("ranged",1.2f),("magic",1.2f),("fire",1.2f),("ice",1.2f),("light",1.2f),("dark",1.2f)},
                ["TimeFragment"]=new[]{("cooldown",.8f)},
                ["AbyssalPact"]=new[]{("dark",1.3f),("curse",1.2f)},
                ["AncientDragonHeart"]=new[]{("fire",1.4f),("burn",1.2f)},
                ["ChaosCrystal"]=new[]{("fire",1.2f),("ice",1.2f),("light",1.2f),("dark",1.2f),("area",1.15f),("magicArea",1.15f)},
                ["ShadowLordSeal"]=new[]{("dark",1.4f),("curse",1.25f)},
                ["StarBlessing"]=new[]{("light",1.3f),("health",1.2f)},
            };
            var baseline=Measure();
            foreach(var (id,title,grade) in added)
            {
                var r=Relic(id);
                int slot=m.player.Equip(r,ItemSource.Event);
                if(slot<0 || m.player.Equip(r,ItemSource.Event)>=0) throw new Exception("equip or duplicate "+id);
                var on=Measure();
                foreach(var key in gauges.Keys)
                {
                    float want=expected[id].FirstOrDefault(e=>e.Item1==key).Item2;
                    if(want==0) want=1;
                    if(Mathf.Abs(on[key]/baseline[key]-want)>.004f) throw new Exception($"{id} {key}: {on[key]/baseline[key]:0.000} expected {want}");
                }
                // 보관 슬롯으로 옮기면 꺼지고, 되돌리면 켜지고, 버리면 즉시 사라진다.
                if(!m.player.Slots.Move(slot,20)) throw new Exception("move "+id);
                var stored=Measure();
                if(gauges.Keys.Any(k=>Mathf.Abs(stored[k]-baseline[k])>.004f*baseline[k])) throw new Exception("works from storage "+id);
                m.player.Slots.Move(20,slot);
                if(expected[id].Any(e=>Mathf.Abs(gauges[e.Item1]()/baseline[e.Item1]-e.Item2)>.004f)) throw new Exception("re-equip "+id);
                m.player.Unequip(slot);
                var off=Measure();
                if(gauges.Keys.Any(k=>Mathf.Abs(off[k]-baseline[k])>.004f*baseline[k])) throw new Exception("effect remains "+id);
                Debug.Log($"WORLD OK relic {title}: "+string.Join(", ",expected[id].Select(e=>$"{e.Item1} x{e.Item2}")));
            }

            // 기존 유물과의 중첩
            m.player.Equip(Relic("SandsOfTime"));
            m.player.Equip(Relic("TimeFragment"));
            Require(Mathf.Abs(gauges["cooldown"]()/baseline["cooldown"]-.7f)<.004f,"cooldown 10% + 20%");
            m.player.Equip(Relic("SteelHeart"));
            m.player.Equip(Relic("ImmortalHeart"));
            m.player.Equip(Relic("SmallLifeStone"));
            Require(Mathf.Abs(stats.Final.maxHealth-(baseline["health"]+20)*1.35f)<.01f,"flat health first, then 30% + 5%");
            Fill(0);
            m.player.Equip(Relic("HeartOfFlame"));
            m.player.Equip(Relic("AncientDragonHeart"),ItemSource.Event);
            Require(Mathf.Abs(gauges["burn"]()-1.35f)<.004f && m.player.Synergies.Tags.Count(ElementTag.Fire)==2 && m.player.Synergies.Active.Any(s=>s.elemental && s.element==ElementTag.Fire),"burn 15% + 20%, fire synergy counts both");

            // 실제 화상 틱: 장착 중에만 늘고 해제하면 다음 틱부터 원래 값이다.
            Fill(0);
            float tick=0;
            void Watch(DamageResult r) { if(r.Info.IsStatusDamage) tick=r.FinalDamage; }
            foe.Health.Damaged+=Watch;
            m.player.enabled=false;
            Place(m.Body.position);
            // 화상은 틱마다 중첩을 하나씩 태우므로 세 번 잴 만큼 쌓아 둔다.
            Afflict(ElementTag.Fire,10);
            yield return Until(()=>tick>0,90,null);
            float normal=tick;
            m.player.Equip(Relic("HeartOfFlame"));
            tick=0;
            yield return Until(()=>tick>0,90,null);
            float boosted=tick;
            Fill(0);
            tick=0;
            yield return Until(()=>tick>0,90,null);
            Require(Mathf.Abs(boosted/normal-1.15f)<.01f && Mathf.Abs(tick-normal)<.001f,$"burn ticks {normal} -> {boosted} -> {tick}");
            foe.Health.Damaged-=Watch;
            Object.Destroy(foe.gameObject);
            m.player.enabled=true;

            // 가방: 아이콘 표시와 클릭 정보
            foreach(var (id,_,_) in added.Take(18)) m.player.Equip(Relic(id),ItemSource.Event);
            Require(m.player.Slots.Used==18,"18 relics share the common slots");
            var view=Object.FindAnyObjectByType<InventoryBagView>();
            yield return Tap(Key.E);
            for(int i=0;i<18;i++)
            {
                var r=m.player.Slots[i].Relic.Data;
                yield return Tap(ScreenOf(view.slots[i]));
                string text=string.Join("\n",Read<RectTransform>(view,"popup").GetComponentsInChildren<Text>().Select(t=>t.text));
                if(!text.Contains(r.displayName) || !text.Contains(ItemStyleData.NameOf(r.rarity)) || !text.Contains(r.description) || !text.Contains((string)typeof(InventoryBagView).GetMethod("Tags",Any).Invoke(null,new object[]{r})))
                    throw new Exception("popup "+r.id+"\n"+text);
                if(i is 0 or 10 or 16) yield return Shot("relic_popup"+i);
                pointer=default;
                yield return Tap(Key.Escape);
                if(bag.Hidden) yield return Tap(Key.E);
            }
            Require(true,"popup shows name, grade, effect and tags for 18 relics");
            if(!bag.Hidden) yield return Tap(Key.E);
            Fill(0);
            yield return Frames(3);
        }

        // 자동 시전 목록에 넣지 않고 범위와 속도만 읽는 스킬
        sealed class SkillEntry
        {
            readonly SkillInstance skill;
            public SkillEntry(CommonSkillData data,SkillController owner)
            {
                skill=(SkillInstance)Activator.CreateInstance(typeof(SkillInstance),Any,null,new object[]{data,owner,-1},null);
                Call(skill,"Activate");
            }
            public float Size=>skill.Size;
            public float Speed=>skill.ProjectileSpeed;
        }
    }
}
