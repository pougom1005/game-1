using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DarkFantasy.Data;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DarkFantasy.Tests
{
    // 몬스터 소환 연출
    public static partial class WorldChecks
    {
        static SummonEffect[] Circles()=>Object.FindObjectsByType<SummonEffect>().Where(e=>e.Unit).ToArray();

        // 실제 생성기를 그대로 쓰되 방과 보상에는 연결하지 않는다.
        static EnemySpawner Encounter(Vector2 at,params EnemyData[] roster)
        {
            var host=new GameObject("Summon test");
            host.transform.SetParent(m.Current.transform,false);
            var points=roster.Select((_,i)=>{ var p=new GameObject("Point").transform;p.SetParent(host.transform);p.position=at+Vector2.right*(i-(roster.Length-1)*.5f)*2;return p; }).ToArray();
            var spawner=host.AddComponent<EnemySpawner>();
            Call(spawner,"StartEncounter",roster,m.Hero,points);
            return spawner;
        }

        static EnemyData Graded(EnemyData source,EnemyGrade grade)
        {
            var data=Object.Instantiate(source);
            data.grade=grade;
            data.maxHealth=1000;
            data.detectionRange=40;
            return data;
        }

        static DamageInfo Blow(Health target)=>new DamageInfo(null,target,Faction.Player,new TagSet(),10,1,0,1);

        static IEnumerator SummonGrades()
        {
            yield return Stand();
            var pool=(SummonPool)null;
            var goblin=Monsters().First(d=>d.name=="GoblinData");
            var shots=new HashSet<EnemyGrade>();
            foreach(var (grade,seconds,glow,pillar,wave) in new[]{
                (EnemyGrade.Normal,.5f,false,false,false),(EnemyGrade.Elite,1f,true,false,false),
                (EnemyGrade.MiniBoss,1.5f,true,false,true),(EnemyGrade.Boss,2f,true,true,true),(EnemyGrade.FinalBoss,2f,true,true,true)})
            {
                m.Hero.RestoreFull();
                var at=middle+Vector2.up*1.5f;
                Place(middle+Vector2.right*1.2f+Vector2.up*1.2f);
                float health=m.Hero.Current;
                hits=0;
                var spawner=Encounter(at,Graded(goblin,grade));
                yield return Until(()=>spawner.AliveCount==1,5,"spawned");
                var unit=Circles().Single().Unit;
                var fx=Circles().Single();
                pool=m.GetComponent<SummonPool>();
                float start=Time.time;
                var spot=(Vector2)unit.transform.position;
                var ai=unit.GetComponent<EnemyAI>();
                var body=unit.GetComponent<Rigidbody2D>();
                var visual=unit.GetComponentInChildren<SpriteRenderer>();
                Require(unit.Summoning && visual.color.a==0 && spawner.Remaining==1,"hidden from the first frame "+grade);
                Require(fx.Rule.grade==grade && fx.Width>visual.sprite.bounds.size.x*unit.VisualScale,"circle around the feet "+grade);
                // 순서대로 일어난 시각을 기록한다.
                float circle=-1,smoke=-1,shown=-1,full=-1,gone=-1,end=-1,dim=0,peak=0,alpha=0;
                bool sawGlow=false,sawPillar=false,early=false;
                int puffs=0;
                while(end<0)
                {
                    float t=Time.time-start;
                    if(t>4) throw new System.Exception("summon never ends "+grade);
                    if(unit.Summoning)
                    {
                        if(circle<0 && fx.CircleShown) { circle=t;dim=fx.Brightness; }
                        if(smoke<0 && fx.Smoke>0) smoke=t;
                        peak=Mathf.Max(peak,fx.Brightness);
                        puffs=Mathf.Max(puffs,fx.Smoke);
                        sawGlow|=fx.GlowShown;
                        sawPillar|=fx.PillarShown;
                        early|=fx.WaveShown;
                        if(visual.color.a<alpha-.001f) throw new System.Exception("fade goes back");
                        alpha=visual.color.a;
                        if(shown<0 && alpha>.02f) shown=t;
                        if(full<0 && alpha>.999f) full=t;
                        // 때려도 다치지 않고, 상태이상도 걸리지 않고, 겨눌 수도 없다.
                        float hp=unit.Health.Current;
                        unit.Health.TakeDamage(Blow(unit.Health));
                        var over=Physics2D.OverlapCircleAll(spot,.3f);
                        if(unit.Health.Current!=hp || body.simulated || over.Any(c=>c.GetComponentInParent<EnemyController>()==unit)) throw new System.Exception("touchable while summoning");
                        if(ai.State!=EnemyState.Idle || ai.Strike!=null || (Vector2)unit.transform.position!=spot) throw new System.Exception("acts while summoning "+ai.State);
                        if(hits>0 || m.Hero.Current<health) throw new System.Exception("hurts while summoning");
                        if(unit.SummonProgress>=.6f && shots.Add(grade)) { yield return Shot("summon_"+grade,grade>=EnemyGrade.MiniBoss?5:3.2f,spot+Vector2.up*.3f); }
                    }
                    else { end=t;break; }
                    yield return null;
                    if(gone<0 && peak>.9f && (!fx.CircleShown || fx.Brightness<.1f)) gone=Time.time-start;
                }
                Require(Mathf.Abs(end-seconds)<.04f,$"{grade} takes {end:0.00}s");
                Require(circle>=0 && circle<=smoke && smoke<shown && shown<full && full<gone && gone<=end,
                    $"{grade} order circle {circle:0.00} smoke {smoke:0.00} monster {shown:0.00}-{full:0.00} vanish {gone:0.00} fight {end:0.00}");
                Require(dim<.5f && peak>.95f,"circle brightens");
                Require(sawGlow==glow && sawPillar==pillar && !early && puffs>=(grade==EnemyGrade.Normal?4:9),$"{grade} parts smoke {puffs}");
                yield return null;
                Require(!fx.CircleShown && fx.Smoke==0 && !fx.PillarShown && fx.WaveShown==wave,"cleaned up, shockwave "+wave);
                if(grade is EnemyGrade.MiniBoss or EnemyGrade.Boss) { yield return Frames(6);yield return Shot("summon_wave_"+grade,5,spot); }
                Require(body.simulated && !unit.Health.Untouchable && visual.color.a>.99f,"active "+grade);
                float before=unit.Health.Current;
                unit.Health.TakeDamage(Blow(unit.Health));
                Require(unit.Health.Current<before,"can be hurt");
                m.Hero.RestoreFull();
                Place(middle+Vector2.down*2);
                yield return Until(()=>ai.State!=EnemyState.Idle && ai.State!=EnemyState.Chase || ((Vector2)unit.transform.position-spot).magnitude>.2f,120,"fights "+grade);
                yield return Until(()=>!fx.isActiveAndEnabled,40,"returned to the pool");
                bool cleared=false;
                spawner.Cleared+=()=>cleared=true;
                unit.Health.TakeDamage(new DamageInfo(null,unit.Health,Faction.Player,new TagSet(),1e9f,1,0,1));
                Require(cleared && spawner.Remaining==0,"kill counted");
                Object.Destroy(spawner.gameObject);
                yield return Frames(2);
            }
            Require(pool.Created==1 && pool.Playing==0,"one effect reused five times "+pool.Created);
            Require(Colour(EnemyGrade.Elite) is var red && red.r>red.b*3 && red.r>red.g*3 && Colour(EnemyGrade.MiniBoss) is var purple && purple.b>purple.g*2 && purple.r>purple.g,"red and purple circles");
        }
        static Color Colour(EnemyGrade grade)=>SummonData.Load().For(grade).color;

        static IEnumerator SummonCrowd()
        {
            yield return Stand();
            var pool=m.GetComponent<SummonPool>();
            int made=pool?pool.Created:0;
            // 기본, 종족 변이, 속성 변이를 섞어 한꺼번에 부른다.
            var variants=Beasts();
            var element=variants.Where(v=>v.Element!=ElementTag.NonElemental).GroupBy(v=>v.Element).Select(g=>g.First()).Take(3).ToArray();
            var race=AssetDatabase.FindAssets("t:EnemyData",new[]{"Assets/_Game/ScriptableObjects/Goblins"}).Select(g=>AssetDatabase.LoadAssetAtPath<EnemyData>(AssetDatabase.GUIDToAssetPath(g))).First(d=>d.armed);
            var basic=Monsters().First(d=>d.name=="GoblinData");
            var roster=new[]{Graded(basic,EnemyGrade.Normal),Graded(race,EnemyGrade.Normal)}.Concat(element.Select(e=>Graded(e,EnemyGrade.Normal))).Append(Graded(element[0],EnemyGrade.Elite)).ToArray();
            var spawner=Encounter(middle+Vector2.up*2.5f,roster);
            int cleared=0;
            spawner.Cleared+=()=>cleared++;
            yield return Until(()=>spawner.AliveCount==6,20,"six at once");
            Require(spawner.Spawned==6 && spawner.Remaining==6 && Circles().Length==6,"six circles");
            Call(spawner,"StartSpawning");
            yield return Frames(3);
            Require(spawner.Spawned==6 && spawner.AliveCount==6,"no duplicates while summoning");
            foreach(var fx in Circles())
            {
                var data=fx.Unit.Data;
                var own=ElementColors.Of(data.Element);
                bool Same(Color a,Color b)=>Mathf.Abs(a.r-b.r)+Mathf.Abs(a.g-b.g)+Mathf.Abs(a.b-b.b)<.01f;
                bool elemental=data.Element!=ElementTag.NonElemental,elite=data.Grade==EnemyGrade.Elite;
                Require(Same(fx.GlyphColor,elemental?own:fx.Rule.color) && Same(fx.CircleColor,elemental && !elite?own:fx.Rule.color),"circle colour "+data.name+" "+data.Element);
            }
            yield return Frames(11);
            yield return Shot("summon_crowd",4.5f,middle+Vector2.up*2.3f);
            // 멈춘 동안에는 소환도 멈춘다.
            var late=Circles().Last().Unit;
            float progress=late.SummonProgress;
            Time.timeScale=0;
            yield return Frames(40);
            Require(late.Summoning && Mathf.Abs(late.SummonProgress-progress)<.05f,"pause holds the summon");
            Time.timeScale=1;
            // 먼저 끝난 몬스터를 모두 잡아도 소환 중인 정예가 남아 있으면 끝나지 않는다.
            var units=Object.FindObjectsByType<EnemyController>().Where(e=>e.transform.IsChildOf(spawner.transform)).ToArray();
            for(int i=0;i<60 && units.Any(u=>u.Data.Grade==EnemyGrade.Normal && !u.Health.IsDead);i++)
            {
                foreach(var u in units.Where(u=>u && u.Data.Grade==EnemyGrade.Normal && !u.Summoning && !u.Health.IsDead)) u.Health.TakeDamage(new DamageInfo(null,u.Health,Faction.Player,new TagSet(),1e9f,1,0,1));
                yield return null;
            }
            Require(spawner.Remaining==1 && cleared==0 && units.Single(u=>u && u.Data.Grade==EnemyGrade.Elite).Summoning,"not cleared while one is still being summoned");
            var last=units.Single(u=>u && u.Data.Grade==EnemyGrade.Elite);
            yield return Until(()=>!last.Summoning,80,"elite arrives");
            last.Health.TakeDamage(new DamageInfo(null,last.Health,Faction.Player,new TagSet(),1e9f,1,0,1));
            Require(cleared==1 && spawner.Remaining==0,"cleared once");
            yield return Frames(3);
            pool=m.GetComponent<SummonPool>();
            Require(pool.Playing==0 && pool.Created==Mathf.Max(made,6),"pool holds "+pool.Created);
            Object.Destroy(spawner.gameObject);

            // 같은 연출을 다시 쓰고, 소환 도중 방이 사라져도 남지 않는다.
            spawner=Encounter(middle+Vector2.up*2.5f,roster);
            yield return Until(()=>spawner.AliveCount==6,20,"again");
            Require(pool.Playing==6 && pool.Created==6,"reused");
            Object.Destroy(spawner.gameObject);
            yield return Frames(3);
            Require(pool.Playing==0 && Circles().Length==0,"nothing left behind");
        }

        // 소환이 덜 끝났을 때 첫 처치로 레벨업 창이 떠도 멈췄다가 이어지고, 방은 끝까지 잠겨 있다.
        static IEnumerator SummonLevelUp()
        {
            int seed=300;
            while(!StageGenerator.Generate(m.trial,seed,1,1).Rooms.Any(r=>r.Type==RoomType.Combat)) seed++;
            Restart(seed,1,1);
            yield return Frames(3);
            var room=m.Run.Stage.Rooms.First(r=>r.Type==RoomType.Combat);
            Place(Origin(room)+Vector2.one*.5f);
            yield return Until(()=>room.State==RoomState.InCombat && m.Current.Spawner && m.Current.Spawner.Spawned>0 && !m.Current.Spawner.IsSpawning,60,"level up room");
            var units=Enemies();
            foreach(var u in units) u.Data.baseExperience=100000;
            yield return Until(()=>units.Any(u=>!u.Summoning),60,"first arrives");
            Require(units.Any(u=>u.Summoning),"others still being summoned");
            var first=units.First(u=>!u.Summoning);
            first.Health.TakeDamage(new DamageInfo(null,first.Health,Faction.Player,new TagSet(),1e9f,1,0,1));
            yield return Frames(3);
            int left=units.Count(u=>u && u.Summoning);
            yield return Frames(60);
            Require(m.Rewards.Active && Time.timeScale==0 && left>0 && units.Count(u=>u && u.Summoning)==left && !room.Cleared && room.State==RoomState.InCombat,"level up holds the summon and the room, left "+left);
            for(int i=0;i<200 && !room.Cleared;i++) { Slay();yield return null; }
            Require(room.Cleared,"summon resumes after the level up");
            yield return Settle();
        }

        // 실제 방: 문, 남은 수, 보스 체력바, 단계, 보상까지 확인한다.
        static IEnumerator SummonRooms()
        {
            foreach(var (floor,stage,type,grade,seconds) in new[]{(1,1,RoomType.Combat,EnemyGrade.Normal,.5f),(1,3,RoomType.MiniBoss,EnemyGrade.MiniBoss,1.5f),(3,5,RoomType.Boss,EnemyGrade.Boss,2f),(5,5,RoomType.Boss,EnemyGrade.FinalBoss,2f)})
            {
                int seed=300;
                while(!StageGenerator.Generate(m.trial,seed,floor,stage).Rooms.Any(r=>r.Type==type)) seed++;
                Restart(seed,floor,stage);
                yield return Frames(3);
                var room=m.Run.Stage.Rooms.First(r=>r.Type==type);
                Place(Origin(room)+Vector2.one*.5f);
                yield return Until(()=>room.State==RoomState.InCombat && m.Current.Spawner && m.Current.Spawner.Spawned>0 && !m.Current.Spawner.IsSpawning,60,"room "+type);
                var spawner=m.Current.Spawner;
                var units=Enemies();
                Require(units.Length==spawner.Remaining && units.All(u=>u.Summoning && u.Data.Grade==grade),$"{type} {floor}-{stage} {units.Length} being summoned as {grade}");
                float hero=m.Hero.Current;
                int frames=0;
                while(units.Any(u=>u.Summoning))
                {
                    if(++frames>200) throw new System.Exception("never ends");
                    Slay();
                    if(room.Cleared || room.State!=RoomState.InCombat || spawner.Remaining<1 && units.Any(u=>u && u.Summoning)) throw new System.Exception("cleared early");
                    if(m.Current.doors.Any(d=>d.isActiveAndEnabled && d.Open)) throw new System.Exception("door open while summoning");
                    if(frames==(int)(seconds*33)) yield return Shot("summon_room_"+grade);
                    // 앞서 끝난 몬스터가 죽지 않도록 모두 끝날 때까지만 돈다.
                    if(units.Any(u=>!u || u.Health.IsDead)) break;
                    yield return null;
                }
                if(type==RoomType.Boss)
                {
                    Require(units[0] && !units[0].Health.IsDead,"boss survives the summon");
                    yield return Frames(4);
                    var hud=Object.FindAnyObjectByType<LabyrinthPanel>();
                    var bar=(Component)Read<object>(Read<object>(hud,"view"),"Boss");
                    Require(bar.gameObject.activeInHierarchy,"boss bar shown");
                    units[0].Health.TakeDamage(new DamageInfo(null,units[0].Health,Faction.Player,new TagSet(),units[0].Health.Maximum*.4f+units[0].Health.Defense,1,0,1));
                    Require(units[0].Health.Current<units[0].Health.Maximum && !units[0].Health.IsDead,"boss can be hurt");
                }
                for(int i=0;i<200 && !room.Cleared;i++) { Slay();yield return null; }
                Require(room.Cleared && spawner.Remaining==0,"room cleared after the last kill "+type);
                yield return Settle();
                Require(m.Current.doors.Where(d=>d.isActiveAndEnabled).All(d=>d.Open),"doors open");
                var pool=m.GetComponent<SummonPool>();
                Require(pool.Playing==0,"effects returned");
            }
        }
    }
}
