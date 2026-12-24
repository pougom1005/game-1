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
    // 종족 변이와 속성 변이의 데이터, 등장 확률, 공격 패턴, 상태이상, 장판 검사
    public static partial class WorldChecks
    {
        static EnemyRaceData Race(string name)=>AssetDatabase.LoadAssetAtPath<EnemyRaceData>($"Assets/_Game/ScriptableObjects/Races/{name}.asset");
        static EnemyData Beast(string name)=>AssetDatabase.LoadAssetAtPath<EnemyData>($"Assets/_Game/ScriptableObjects/Monsters/{name}.asset");
        static DungeonThemeData Theme(string id)=>Resources.LoadAll<DungeonThemeData>("Themes").Single(t=>t.id==id);
        static EnemyData[] Beasts()=>AssetDatabase.FindAssets("t:EnemyData",new[]{"Assets/_Game/ScriptableObjects/Monsters"})
            .Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<EnemyData>).OrderBy(d=>d.name,StringComparer.Ordinal).ToArray();
        static EnemyData[] Slice(EnemyData[] all,int i,int n)=>all.Where((_,k)=>k%n==i).ToArray();

        // 일반과, 정예로 올린 사본
        static IEnumerable<EnemyData> Pair(EnemyData kind)
        {
            yield return kind;
            var elite=Object.Instantiate(kind);
            elite.name=kind.name+"Elite";
            DungeonDifficultyData.Load().PromoteCopy(elite);
            yield return elite;
        }

        static IEnumerator Variants()
        {
            var rules=DungeonDifficultyData.Load();
            var F=ElementTag.Fire;var W=ElementTag.Water;var I=ElementTag.Ice;var L=ElementTag.Lightning;var A=ElementTag.Wind;
            var E=ElementTag.Earth;var N=ElementTag.Nature;var H=ElementTag.Light;var D=ElementTag.Darkness;
            var elements=new Dictionary<string,ElementTag[]>
            {
                ["Slime"]=new[]{F,N,I,L},["Golem"]=new[]{F,I,L,E,D},["Wolf"]=new[]{F,I,D},["Bat"]=new[]{N,D},["Spirit"]=new[]{F,W,A,L,H,D}
            };
            var works=new Dictionary<string,string[]>
            {
                ["Goblin"]=new[]{"고블린 전사","고블린 궁수","고블린 마법사","고블린 암살자","고블린 방패병","고블린 광전사"},
                ["Kobold"]=new[]{"코볼트 전사","코볼트 창병","코볼트 궁수","코볼트 주술사"},
                ["Skeleton"]=new[]{"스켈레톤 전사","스켈레톤 궁수","스켈레톤 마법사","스켈레톤 기사"}
            };
            var problems=rules.races.SelectMany(r=>r.Problems()).ToArray();
            if(rules.races.Length!=8 || problems.Length>0) throw new Exception("race data "+string.Join(" / ",problems));
            foreach(var (name,want) in elements)
            {
                var race=Race(name);
                if(!rules.races.Contains(race) || race.variantType!=VariantType.Element || race.variants.Length!=want.Length ||
                    want.Any(e=>race.variants.Count(v=>v.enemy.Element==e)!=1)) throw new Exception("element variants "+name);
            }
            foreach(var (name,want) in works)
            {
                var race=Race(name);
                if(!rules.races.Contains(race) || race.variantType!=VariantType.Race || !race.variants.Select(v=>v.enemy.displayName).OrderBy(x=>x).SequenceEqual(want.OrderBy(x=>x))) throw new Exception("race variants "+name);
            }
            // 한 몬스터는 한 종족에만 속하고, 속성은 많아야 하나다.
            var forms=rules.races.SelectMany(r=>r.variants.Select(v=>v.enemy).Append(r.basic.enemy)).ToArray();
            if(forms.Distinct().Count()!=forms.Length || forms.Any(f=>f.attackTags.elementTags.Length!=1)) throw new Exception("shared or compound form");
            var pictures=new List<Sprite>();
            foreach(var d in Beasts())
            {
                if(!forms.Contains(d) || !d.prefab || d.Size!=1 || d.icon!=d.sprite || d.id.Length==0 || d.description.Length<5 || d.specials.Length==0 || d.Ranged && !d.projectile) throw new Exception("data "+d.name);
                if(d.specials.Append(d.BasicStrike()).Any(s=>!s.Harmless && s.windup<.4f)) throw new Exception("windup "+d.name);
                // 멈춰 서는 거리에서 닿지 않는 근접 공격은 쓰이지 않는다.
                if(d.specials.Any(s=>s.shape is StrikeShape.Arc or StrikeShape.Circle && s.cast==0 && s.near==0 && s.cue==StrikeCue.Ready && d.attackRange<3 && s.range*.9f<d.attackRange)) throw new Exception("unreachable special "+d.name);
                if(d.Element==ElementTag.NonElemental && d.status || d.status && d.status.element!=d.Element) throw new Exception("status "+d.name);
                pictures.AddRange(new[]{d.sprite,d.windupPose,d.strikePose});
            }
            Require(Beasts().Length==31 && pictures.All(p=>p) && pictures.Distinct().Count()==93 && forms.Select(f=>f.id).Distinct().Count()==forms.Length,
                "8 races with one variant type each, 31 new monsters with 93 own pictures, poison uses the grass element");

            // 잘못 등록한 데이터를 넣어도 허용되지 않은 변이는 나오지 않는다.
            var rng=new System.Random(11);
            var wrong=Object.Instantiate(Race("Goblin"));
            wrong.variants=wrong.variants.Append(new EnemyForm{enemy=Beast("SlimeFire"),weight=100}).ToArray();
            var wrong2=Object.Instantiate(Race("Slime"));
            wrong2.variants=wrong2.variants.Append(new EnemyForm{enemy=Beast("KoboldWarrior"),weight=100}).ToArray();
            for(int i=0;i<5000;i++)
                if(wrong.Draw(Theme("Fire"),rules,rng).enemy.Element!=0 || wrong2.Draw(Theme("Fire"),rules,rng).enemy.id.StartsWith("kobold")) throw new Exception("disallowed variant");
            Require(wrong.Problems().Any() && wrong2.Problems().Any(),"wrongly registered variants are reported and never drawn");
            Object.Destroy(wrong);Object.Destroy(wrong2);

            // 테마별 확률
            var favored=new Dictionary<string,ElementTag>{["Fire"]=F,["Ice"]=I,["Nature"]=N,["Lightning"]=L,["Earth"]=E,["Water"]=W,["Light"]=H,["Darkness"]=D,["Wind"]=A};
            const int draws=20000;
            foreach(var theme in Resources.LoadAll<DungeonThemeData>("Themes"))
            {
                bool special=favored.TryGetValue(theme.id,out var element);
                var kind=special?DungeonKind.Elemental:theme.id=="Chaos"?DungeonKind.Balanced:DungeonKind.General;
                if(theme.kind!=kind || special && theme.favored!=element) throw new Exception("theme "+theme.id);
                const float chance=.3f;
                foreach(var race in rules.races)
                {
                    var got=new Dictionary<EnemyData,int>();
                    for(int i=0;i<draws;i++) { var d=race.Draw(theme,rules,rng).enemy;got[d]=got.GetValueOrDefault(d)+1; }
                    int varied=draws-got.GetValueOrDefault(race.basic.enemy);
                    if(Mathf.Abs(varied/(float)draws-chance)>.015f) throw new Exception($"{theme.id} {race.name} varied {varied}");
                    float sum=race.variants.Sum(v=>v.weight);
                    bool has=race.variantType==VariantType.Element && special && race.variants.Any(v=>v.enemy.Element==element);
                    foreach(var v in race.variants)
                    {
                        float want=!has?v.weight/sum:v.enemy.Element==element?.7f:.3f/(race.variants.Length-1),real=got.GetValueOrDefault(v.enemy)/(float)varied;
                        if(Mathf.Abs(real-want)>.03f) throw new Exception($"{theme.id} {v.enemy.name} {real:P1} expected {want:P1}");
                    }
                }
            }
            Require(true,"11 themes x 8 races x 20000 draws: base 70% and variant 30% in every theme, favored element 70%, others share the rest, even odds elsewhere, jobs unaffected");
            // 속성이 없는 종족만 남으면 기본형이 나온다.
            var none=Object.Instantiate(Race("Bat"));
            none.variants=Array.Empty<EnemyForm>();
            Require(Enumerable.Range(0,500).All(_=>none.Draw(Theme("Fire"),rules,rng).enemy==none.basic.enemy),"a race without usable variants stays basic");
            Object.Destroy(none);

            yield return Looks2();
        }

        // 모든 신규 몬스터의 모습. 등급을 올린 사본도 함께 확인한다.
        static IEnumerator Looks2()
        {
            yield return Stand();
            var all=Beasts();
            for(int page=0;page<2;page++)
            {
                var units=new List<EnemyController>();
                var show=page==0?all:all.Where((_,i)=>i%3==0).ToArray();
                int wide=page==0?8:6;
                for(int i=0;i<show.Length;i++)
                {
                    var unit=Foe(show[i],middle+new Vector2((i%wide-(wide-1)*.5f)*(page==0?2.3f:3.6f),(page==0?4:2)-i/wide*(page==0?2.5f:4)),m.Hero,page==0?null:d=>DungeonDifficultyData.Load().PromoteCopy(d));
                    unit.GetComponent<EnemyAI>().enabled=false;
                    units.Add(unit);
                    var half=show[i].sprite.bounds.extents*unit.VisualScale;
                    float ratio=unit.GetComponent<CircleCollider2D>().radius/Mathf.Min(half.x,half.y);
                    if(unit.Size!=(page==0?1:2) || ratio<.4f || ratio>1.05f) throw new Exception($"size {show[i].name} {unit.Size} {ratio}");
                }
                Place(middle+Vector2.down*6.5f);
                yield return Frames(20);
                foreach(var u in units)
                {
                    if(u.Data.weapon && u.Data.armed && !u.GetComponent<EnemyAttackView>().Holding) throw new Exception("idle weapon "+u.Data.id);
                    bool fx=u.TryGetComponent<EnemyElementFx>(out var e) && e.Shown;
                    if(fx!=(u.Data.Element!=ElementTag.NonElemental)) throw new Exception("element look "+u.Data.id);
                    if(page==1 && !u.GetComponent<EnemyAura>().Shown) throw new Exception("elite look "+u.Data.id);
                }
                yield return Shot(page==0?"variants":"variants_elite",page==0?5.5f:6.2f,middle);
                foreach(var u in units) Object.Destroy(u.gameObject);
                yield return Frames(2);
            }
            Require(true,"weapons, element particles and elite marks are shown");
            m.player.enabled=true;
        }

        // 실제 방에 생성된 몬스터가 테마와 등급 규칙을 따르는지 확인한다.
        static IEnumerator VariantSpawns()
        {
            var rules=DungeonDifficultyData.Load();
            var source=rules.races.SelectMany(r=>r.variants.Append(r.basic).SelectMany(v=>new[]{v.enemy,v.elite}.Where(x=>x).Select(x=>(form:x,race:r)))).GroupBy(x=>x.form.id).ToDictionary(g=>g.Key,g=>g.First());
            foreach(var plain in rules.monsters) source.TryAdd(plain.id,(plain,null));
            var themes=Resources.LoadAll<DungeonThemeData>("Themes").OrderBy(t=>t.id,StringComparer.Ordinal).ToArray();
            var met=new Dictionary<string,int>();
            var elites=new HashSet<string>();
            int basic=0,varied=0,rooms=0;
            for(int seed=1200;seed<1244;seed++)
            {
                int floor=1+seed%5;
                Restart(seed,floor,1+seed%2);
                m.Run.Themes[floor-1]=themes[seed%11];
                yield return Frames(2);
                m.player.enabled=false;
                foreach(var room in m.Run.Stage.Rooms.Where(r=>r.Type is RoomType.Elite or RoomType.Combat).OrderBy(r=>r.Type==RoomType.Elite?0:1).Take(2))
                {
                    var dir=(Vector2)(room.Links[0].Cell-room.Cell);
                    Place(Origin(room)+Vector2.Scale(dir,(Vector2)room.Cave.half-Vector2.one*4.5f)+Vector2.one*.5f);
                    yield return Until(()=>room.State==RoomState.InCombat && Enemies().Length>0 && m.Current.Spawner.Remaining==Enemies().Length,120,null);
                    var units=Enemies();
                    rooms++;
                    if(units.Length<3 || units.Length>6 || units.Count(u=>u.Data.Ranged)>rules.RangedLimit(units.Length)) throw new Exception("roster "+units.Length);
                    if(units.Count(u=>u.Data.rank==EnemyRank.Elite)!=(room.Type==RoomType.Elite?1:0)) throw new Exception("elite count in "+room.Type);
                    foreach(var u in units)
                    {
                        if(!source.TryGetValue(u.Data.id,out var from)) throw new Exception("unknown monster "+u.Data.id);
                        var (form,race)=from;
                        bool elite=u.Data.rank==EnemyRank.Elite;
                        // 종족과 다른 종류의 변이, 겹친 변이는 나올 수 없다.
                        if(u.Data.attackTags.elementTags.Length!=1 || u.Data.variant!=null || u.Data.Element!=form.Element) throw new Exception("compound "+u.Data.id);
                        if(u.Data.Element!=0 && race.variantType!=VariantType.Element) throw new Exception("element on "+u.Data.id);
                        var row=rules.ranks[m.Run.Tier];
                        double grown=Math.Round(form.maxHealth*Math.Pow(rules.healthGrowth,floor-1)*row.health,MidpointRounding.AwayFromZero);
                        float hp=Mathf.Round((float)grown*(elite?25:7.5f));
                        if(u.Health.Maximum!=hp || u.Size!=(elite?2:1)) throw new Exception($"{u.Data.id} hp {u.Health.Maximum} expected {hp} size {u.Size}");
                        float power=form.rank==EnemyRank.Normal && elite?Mathf.Round(form.attackPower*1.4f):form.attackPower;
                        float attack=(float)Math.Round(power*Math.Pow(rules.attackGrowth,floor-1)*row.attack,MidpointRounding.AwayFromZero);
                        if(u.Data.attackPower!=attack || u.Data.baseGold!=(elite?100:5) || u.Data.baseExperience!=(elite?100:20)) throw new Exception($"{u.Data.id} attack {u.Data.attackPower} expected {attack} gold {u.Data.baseGold}");
                        if(Physics2D.OverlapCircleAll(u.transform.position,u.Data.Radius-.02f).Any(h=>!h.isTrigger && h.gameObject!=u.gameObject && h.name!="Player")) throw new Exception("spawn overlap "+u.Data.id);
                        if(race) { if(form==race.basic.enemy || form==race.basic.elite) basic++; else varied++; }
                        met[form.id]=met.GetValueOrDefault(form.id)+1;
                        if(elite) elites.Add(u.Data.displayName);
                    }
                    long gold=m.Run.Gold,due=units.Sum(u=>(long)m.Run.Economy.Data.Scale(u.Data.baseGold,floor));
                    for(int i=0;i<200 && !room.Cleared;i++) { m.Hero.RestoreFull();Slay();yield return null; }
                    if(!room.Cleared) throw new Exception("room stays locked");
                    if(m.Run.Gold<gold+due) throw new Exception($"gold {gold} -> {m.Run.Gold}, due {due}");
                    yield return Settle();
                }
                m.player.enabled=true;
            }
            Require(Mathf.Abs(varied/(float)(basic+varied)-.3f)<.1f,$"spawned share of variants {varied/(float)(basic+varied):P0}");
            Require(met.Count>=30 && elites.Count>=8 && elites.All(e=>e.StartsWith("정예") && !e.StartsWith("정예 정예") || e=="엘리트 고블린"),
                $"{rooms} real rooms over 11 themes: {basic} basic and {varied} varied, {met.Count} kinds, health and size once, rewards paid, doors open; elites: {string.Join(", ",elites)}");
        }

        static EnemyController Only(string name,string title,float away)=>Foe(Beast(name),middle+Vector2.right*away,m.Hero,d=>
        {
            d.specials=d.specials.Where(s=>s.title==title).ToArray();
            d.basicWeight=title==null?2:1e-6f;
            if(title!=null) d.attackRange=.1f;
            d.moveSpeed=0;d.tactic=EnemyTactic.Approach;
        });

        // 상태이상, 장판, 연쇄 번개가 플레이어에게만 작용하는지 확인한다.
        static IEnumerator VariantEffects()
        {
            yield return Stand();
            var hero=m.Hero;
            hero.SetMaximum(1e5f);
            var body=m.Body;
            IEnumerator Struck(EnemyController unit,float away,int frames=900)
            {
                hits=0;
                for(int i=0;i<frames && hits==0;i++) { Place(middle);yield return null; }
                if(hits==0) throw new Exception("never hits "+unit.Data.id);
            }
            var statuses=new (string who,StatusEffectType type)[]{("SlimeFire",StatusEffectType.Burn),("WolfFire",StatusEffectType.Burn),("SlimePoison",StatusEffectType.Poison),("BatPoison",StatusEffectType.Poison),
                ("SlimeIce",StatusEffectType.Slow),("GolemIce",StatusEffectType.Slow),("WolfFrost",StatusEffectType.Slow),("SlimeStorm",StatusEffectType.Shock),("GolemStorm",StatusEffectType.Shock),("SpiritWater",StatusEffectType.Pressure),
                ("GolemEarth",StatusEffectType.Collapse),("GolemDark",StatusEffectType.Curse),("WolfShadow",StatusEffectType.Curse),("SpiritDark",StatusEffectType.Curse)};
            foreach(var (who,type) in statuses)
            {
                hero.RestoreFull();hero.Effects.Clear();
                var unit=Only(who,null,Mathf.Max(.95f,Beast(who).Radius+.42f));
                yield return Struck(unit,1);
                if(hero.Effects.Get(type)==null) throw new Exception($"{who} gives no {type}");
                if(unit.Health.Effects.Active.Any()) throw new Exception("own status "+who);
                Object.Destroy(unit.gameObject);
                yield return null;
            }
            Require(true,"element attacks leave burn, poison, slow, shock, pressure, collapse and curse on the player only");

            // 둔화는 이동을 늦추고 끝나면 돌아온다.
            hero.Effects.Clear();
            var slow=Beast("SlimeIce").status;
            var hit=new DamageInfo(null,hero,Faction.Enemy,new TagSet(),1,1,0,1);
            float normal=((Vector2)Call(hero,"Terrain",Vector2.zero,Vector2.right,1f)).x;
            hero.Effects.Apply(slow,new StatusEffectContext(hit));
            float slowed=((Vector2)Call(hero,"Terrain",Vector2.zero,Vector2.right,1f)).x;
            yield return Frames(200);
            Require(Mathf.Abs(slowed/normal-(1-slow.amount))<.01f && ((Vector2)Call(hero,"Terrain",Vector2.zero,Vector2.right,1f)).x==normal,"slow cuts speed and wears off");

            // 빙결은 풀린 직후 다시 걸리지 않는다.
            var ice=Only("GolemIce","얼음 충격파",1.4f);
            float freed=-10;
            int frozen=0;
            bool was=false;
            for(int i=0;i<4200 && frozen<3;i++)
            {
                Place(middle);hero.RestoreFull();
                yield return null;
                bool now=hero.Effects.Frozen;
                if(now && !was) { if(Time.time-freed<3) throw new Exception("frozen again after "+(Time.time-freed));frozen++; }
                if(!now && was) freed=Time.time;
                was=now;
            }
            Object.Destroy(ice.gameObject);
            Require(frozen>=2,"ice shockwave freezes, with a rest in between");
            for(int i=0;i<90;i++) yield return null;

            // 감전 3중첩 방전
            hero.Effects.Clear();hero.RestoreFull();
            var shock=Beast("SlimeStorm").status;
            var from=Only("SlimeStorm",null,8);
            var spark=new DamageInfo(from.gameObject,hero,Faction.Enemy,new TagSet(),1,1,0,1);
            for(int i=0;i<3;i++) hero.Effects.Apply(shock,new StatusEffectContext(spark));
            Require(hero.Current<hero.Maximum && hero.Effects.Get(StatusEffectType.Shock)==null,$"three shocks discharge for {hero.Maximum-hero.Current:0.#}");
            Object.Destroy(from.gameObject);

            // 연쇄 번개는 다시 조준하며 이어진다.
            foreach(var who in new[]{"SlimeStorm","GolemStorm","SpiritStorm"})
            {
                var unit=Only(who,"연쇄 번개",3);
                var fx=unit.GetComponent<EnemyElementFx>();
                var points=new HashSet<Vector2>();
                bool drawn=false;
                for(int i=0;i<900 && !(points.Count>=3 && unit.GetComponent<EnemyAI>().State==EnemyState.Recovery);i++)
                {
                    Place(middle+Vector2.up*Mathf.Sin(i*.02f)*2);
                    var ai=unit.GetComponent<EnemyAI>();
                    if(ai.State==EnemyState.Windup) points.Add(ai.Origin);
                    if(fx.Bolting && !drawn) { drawn=true;Time.timeScale=0;yield return Shot("chain_"+who,5f,middle);Time.timeScale=1; }
                    yield return null;
                }
                if(points.Count<3 || !drawn) throw new Exception($"chain {who} {points.Count} {drawn}");
                Object.Destroy(unit.gameObject);
                yield return null;
            }
            Require(true,"chain lightning re-aims every strike and draws its bolt");

            // 장판: 유예 뒤 피해, 밖은 안전, 같은 편은 무사, 주인이 죽으면 사라진다.
            foreach(var (who,title) in new[]{("SlimeFire","화염 장판"),("SlimePoison","독 장판"),("GolemFire","화염 충격파"),("WolfFire","화염 도약"),("BatPoison","독안개"),("SpiritFire","화염 기둥")})
            {
                hero.RestoreFull();hero.Effects.Clear();
                float away=who=="SlimeFire" || who=="BatPoison"?1.1f:2.4f;
                var unit=Only(who,title,away);
                var ally=Foe(Beast("Slime"+(who=="SlimeFire"?"Poison":"Fire")),middle+Vector2.up*1.1f,hero);
                ally.GetComponent<EnemyAI>().enabled=false;
                EnemyPool pool=null;
                for(int i=0;i<900 && !pool;i++) { Place(middle);yield return null;pool=Object.FindAnyObjectByType<EnemyPool>(); }
                if(!pool) throw new Exception("no pool "+who);
                unit.GetComponent<EnemyAI>().enabled=false;
                float life=unit.Data.specials[0].pool,allyHp=ally.Health.Current,ownHp=unit.Health.Current;
                var spot=(Vector2)pool.transform.position;
                if(pool.RimColor.r<.9f || pool.RimColor.g>.2f) throw new Exception("pool rim");
                hits=0;
                for(int i=0;i<24;i++) { Place(spot);yield return null; }
                if(hits>0) throw new Exception("no grace "+who);
                Time.timeScale=0;yield return Shot("pool_"+who,5f,middle);Time.timeScale=1;
                for(int i=0;i<60;i++) { Place(spot);yield return null; }
                int inside=hits;
                var burning=hero.Effects.Get(unit.Data.Element==ElementTag.Fire?StatusEffectType.Burn:StatusEffectType.Poison);
                hits=0;
                for(int i=0;i<40;i++) { Place(spot+Vector2.down*(pool.Radius+.4f));yield return null; }
                if(inside is <1 or >3 || burning==null || hits>0) throw new Exception($"pool {who} inside {inside} outside {hits}");
                if(ally.Health.Current!=allyHp || unit.Health.Current!=ownHp) throw new Exception("pool hurts monsters "+who);
                if(who=="SlimeFire") { unit.Health.TakeDamage(new DamageInfo(null,unit.Health,Faction.Player,new TagSet(),1e9f,1,0,1));yield return Frames(3); }
                else { for(int i=0;i<life*60+10 && pool;i++) yield return null; }
                if(pool) throw new Exception("pool stays "+who);
                if(unit) Object.Destroy(unit.gameObject);
                Object.Destroy(ally.gameObject);
                yield return Frames(2);
            }
            Require(true,"fire and poison pools wait half a second, hurt only the player inside, and vanish in time or with their owner");

            // 몸이 닿는 것만으로는 다치지 않는다.
            hits=0;
            foreach(var kind in Beasts())
            {
                var unit=Foe(kind,middle,hero,d=>d.moveSpeed=0);
                unit.GetComponent<EnemyAI>().enabled=false;
                for(int i=0;i<10;i++) { Place(middle);yield return null; }
                Object.Destroy(unit.gameObject);
            }
            Require(hits==0,"touching a monster does no damage");
            m.player.enabled=true;
        }
    }
}
