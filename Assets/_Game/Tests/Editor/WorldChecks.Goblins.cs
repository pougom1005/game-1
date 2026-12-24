using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DarkFantasy.Data;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DarkFantasy.Tests
{
    // 고블린 직업 6종과 정예의 데이터, 등장, 공격, 이동 검사
    public static partial class WorldChecks
    {
        static readonly string[] jobs={"Warrior","Archer","Mage","Assassin","Guard","Berserker"};
        static EnemyData Job(string name,bool elite)=>AssetDatabase.LoadAssetAtPath<EnemyData>($"Assets/_Game/ScriptableObjects/Goblins/Goblin{name}{(elite?"Elite":"")}.asset");

        static IEnumerator Jobs()
        {
            var required=new Dictionary<string,string[]>
            {
                ["Warrior"]=new[]{"기본 베기","돌진 베기","2연타"},["Archer"]=new[]{"조준 사격","3연발","부채꼴 화살"},
                ["Mage"]=new[]{"마법탄","폭발 마법진","순간이동"},["Assassin"]=new[]{"기습 돌진","3연속 베기","회피 후 반격"},
                ["Guard"]=new[]{"방패 밀치기","방어 자세","반격"},["Berserker"]=new[]{"도끼 강타","회전 공격"}
            };
            var pictures=new List<Sprite>();
            foreach(var name in jobs)
            {
                var plain=Job(name,false);
                var elite=Job(name,true);
                string[] Titles(EnemyData d)=>d.specials.Select(s=>s.title).Prepend(d.BasicStrike().title).ToArray();
                if(required[name].Except(Titles(plain)).Any()) throw new Exception("patterns "+name+" "+string.Join(",",Titles(plain)));
                if(name=="Berserker" && (plain.rageBelow!=.3f || elite.rageBelow!=.3f)) throw new Exception("rage threshold");
                if(elite.specials.Length!=plain.specials.Length+1 || Titles(plain).Except(Titles(elite)).Any()) throw new Exception("elite pattern "+name);
                if(plain.Size!=1 || elite.Size!=2 || plain.maxHealth!=elite.maxHealth || elite.aura.a<=0 || plain.aura.a>0) throw new Exception("elite data "+name);
                if(plain.baseExperience!=20 || plain.baseGold!=5 || elite.baseExperience!=100 || elite.baseGold!=100) throw new Exception("rewards "+name);
                foreach(var d in new[]{plain,elite})
                {
                    if(!d.prefab || !d.weapon || !d.armed || d.icon!=d.sprite || d.id.Length==0 || d.description.Length<5) throw new Exception("references "+d.name);
                    if(d.Ranged && !d.projectile || d.Ranged!=(name is "Archer" or "Mage")) throw new Exception("ranged "+d.name);
                    pictures.AddRange(new[]{d.sprite,d.windupPose,d.strikePose});
                }
            }
            Require(pictures.All(p=>p) && pictures.Distinct().Count()==36,"6 jobs and 6 elites: 36 own pictures, required patterns, one extra elite pattern each");

            yield return Stand();
            var hero=m.Hero;
            // 모습 확인용 화면. 윗줄은 일반, 아랫줄은 정예다.
            var units=new List<EnemyController>();
            for(int i=0;i<12;i++)
            {
                var kind=Job(jobs[i%6],i>=6);
                var unit=Foe(kind,middle+new Vector2((i%6-2.5f)*3.2f,i<6?2.6f:-1.4f),hero);
                unit.GetComponent<EnemyAI>().enabled=false;
                units.Add(unit);
                var body=unit.GetComponentsInChildren<SpriteRenderer>().First(s=>s.name=="Visual");
                var half=kind.sprite.bounds.extents*kind.VisualScale;
                float ratio=unit.GetComponent<CircleCollider2D>().radius/Mathf.Min(half.x,half.y);
                if(body.transform.localScale!=Vector3.one*(i<6?1:2) || ratio<.5f || ratio>1.05f) throw new Exception($"size {kind.name} {ratio}");
            }
            Place(middle+Vector2.down*5);
            yield return Frames(20);
            if(units.Any(u=>!u.GetComponent<EnemyAttackView>().Holding)) throw new Exception("idle weapon");
            if(units.Where((u,i)=>i%6==4).Any(u=>!u.GetComponent<EnemyAttackView>().Shielded)) throw new Exception("idle shield");
            if(units.Where((u,i)=>i>=6).Any(u=>!u.GetComponent<EnemyAura>().Shown)) throw new Exception("elite aura");
            if(units.Take(6).Any(u=>u.TryGetComponent<EnemyAura>(out var a) && a.Shown)) throw new Exception("aura on normal");
            yield return Shot("goblins",5f,middle);
            foreach(var u in units) Object.Destroy(u.gameObject);
            Require(true,"every job carries its weapon while idle, elites are twice as large and show an aura");
            m.player.enabled=true;
            yield return Frames(3);
        }

        static IEnumerator JobSpawns()
        {
            var rules=DungeonDifficultyData.Load();
            var race=Race("Goblin");
            Require(race.variants.Length==6 && race.basic.elite && jobs.All(j=>race.variants.Any(g=>g.enemy==Job(j,false) && g.elite==Job(j,true))),"goblin race holds every job with its elite");
            // 비중이 실제 확률이 되고, 0으로 두면 나오지 않는다.
            var rng=new System.Random(5);
            var trial=Object.Instantiate(race);
            trial.variants[2].weight=0;
            var general=Theme("NonElemental");
            var drawn=new Dictionary<EnemyData,int>();
            for(int i=0;i<20000;i++) { var d=trial.Draw(general,rules,rng).enemy;drawn[d]=drawn.GetValueOrDefault(d)+1; }
            float total=trial.variants.Sum(t=>t.weight);
            Require(!drawn.ContainsKey(trial.variants[2].enemy) && Mathf.Abs(drawn[trial.basic.enemy]/20000f-.7f)<.015f &&
                trial.variants.Where(t=>t.weight>0).All(t=>Mathf.Abs(drawn[t.enemy]/20000f-.3f*t.weight/total)<.015f),"weights in the data set the odds");
            Object.Destroy(trial);

            // 방 편성만 많이 뽑아 원거리 비율과 직업 섞임을 본다.
            Restart(900,1,1);
            yield return Frames(2);
            var host=m.GetComponentsInChildren<RoomController>().First(r=>r.Room.Combat);
            int squads=0,mixed=0,most=0;
            var seen=new HashSet<string>();
            var plain=m.Run.Balance.monsters[0];
            for(int i=0;i<4000;i++)
            {
                int count=RoomController.Count(RoomType.Combat,rng.Next(88,105),rules,rng);
                var roster=new EnemyData[count];
                var squad=(EnemyRaceData)Call(host,"Squad",rng);
                for(int k=0;k<count;k++) roster[k]=(EnemyData)Call(host,"Pick",plain,rng,roster,squad,false);
                int ranged=roster.Count(r=>r.Ranged);
                if(count<4 || count>9 || ranged>rules.RangedLimit(count) || ranged>3) throw new Exception($"roster {count} ranged {ranged}");
                most=Mathf.Max(most,ranged);
                var kinds=roster.Where(r=>r.id.StartsWith("goblin")).Select(r=>r.name).ToArray();
                seen.UnionWith(kinds);
                if(!squad) continue;
                squads++;
                if(kinds.Length!=count) throw new Exception("squad holds others");
                if(kinds.Distinct().Count()>1) mixed++;
            }
            Require(jobs.All(j=>seen.Contains("Goblin"+j)) && Mathf.Abs(squads/4000f-race.squad)<.04f && mixed>squads*.6f,
                $"4000 rosters of 4-9: {squads} goblin squads, {mixed} with mixed jobs, never more than {most} ranged");

            // 실제 방에 생성된 개체의 체력 배율, 크기, 위치를 확인한다.
            var met=new Dictionary<string,int>();
            for(int seed=900;seed<924;seed++)
            {
                int stage=1+seed%2*1,floor=1+seed%5;
                Restart(seed,floor,stage);
                yield return Frames(2);
                m.player.enabled=false;
                foreach(var room in m.Run.Stage.Rooms.Where(r=>r.Type is RoomType.Elite or RoomType.Combat).OrderBy(r=>r.Type==RoomType.Elite?0:1).Take(3))
                {
                    var dir=(Vector2)(room.Links[0].Cell-room.Cell);
                    Place(Origin(room)+Vector2.Scale(dir,(Vector2)room.Cave.half-Vector2.one*4.5f)+Vector2.one*.5f);
                    yield return Until(()=>room.State==RoomState.InCombat && Enemies().Length>0 && m.Current.Spawner.Remaining==Enemies().Length,120,null);
                    var units=Enemies();
                    if(units.Length<3 || units.Length>6) throw new Exception("count "+units.Length);
                    foreach(var u in units)
                    {
                        if(Physics2D.OverlapCircleAll(u.transform.position,u.Data.Radius-.02f).Any(h=>!h.isTrigger && h.gameObject!=u.gameObject && h.name!="Player")) throw new Exception("spawn overlap "+u.Data.id);
                        var origin=jobs.SelectMany(j=>new[]{Job(j,false),Job(j,true)}).FirstOrDefault(d=>d.id==u.Data.id);
                        if(!origin) continue;
                        bool elite=origin.rank==EnemyRank.Elite;
                        var row=rules.ranks[m.Run.Tier];
                        float once=Mathf.Round((float)Math.Round(origin.maxHealth*Math.Pow(rules.healthGrowth,floor-1)*row.health,MidpointRounding.AwayFromZero)*(elite?25:7.5f));
                        if(u.Health.Maximum!=once || u.Size!=(elite?2:1) || elite!=(room.Type==RoomType.Elite && u==units.OrderByDescending(x=>x.Size).First())) throw new Exception($"{u.Data.id} health {u.Health.Maximum} expected {once} size {u.Size}");
                        met[origin.name]=met.GetValueOrDefault(origin.name)+1;
                    }
                    for(int i=0;i<200 && !room.Cleared;i++) { m.Hero.RestoreFull();Slay();yield return null; }
                    yield return Settle();
                }
                m.player.enabled=true;
            }
            Require(met.Keys.Any(k=>k.EndsWith("Elite")) && jobs.Count(j=>met.ContainsKey("Goblin"+j))>=5,"spawned with health x3 and elite x5 applied once: "+string.Join(" ",met.Select(p=>p.Key+" "+p.Value)));
        }

        // 모든 패턴이 예고 뒤에만 맞고, 같은 편은 다치지 않으며, 한 공격만 되풀이하지 않는다.
        static IEnumerator JobAttacks(bool elite)=>Patterns(jobs.Select(j=>Job(j,elite)).ToArray());
        static IEnumerator Patterns(EnemyData[] kinds)
        {
            yield return Stand();
            var hero=m.Hero;
            foreach(var kind in kinds)
            {
                bool elite=kind.rank==EnemyRank.Elite;
                int idle=kind.specials.Count(s=>s.Harmless)+(kind.rageBelow>0?1:0);
                hero.RestoreFull();
                Place(middle);
                var unit=Foe(kind,middle+Vector2.right*3,hero);
                // 바로 옆에 같은 편을 세워 둔다.
                var ally=Foe(kind,middle+Vector2.up*(kind.Radius+.5f),hero);
                ally.GetComponent<EnemyAI>().enabled=false;
                var ai=unit.GetComponent<EnemyAI>();
                var view=unit.GetComponent<EnemyAttackView>();
                var pool=kind.specials.Select(s=>s.title).Append(kind.BasicStrike().title).ToList();
                if(kind.rageBelow>0) pool.Add("광폭화");
                var used=new Dictionary<string,int>();
                var landed=new HashSet<string>();
                var shots=new HashSet<string>();
                var order=new List<string>();
                var last=new Dictionary<string,float>();
                EnemyStrike now=null;
                int blow=-1,taken=0,repeats=0,runs=0;
                bool warned=false,struck=false;
                int step=0,due=0;
                float allyHealth=ally.Health.Current;
                for(int i=0;i<7000 && (used.Count<pool.Count || order.Count<16 || landed.Count<pool.Count-idle);i++)
                {
                    // 가까운 곳과 먼 곳을 번갈아 서서 거리 조건이 다른 공격을 모두 끌어낸다.
                    // 거리를 벌리는 몬스터가 물러나기 전에 고르도록, 공격이 준비되는 순간에 옮긴다.
                    if(ai.State==EnemyState.Chase && i>=due && Time.time>=Read<float>(ai,"nextAttack")-.04f)
                    {
                        float away=step%3==0?1.2f+kind.Radius:step%3==1?2.8f+(elite?.6f:0):4.5f;
                        step++;due=i+60;
                        unit.transform.position=middle+(Vector2)EnemyTurn(i*37)*away;
                    }
                    if(i%45==0) unit.Health.TakeDamage(new DamageInfo(m.player.gameObject,unit.Health,Faction.Player,new TagSet(),10,1,0,1));
                    // 장판은 따로 검사하므로 여기서는 치워 공격 한 번의 판정만 센다.
                    foreach(var zone in Object.FindObjectsByType<EnemyPool>()) Object.DestroyImmediate(zone.gameObject);
                    if(kind.rageBelow>0 && i==1500) unit.Health.TakeDamage(new DamageInfo(null,unit.Health,Faction.Player,new TagSet(),7.5e5f,1,0,1));
                    hits=0;
                    Place(middle);
                    yield return null;
                    hero.RestoreFull();
                    hero.Effects.Clear();
                    if(hits>1) throw new Exception("double hit "+kind.name);
                    if(ai.Strike!=null && (ai.Strike!=now || ai.Blow!=blow))
                    {
                        if(ai.State!=EnemyState.Windup) throw new Exception($"no windup {kind.name} {ai.Strike.title}");
                        if(ai.Strike!=now)
                        {
                            string title=ai.Strike.title;
                            used[title]=used.GetValueOrDefault(title)+1;
                            if(order.Count>0) { runs++;if(order[^1]==title) repeats++; }
                            order.Add(title);
                            // 고유 공격은 각자의 재사용 시간이 지나야 다시 쓴다.
                            var own=kind.specials.FirstOrDefault(s=>s.title==title);
                            if(own!=null && last.TryGetValue(title,out var at) && Time.time-at<own.cooldown/(kind.attackSpeed*(ai.Raged?kind.rageHaste:1))-.05f) throw new Exception($"cooldown {kind.name} {title} {Time.time-at}");
                        }
                        now=ai.Strike;blow=ai.Blow;warned=struck=false;
                    }
                    if(ai.State==EnemyState.Windup && ai.Strike!=null)
                    {
                        if(now.Harmless && view.Telegraphing) throw new Exception("warning without damage "+now.title);
                        if(view.Telegraphing)
                        {
                            var c=view.WarningColor;
                            if(c.r<.9f || c.g>.2f || c.b>.2f || view.Warnings!=now.Spread) throw new Exception($"warning {kind.name} {now.title} {c} {view.Warnings}");
                            warned=true;
                        }
                        if(ai.Progress>.85f && now.Blows==1 | ai.Blow==0 && shots.Add(now.title)) { Time.timeScale=0;yield return Shot($"job_{kind.name}_{shots.Count}",5f,middle);Time.timeScale=1; }
                    }
                    if(ai.Struck && !struck) { struck=true;last[now.title]=Time.time; }
                    if(hits>0)
                    {
                        if(!warned || !ai.Struck || now.Harmless || ai.State is not (EnemyState.Attack or EnemyState.Recovery or EnemyState.Windup)) throw new Exception($"hit without warning {kind.name} {now?.title} {ai.State}");
                        landed.Add(now.title);
                        taken++;
                    }
                    if(ally.Health.Current!=allyHealth) throw new Exception("friendly fire "+kind.name);
                }
                var missing=pool.Except(used.Keys).ToArray();
                if(missing.Length>0 || taken<5) throw new Exception($"{kind.name} never used {string.Join(",",missing)}; hits {taken}; {string.Join(" ",order)}");
                var harmful=pool.Where(t=>kind.specials.FirstOrDefault(s=>s.title==t)?.Harmless!=true && t!="광폭화").Except(landed).ToArray();
                if(harmful.Length>0) throw new Exception($"{kind.name} never hits with {string.Join(",",harmful)}: {string.Join(" ",order)}");
                if(repeats>runs*.5f) throw new Exception($"{kind.name} repeats {repeats}/{runs}: {string.Join(" ",order)}");
                Debug.Log($"WORLD OK {kind.name}: {string.Join(", ",used.Select(p=>p.Key+" "+p.Value))}; {taken} hits all after a red warning, repeats {repeats}/{runs}");
                Object.Destroy(unit.gameObject);
                Object.Destroy(ally.gameObject);
                yield return Frames(2);
            }
            m.player.enabled=true;
        }
        static Vector2 EnemyTurn(float degrees)=>new(Mathf.Cos(degrees*Mathf.Deg2Rad),Mathf.Sin(degrees*Mathf.Deg2Rad));

        static IEnumerator JobTactics()
        {
            yield return Stand();
            var hero=m.Hero;
            var aim=m.player.GetComponent<PlayerAim>();
            // 원거리형은 물러나 거리를 벌리고, 너무 멀면 다가온다.
            foreach(var name in new[]{"Archer","Mage"})
            {
                foreach(float start in new[]{1.5f,9f})
                {
                    var kind=Job(name,false);
                    var unit=Foe(kind,middle+Vector2.right*start,hero,d=>{ d.specials=Array.Empty<EnemyStrike>(); });
                    var dist=new List<float>();
                    for(int i=0;i<420;i++) { Place(middle);hero.RestoreFull();yield return null;if(i>300) dist.Add(((Vector2)unit.transform.position-middle).magnitude); }
                    if(dist.Average()<kind.keepRange-1 || dist.Average()>kind.keepRange+2) throw new Exception($"{name} keeps {dist.Average()} from {start}");
                    Object.Destroy(unit.gameObject);
                    yield return null;
                }
            }
            Debug.Log("WORLD OK archer and mage back away to their range and return to it");
            // 근접형은 다가온다. 방패병이 가장 느리고 광전사가 전사보다 빠르다.
            var arrive=new Dictionary<string,float>();
            foreach(var name in new[]{"Warrior","Guard","Berserker","Assassin"})
            {
                var unit=Foe(Job(name,false),middle+Vector2.right*7,hero,d=>d.specials=Array.Empty<EnemyStrike>());
                float at=Time.time;
                for(int i=0;i<900 && unit.GetComponent<EnemyAI>().State!=EnemyState.Windup;i++) { Place(middle);yield return null; }
                if(unit.GetComponent<EnemyAI>().State!=EnemyState.Windup) throw new Exception(name+" never arrives");
                arrive[name]=Time.time-at;
                Object.Destroy(unit.gameObject);
                yield return null;
            }
            Require(arrive["Guard"]>arrive["Warrior"] && arrive["Berserker"]<arrive["Warrior"],"melee jobs close in: "+string.Join(" ",arrive.Select(a=>$"{a.Key} {a.Value:0.0}s")));

            // 암살자는 정면에서 출발해도 옆으로 돌아 들어온다.
            yield return Frames(2);
            float side=0,front=0;
            for(int n=0;n<4;n++)
            {
                Place(middle);
                yield return Frames(2);
                var rogue=Foe(Job("Assassin",false),middle+aim.Direction*4,hero);
                var mind=rogue.GetComponent<EnemyAI>();
                for(int i=0;i<600 && mind.State!=EnemyState.Windup;i++) { Place(middle);yield return null; }
                if(Vector2.Angle(aim.Direction,(Vector2)rogue.transform.position-middle)>=55) side++;else front++;
                Object.Destroy(rogue.gameObject);
                yield return null;
            }
            Require(side>=3,$"assassin attacks from the side {side}/{side+front}");

            // 방패는 앞만 막고, 방어 자세에서 더 많이 막는다. 막은 뒤에는 반격한다.
            float Strike(EnemyController unit,Vector2 from)
            {
                var striker=new GameObject("Striker");
                striker.transform.position=(Vector2)unit.transform.position+from;
                float lost=unit.Health.TakeDamage(new DamageInfo(striker,unit.Health,Faction.Player,new TagSet(),100,1,0,1)).FinalDamage;
                Object.Destroy(striker);
                return lost;
            }
            var guard=Foe(Job("Guard",false),middle+Vector2.right*6,hero,d=>d.defense=0);
            var wall=guard.GetComponent<EnemyAI>();
            for(int i=0;i<60;i++) { Place(middle);yield return null; }
            float ahead=Strike(guard,Vector2.left),back=Strike(guard,Vector2.right);
            for(int i=0;i<1500 && !wall.Guarding;i++) { Place(middle+Vector2.left*.2f);hero.RestoreFull();yield return null; }
            if(!wall.Guarding) throw new Exception("no guard stance");
            float stance=Strike(guard,wall.Shield),rear=Strike(guard,-wall.Shield);
            string reply=null;
            for(int i=0;i<200 && reply==null;i++)
            {
                Place((Vector2)guard.transform.position-(Vector2)Vector2.right*1.1f);
                hero.RestoreFull();
                yield return null;
                if(wall.State==EnemyState.Windup) reply=wall.Strike.title;
            }
            Require(Mathf.Abs(ahead-60)<.01f && Mathf.Abs(back-100)<.01f && Mathf.Abs(stance-20)<.01f && Mathf.Abs(rear-100)<.01f && reply=="반격",$"shield: front {ahead}, back {back}, stance {stance}, stance back {rear}, then {reply}");
            Object.Destroy(guard.gameObject);

            // 광폭화는 체력 30% 이하에서 한 번만 일어나고 원본 데이터는 그대로다.
            var source=Job("Berserker",false);
            var json=JsonUtility.ToJson(source);
            var fury=Foe(source,middle+Vector2.right*5,hero,d=>{ d.defense=0;d.maxHealth=1000; });
            var rage=fury.GetComponent<EnemyAI>();
            void Hurt(float amount)=>fury.Health.TakeDamage(new DamageInfo(null,fury.Health,Faction.Player,new TagSet(),amount,1,0,1));
            Hurt(690);
            for(int i=0;i<200;i++) { Place(middle);hero.RestoreFull();yield return null; }
            if(rage.Raged) throw new Exception("rage above 30%");
            Hurt(10);
            int roars=0;
            EnemyStrike seen=null;
            for(int i=0;i<900;i++) { Place(middle);hero.RestoreFull();yield return null;if(rage.Strike!=seen) { seen=rage.Strike;if(seen?.title=="광폭화") roars++; } }
            Require(rage.Raged && roars==1 && JsonUtility.ToJson(source)==json && fury.GetComponent<EnemyAura>().Shown,"berserker rages once at 30% health");
            Object.Destroy(fury.gameObject);

            // 암살자가 물러서는 동안은 맞지 않는다.
            var ghost=Foe(Job("Assassin",false),middle+Vector2.right*1.6f,hero);
            var dodge=ghost.GetComponent<EnemyAI>();
            bool evaded=false;
            float hop=0;
            for(int i=0;i<1500 && !evaded;i++)
            {
                if(i%30==0) ghost.Health.TakeDamage(new DamageInfo(m.player.gameObject,ghost.Health,Faction.Player,new TagSet(),1,1,0,1));
                Place(middle);hero.RestoreFull();
                yield return null;
                if(!dodge.Evading) continue;
                var at=ghost.transform.position;
                evaded=Strike(ghost,Vector2.left)==0;
                for(int k=0;k<60 && dodge.Evading;k++) { Place(middle);yield return null; }
                hop=(ghost.transform.position-at).magnitude;
            }
            Require(evaded && hop>1,$"assassin hops back {hop:0.0} without taking damage, then strikes");
            Object.Destroy(ghost.gameObject);
            yield return Frames(2);
        }

        // 실제 동굴 방에서 돌진, 후퇴, 순간이동을 해도 벽을 넘거나 끼이지 않고, 방패에 밀린 플레이어도 바닥에 남는다.
        static IEnumerator JobRoam()
        {
            var hero=m.Hero;
            int attacks=0,blinks=0;
            float pushed=0,gone=0;
            for(int seed=930;seed<934;seed++)
            {
                Restart(seed,1+seed%5,2);
                yield return Frames(2);
                Arena();
                var room=m.Run.Stage.Rooms.First(r=>r.Type is RoomType.Elite or RoomType.MiniBoss || r.Combat);
                var cave=room.Cave;
                var host=m.GetComponentsInChildren<RoomController>().Single(r=>r.Room==room).transform;
                var spots=new List<Vector2>();
                for(int y=0;y<cave.H;y++) for(int x=0;x<cave.W;x++) if(cave.Roomy(new Vector2Int(x,y),1)) spots.Add(Origin(room)+cave.Center(x,y));
                var rng=new System.Random(seed);
                for(int round=0;round<3;round++)
                {
                    var group=new List<EnemyController>();
                    var home=spots[rng.Next(spots.Count)];
                    Place(home);
                    foreach(var name in jobs)
                    {
                        var free=spots.Where(p=>(p-home).magnitude>2.5f && group.All(g=>((Vector2)g.transform.position-p).magnitude>2)).ToList();
                        var unit=Foe(Job(name,(round+seed)%2==0),free[rng.Next(free.Count)],hero,null,host);
                        unit.GetComponent<EnemyAI>().Blinked+=()=>blinks++;
                        group.Add(unit);
                    }
                    var fought=new HashSet<EnemyController>();
                    for(int i=0;i<420 || i<1500 && fought.Count<6;i++)
                    {
                        if(i<420 && i%140==139) { home=spots[rng.Next(spots.Count)];Place(home); }
                        if(i%40==0) foreach(var g in group) g.Health.TakeDamage(new DamageInfo(m.player.gameObject,g.Health,Faction.Player,new TagSet(),10,1,0,1));
                        yield return null;
                        hero.RestoreFull();
                        hero.Effects.Clear();
                        if(!cave.Walk(cave.Cell(m.Body.position-Origin(room)))) throw new Exception("player off the floor");
                        foreach(var g in group)
                        {
                            Vector2 at=g.transform.position;
                            if(!cave.Walk(cave.Cell(at-Origin(room)))) throw new Exception($"{g.Data.id} off the floor at {at-Origin(room)} seed {seed}");
                            foreach(var hit in Physics2D.OverlapCircleAll(at,g.GetComponent<CircleCollider2D>().radius*.8f)) if(hit.name=="Cave walls") gone++;
                            var mind=g.GetComponent<EnemyAI>();
                            if(mind.Struck && fought.Add(g)) attacks++;
                        }
                    }
                    if(fought.Count<6) throw new Exception($"only {fought.Count} of 6 attacked, seed {seed}");
                    foreach(var g in group) Object.Destroy(g.gameObject);
                    yield return Frames(2);
                }
            }
            Require(blinks>0 && gone==0,$"12 fights in caves: {attacks}/72 goblins attacked, {blinks} blinks, nobody crossed or sank into a wall");

            yield return Stand();
            var guard=Foe(Job("Guard",false),middle+Vector2.right*1f,hero,d=>{ d.specials=d.specials.Where(s=>s.title=="방패 밀치기").ToArray();d.basicWeight=1e-6f; });
            for(int i=0;i<600 && pushed<.1f;i++)
            {
                hits=0;
                Place(middle);
                guard.transform.position=middle+Vector2.right;
                yield return null;
                hero.RestoreFull();
                if(hits==0) continue;
                for(int k=0;k<20;k++) yield return null;
                pushed=(m.Body.position-middle).magnitude;
            }
            Require(pushed>1 && pushed<2,$"shield bash pushes the player {pushed:0.0}");
            Object.Destroy(guard.gameObject);
            m.player.enabled=true;
        }

        // 피해가 있는 모든 패턴을 실제 대시로 피할 수 있는지 확인한다.
        static IEnumerator JobDodges()=>Dodges(new[]{false,true}.SelectMany(e=>jobs.Select(j=>Job(j,e))).ToArray(),30);
        static IEnumerator Dodges(EnemyData[] kinds,int least)
        {
            var hero=m.Hero;
            var roll=m.player.GetComponent<PlayerDodge>();
            int tested=0;
            foreach(var kind in kinds)
            {
                foreach(var strike in kind.specials.Append(kind.BasicStrike()).Where(s=>!s.Harmless))
                {
                    // 이 공격만 쓰도록 한 사본. 연속 공격은 첫 타격을 피하는지 본다.
                    EnemyController Make(float away)=>Foe(kind,middle+Vector2.right*away,hero,d=>
                    {
                        var only=JsonUtility.FromJson<EnemyStrike>(JsonUtility.ToJson(strike));
                        only.cue=StrikeCue.Ready;only.weight=1;only.count=1;
                        d.specials=new[]{only};
                        d.basicWeight=1e-6f;d.attackRange=.1f;d.tactic=EnemyTactic.Approach;d.rageBelow=0;d.moveSpeed=0;
                    });
                    float reach=strike.cast>0?strike.cast:(strike.range+kind.ReachBonus)*.85f;
                    float gap=Mathf.Clamp(Mathf.Min(reach*.8f,3),Mathf.Max(strike.near+.15f,kind.Radius+.45f),9);
                    foreach(bool dash in new[]{false,true})
                    {
                        foreach(var zone in Object.FindObjectsByType<EnemyPool>()) Object.DestroyImmediate(zone.gameObject);
                        hero.RestoreFull();
                        hero.Effects.Clear();
                        Place(middle);
                        var unit=Make(gap);
                        var ai=unit.GetComponent<EnemyAI>();
                        for(int i=0;i<900 && !(ai.State==EnemyState.Windup && ai.Strike.title==strike.title && ai.Progress>.62f);i++) { Place(middle);yield return null; }
                        if(ai.State!=EnemyState.Windup) throw new Exception($"dodge setup {kind.name} {strike.title}");
                        hits=0;
                        if(dash)
                        {
                            // 넓은 부채꼴은 뒤로, 나머지는 옆으로 피한다.
                            Vector2 away=(middle-(Vector2)unit.transform.position).normalized;
                            bool wide=strike.shape!=StrikeShape.Line;
                            roll.ResetDodge();
                            roll.TryStart(wide?away:Vector2.Perpendicular(away));
                        }
                        for(int i=0;i<240 && ai.State is EnemyState.Windup or EnemyState.Attack;i++) { if(!dash) Place(middle);yield return null; }
                        if(dash?hits>0:hits!=1) throw new Exception($"{kind.name} {strike.title} dash {dash} hits {hits} gap {gap}");
                        Object.Destroy(unit.gameObject);
                        yield return null;
                    }
                    tested++;
                }
            }
            Require(tested>=least,$"{tested} attacks hit a standing player once and miss one who dashes out");
            m.player.enabled=true;
        }
    }
}
