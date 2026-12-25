using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DarkFantasy.Data;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DarkFantasy.Tests
{
    // 등급별 크기 배율, 생성 위치, 큰 몬스터의 길찾기와 공격 거리 검사
    public static partial class WorldChecks
    {
        static readonly Dictionary<string,float> sizes=new(){["Elite"]=2,["MiniBoss"]=2.5f,["Boss"]=3,["FinalBoss"]=3};

        static IEnumerator Sizes()
        {
            var kinds=Monsters();
            var plain=kinds.Where(k=>!sizes.ContainsKey(k.name)).ToArray();
            // 기준: 일반 몬스터 그림의 평균 높이
            float normal=plain.Average(k=>k.sprite.bounds.size.y*k.Body);
            yield return Stand();
            var hero=m.Hero;
            foreach(var kind in kinds)
            {
                float times=sizes.GetValueOrDefault(kind.name,1);
                var source=JsonUtility.ToJson(kind);
                var unit=Foe(kind,middle+Vector2.left*8,hero);
                unit.GetComponent<EnemyAI>().enabled=false;
                var body=unit.GetComponentsInChildren<SpriteRenderer>().First(s=>s.name=="Visual");
                var circle=unit.GetComponent<CircleCollider2D>();
                float height=body.bounds.size.y,radius=circle.radius;
                var anchor=unit.transform.Find("HealthAnchor").localPosition;
                if(times==1 ? body.transform.localScale!=Vector3.one*kind.Body || Mathf.Abs(radius-kind.bodyRadius*kind.Body)>.001f : Mathf.Abs(height/normal-times)>.11f)
                    throw new Exception($"size {kind.name} {height/normal:0.00} expected {times}");
                if(anchor.y<body.bounds.max.y-unit.transform.position.y) throw new Exception("anchor "+kind.name);
                // 여러 번 적용하고 공격 동작이 끝난 뒤에도 크기가 쌓이지 않는다.
                for(int i=0;i<5;i++) Call(unit,"ApplyData",unit.Data);
                var ai=unit.GetComponent<EnemyAI>();
                unit.transform.position=middle+Vector2.left*Gap(kind);
                ai.enabled=true;
                for(int i=0;i<500 && !ai.Struck;i++) { Place(middle);hero.RestoreFull();yield return null; }
                if(!ai.Struck) throw new Exception("no attack "+kind.name);
                var strike=ai.Strike;
                if(strike.shape==StrikeShape.Arc && Mathf.Abs(strike.range-(kind.attackRange+1.2f*(times-1))*EnemyData.Span)>.001f) throw new Exception("range "+kind.name+" "+strike.range);
                ai.enabled=false;
                yield return Frames(2);
                if(Mathf.Abs(body.bounds.size.y-height)>.001f || circle.radius!=radius || unit.transform.localScale!=Vector3.one || unit.transform.Find("HealthAnchor").localPosition!=anchor)
                    throw new Exception("size accumulates "+kind.name);
                if(JsonUtility.ToJson(kind)!=source || unit.Data.moveSpeed!=kind.moveSpeed || unit.Data.attackSpeed!=kind.attackSpeed || unit.Data.windup!=kind.windup || unit.Data.attackCooldown!=kind.attackCooldown)
                    throw new Exception("source or speed changed "+kind.name);
                Object.Destroy(unit.gameObject);
                yield return null;
            }
            Require(true,$"normal x1, elite x2, mini boss x2.5, boss x3, final boss x3 of {normal:0.00} units; five re-applications and an attack leave the size unchanged");

            // 새로 만든 몬스터 데이터도 등급만 정하면 같은 규칙을 따른다.
            var made=Object.Instantiate(plain.First(k=>k.name=="Skeleton"));
            var seen=new List<float>();
            foreach(var rank in new[]{EnemyRank.Normal,EnemyRank.Elite,EnemyRank.Boss}) { made.rank=rank;seen.Add(made.VisualScale); }
            made.grade=EnemyGrade.MiniBoss;seen.Add(made.VisualScale);
            Require(seen.Select(v=>v/made.Body).Zip(new[]{1f,2,3,2.5f},(a,b)=>Mathf.Abs(a-b)<.001f).All(v=>v),"new data follows its rank");

            // 플레이어의 칼과 범위 스킬은 커진 몸의 가장자리부터 거리를 잰다.
            var gear=m.player.GetComponent<WeaponController>();
            var blade=m.player.GetComponent<SectorAttack>();
            var slash=skills==null?null:skills.FirstOrDefault(s=>s.name=="SpinningSlash");
            foreach(var name in new[]{"GoblinData","Elite","MiniBoss","FinalBoss"})
            {
                var kind=kinds.Single(k=>k.name==name);
                foreach(bool inside in new[]{true,false})
                {
                    float away=gear.Equipped.Reach+kind.Girth+(inside?-.1f:.1f);
                    Place(middle);
                    var unit=Foe(kind,middle+Vector2.right*away,hero);
                    unit.GetComponent<EnemyAI>().enabled=false;
                    Physics2D.SyncTransforms();
                    float full=unit.Health.Current;
                    blade.Strike(Vector2.right,gear.Equipped,m.player.Stats.Final);
                    if(unit.Health.Current<full!=inside) throw new Exception($"blade reach {name} inside {inside}");
                    Object.Destroy(unit.gameObject);
                    yield return null;
                }
            }
            Require(true,"weapon reaches the edge of large bodies, normal reach unchanged");
            m.player.enabled=true;
        }

        // 실제 방에서 생성된 몬스터의 크기, 위치, 체력 배율을 확인한다.
        static IEnumerator SizedSpawns()
        {
            var count=new Dictionary<EnemyGrade,int>();
            var balance=DungeonDifficultyData.Load();
            void Look(RoomRuntimeData room)
            {
                var units=Enemies();
                foreach(var u in units)
                {
                    float radius=u.GetComponent<CircleCollider2D>().radius;
                    var grade=u.Data.Grade;
                    bool main=u.Data.grade!=EnemyGrade.ByRank;
                    var expected=room.Type switch { RoomType.Elite=>EnemyGrade.Elite,RoomType.MiniBoss=>EnemyGrade.MiniBoss,RoomType.Boss=>m.Run.Final?EnemyGrade.FinalBoss:EnemyGrade.Boss,_=>EnemyGrade.Normal };
                    if(main && grade!=expected || !main && grade!=EnemyGrade.Normal || room.Type is RoomType.MiniBoss or RoomType.Boss && !main) throw new Exception($"grade {grade} in {room.Type}");
                    if(u.Size!=balance.sizeMultiplier[(int)grade-1]) throw new Exception("size of "+grade);
                    if(u.Size>1 && !room.Cave.Roomy(room.Cave.Cell((Vector2)u.transform.position-Origin(room)),1)) throw new Exception($"{u.Data.name} spawns in a cut off spot in {room.Type}");
                    if(Physics2D.OverlapCircleAll(u.transform.position,radius-.02f).Any(h=>!h.isTrigger && h.gameObject!=u.gameObject && h.name!="Player")) throw new Exception($"{u.Data.name} spawns inside something in {room.Type}");
                    count[grade]=count.GetValueOrDefault(grade)+1;
                }
            }
            for(int seed=800;seed<830;seed++)
            {
                int stage=new[]{2,3,5}[seed%3],floor=seed%3==2 && seed%2==0?5:1+seed%5;
                Restart(seed,floor,stage);
                yield return Frames(2);
                m.player.enabled=false;
                foreach(var room in m.Run.Stage.Rooms.Where(r=>r.Type is RoomType.Elite or RoomType.MiniBoss or RoomType.Boss).Take(2))
                {
                    var link=room.Links[0];
                    var dir=(Vector2)(link.Cell-room.Cell);
                    // 문 바로 안쪽에서 들어온다.
                    Place(Origin(room)+Vector2.Scale(dir,(Vector2)room.Cave.half-Vector2.one*3.5f)+Vector2.one*.5f);
                    yield return Until(()=>room.State==RoomState.InCombat && Enemies().Length>0 && m.Current.Spawner.Remaining==Enemies().Length,120,null);
                    Look(room);
                    for(int i=0;i<200 && !room.Cleared;i++) { m.Hero.RestoreFull();Slay();yield return null; }
                    yield return Settle();
                }
                m.player.enabled=true;
            }
            Require(count.Count==5 && count.Values.All(n=>n>=3),"spawned by grade, clear of walls and each other: "+string.Join(" ",count.Select(c=>c.Key+" "+c.Value)));
        }

        // 보스는 플레이어나 다른 몬스터가 몸으로 밀고 무기로 쳐도 제자리를 지킨다. 일반 몬스터는 그대로 밀린다.
        static IEnumerator BossStands()
        {
            yield return Stand();
            var kinds=UnityEditor.AssetDatabase.FindAssets("t:EnemyData",new[]{"Assets/_Game/ScriptableObjects"})
                .Select(g=>UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyData>(UnityEditor.AssetDatabase.GUIDToAssetPath(g)))
                .Where(k=>k.prefab && (k.Unmovable || k.name=="GoblinWarrior")).ToArray();
            float worst=0,plain=0;
            foreach(var kind in kinds)
            {
                Place(middle+Vector2.left*(kind.Radius+1));
                var unit=Foe(kind,middle,m.Hero);
                unit.GetComponent<EnemyAI>().enabled=false;
                var move=unit.GetComponent<EnemyMovement>();
                yield return Frames(2);
                Vector2 start=unit.transform.position;
                var walk=m.Body.GetComponent<PlayerMovement>();
                walk.enabled=false;
                if(kind.Unmovable) move.Knockback(Vector2.right,2,.1f);
                for(int i=0;i<60;i++) { move.Stop();m.Body.linearVelocity=Vector2.right*6;m.Hero.RestoreFull();yield return null; }
                walk.enabled=true;
                float moved=((Vector2)unit.transform.position-start).magnitude;
                if(kind.Unmovable) { worst=Mathf.Max(worst,moved);if(moved>.06f) throw new Exception($"{kind.name} pushed {moved:0.00}"); }
                else plain=moved;
                Object.Destroy(unit.gameObject);
                yield return Frames(2);
            }
            if(plain<.5f) throw new Exception("normal monsters no longer pushed "+plain);
            Debug.Log($"WORLD OK {kinds.Length-1} bosses hold their ground: moved at most {worst:0.000}, a normal goblin {plain:0.0}");
        }

        // 여러 방에서 가장 먼 자리의 플레이어까지 벽에 끼이지 않고 다가온다.
        static IEnumerator SizedChase()
        {
            var kinds=Monsters().Where(k=>k.Size>1).ToArray();
            int chased=0,rooms=0;
            float far=0;
            for(int seed=840;seed<852;seed++)
            {
                int stage=new[]{2,3,5}[seed%3];
                Restart(seed,1+seed%5,stage);
                yield return Frames(2);
                Arena();
                foreach(var room in m.Run.Stage.Rooms.Where(r=>r.Type is RoomType.Elite or RoomType.MiniBoss or RoomType.Boss).Take(1))
                {
                    rooms++;
                    var cave=room.Cave;
                    var floor=new List<Vector2>();
                    for(int y=0;y<cave.H;y++) for(int x=0;x<cave.W;x++) if(cave.Clear(new Vector2Int(x,y),0)) floor.Add(Origin(room)+cave.Center(x,y));
                    var open=floor.Where(p=>cave.Clear(cave.Cell(p-Origin(room)),1)).ToList();
                    var rng=new System.Random(seed);
                    // 큰 몬스터가 설 수 있는 구역과 떨어져 서 있을 수 있는 바닥이 얼마나 먼지 함께 잰다.
                    far=Mathf.Max(far,floor.Max(p=>open.Min(q=>(p-q).magnitude)));
                    for(int n=0;n<2;n++)
                    {
                        var kind=kinds[(seed+n)%kinds.Length];
                        var from=open[rng.Next(open.Count)];
                        var goal=floor.OrderByDescending(p=>(p-from).sqrMagnitude).Skip(rng.Next(25)).First();
                        Place(goal);
                        yield return Frames(2);
                        // 생성기와 같이 싸우는 방에 붙여야 그 방의 지형으로 길을 찾는다.
                        var unit=Foe(kind,from,m.Hero,null,m.GetComponentsInChildren<RoomController>().Single(r=>r.Room==room).transform);
                        var ai=unit.GetComponent<EnemyAI>();
                        bool met=false;
                        for(int i=0;i<1400 && !met;i++) { m.Hero.RestoreFull();Place(goal);yield return null;met=ai.State==EnemyState.Windup; }
                        if(!met) throw new Exception($"{kind.name} never attacks: at {(Vector2)unit.transform.position-Origin(room)} goal {goal-Origin(room)} seed {seed}");
                        chased++;
                        Object.Destroy(unit.gameObject);
                        yield return null;
                    }
                }
                m.player.enabled=true;
            }
            Require(chased>=16,$"{chased} chases in {rooms} rooms end in an attack, any floor within {far:0.0} units of open ground");
        }
    }
}
