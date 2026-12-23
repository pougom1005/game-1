using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DarkFantasy.Data;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace DarkFantasy.Tests
{
    // 차단벽 표시, 몬스터 그림과 예고 색, 몬스터의 자기 피해, 장착 칸이 가득 찼을 때의 획득 검사
    public static partial class WorldChecks
    {
        // ---------------------------------------------------------------- 전투 중 차단벽

        // 카메라로 실제로 그려 차단벽을 켰을 때와 껐을 때 달라지는 픽셀 비율을 잰다.
        static float Painted(RoomDoor door)
        {
            var cam=Camera.main;
            var place=cam.transform.position;
            float ortho=cam.orthographicSize;
            Color32[] Render()
            {
                var target=RenderTexture.GetTemporary(64,64,24);
                cam.targetTexture=target;
                cam.orthographicSize=Mathf.Max(door.barrier.size.x,door.barrier.size.y)*.5f;
                cam.transform.position=new Vector3(door.transform.position.x,door.transform.position.y,place.z);
                cam.Render();
                RenderTexture.active=target;
                var image=new Texture2D(64,64,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,64,64),0,0);
                RenderTexture.active=null;
                cam.targetTexture=null;
                RenderTexture.ReleaseTemporary(target);
                var pixels=image.GetPixels32();
                Object.DestroyImmediate(image);
                return pixels;
            }
            var shown=Render();
            door.tile.enabled=false;
            var hidden=Render();
            door.tile.enabled=true;
            cam.orthographicSize=ortho;
            cam.transform.position=place;
            int changed=0;
            for(int i=0;i<shown.Length;i++)
                if(Mathf.Abs(shown[i].r-hidden[i].r)+Mathf.Abs(shown[i].g-hidden[i].g)+Mathf.Abs(shown[i].b-hidden[i].b)>24) changed++;
            // 화면은 긴 변에 맞춘 정사각형이므로 실제 차단벽 면적으로 나눈다.
            var size=door.barrier.size;
            return changed/(64f*64*Mathf.Min(size.x,size.y)/Mathf.Max(size.x,size.y));
        }

        static IEnumerator Barriers()
        {
            var sides=new Dictionary<Vector2Int,int>();
            var themes=new HashSet<string>();
            int rooms=0;
            float least=1;
            int buried=0;
            for(int seed=700;seed<712;seed++)
            {
                Restart(seed,1+seed%5,1+seed%5);
                yield return Frames(3);
                m.player.enabled=false;
                themes.Add(m.Run.Theme.id);
                foreach(var c in m.GetComponentsInChildren<RoomController>().Where(c=>c.Room.Combat))
                {
                    var before=c.Room.State;
                    var doors=c.doors.Where(d=>d.gameObject.activeInHierarchy).ToArray();
                    if(doors.Length!=c.Room.Links.Count) throw new Exception("doors do not match passages");
                    Set(c.Room,"State",RoomState.InCombat);
                    Call(c,"RefreshDoors");
                    Physics2D.SyncTransforms();
                    foreach(var d in doors)
                    {
                        if(d.Open || !d.barrier.enabled || !d.tile.enabled || !d.tile.sprite) throw new Exception("barrier state");
                        if(Vector2.Distance(d.tile.bounds.center,d.barrier.bounds.center)>.01f || Vector2.Distance(d.tile.bounds.size,d.barrier.bounds.size)>.01f)
                            throw new Exception($"barrier picture {d.tile.bounds} collider {d.barrier.bounds}");
                        // 통로를 끝에서 끝까지 막는지 확인한다.
                        bool across=d.direction.x!=0;
                        for(float t=-c.Room.Cave.width*.5f+.1f;t<c.Room.Cave.width*.5f;t+=.2f)
                            if(!d.barrier.OverlapPoint((Vector2)d.transform.position+(across?new Vector2(0,t):new Vector2(t,0)))) throw new Exception("gap in barrier");
                        // 암벽, 바닥 등 같은 자리에 그려지는 것보다 확실히 앞에 있어야 한다.
                        foreach(var other in m.GetComponentsInChildren<SpriteRenderer>())
                            if(other!=d.tile && other.enabled && !other.GetComponentInParent<Health>() && !other.GetComponentInParent<RoomDoor>() &&
                                other.sortingOrder>=d.tile.sortingOrder && other.bounds.Intersects(d.tile.bounds)) throw new Exception("barrier hidden by "+other.name);
                        float painted=Painted(d);
                        least=Mathf.Min(least,painted);
                        if(painted<.7f) throw new Exception($"barrier not visible {painted:P0} {m.Run.Theme.id} {d.direction}");
                        // 대조: 암벽과 같은 순서(-3)였던 이전 설정에서 얼마나 보였는지 함께 잰다.
                        int order=d.tile.sortingOrder;
                        d.tile.sortingOrder=-3;
                        if(Painted(d)<.7f) buried++;
                        d.tile.sortingOrder=order;
                        sides[d.direction]=sides.GetValueOrDefault(d.direction)+1;
                    }
                    Set(c.Room,"State",RoomState.Cleared);
                    Call(c,"RefreshDoors");
                    Physics2D.SyncTransforms();
                    foreach(var d in doors)
                    {
                        if(!d.Open || d.barrier.enabled || d.tile.enabled) throw new Exception("barrier remains");
                        if(Physics2D.OverlapCircleAll(d.transform.position,.4f).Any(h=>!h.isTrigger && !h.GetComponentInParent<Health>())) throw new Exception("invisible wall after combat");
                    }
                    Set(c.Room,"State",before);
                    Call(c,"RefreshDoors");
                    rooms++;
                }
                m.player.enabled=true;
            }
            Require(sides.Count==4 && sides.Values.All(n=>n>=5) && rooms>30,
                $"barriers drawn over the cave in {rooms} combat rooms, {themes.Count} themes, least {least:P0} painted, "+string.Join(" ",sides.Select(s=>s.Key+"x"+s.Value)));

            Debug.Log($"WORLD OK control: with the old order {buried} of {sides.Values.Sum()} barriers were hidden by the cave picture");

            // 걸어 들어가 실제 전투로 닫히고, 처치하면 열린다.
            Restart(705,1,1);
            yield return Frames(3);
            m.player.enabled=false;
            var room=m.Run.Stage.Rooms.Where(r=>r.Type is RoomType.Combat or RoomType.Elite).OrderByDescending(r=>r.Links.Count).First();
            Place(Origin(room)+Vector2.one*.5f);
            yield return Until(()=>room.State==RoomState.InCombat,60,"combat starts");
            var here=m.Current;
            var live=here.doors.Where(d=>d.gameObject.activeInHierarchy).ToArray();
            Require(live.All(d=>d.tile.isVisible || d.tile.enabled) && live.All(d=>d.barrier.enabled==d.tile.enabled && d.tile.enabled),live.Length+" entrances closed");
            m.Hero.RestoreFull();
            yield return Shot("barriers",room.Cave.half.y+1.5f,Origin(room));
            for(int i=0;i<200 && !room.Cleared;i++) { Slay();m.Hero.RestoreFull();yield return null; }
            Require(room.Cleared && live.All(d=>d.Open && !d.tile.enabled && !d.barrier.enabled),"entrances reopen after combat");
            m.player.enabled=true;
            yield return Settle();
        }

        // ---------------------------------------------------------------- 몬스터 그림과 예고 색

        static IEnumerator Looks()
        {
            var kinds=Monsters();
            Require(kinds.Length==13 && kinds.Select(k=>k.sprite).Distinct().Count()==13 && kinds.All(k=>k.sprite && k.icon==k.sprite && k.windupPose && k.strikePose),"13 monsters each with their own picture and poses");
            Require(DungeonDifficultyData.Load().finalBoss==kinds.Single(k=>k.name=="FinalBoss"),"final boss uses its own data");
            var boss=kinds.Single(k=>k.name=="Boss");
            var end=kinds.Single(k=>k.name=="FinalBoss");
            Require(boss.maxHealth==end.maxHealth && boss.attackPower==end.attackPower && boss.defense==end.defense && boss.attackRange==end.attackRange && boss.windup==end.windup,"final boss keeps the boss stats");
            yield return Stand();
            var hero=m.Hero;
            foreach(var kind in kinds)
            {
                hero.RestoreFull();
                var unit=Foe(kind,middle+Vector2.left*Gap(kind),hero);
                var circle=unit.GetComponent<CircleCollider2D>();
                var body=unit.GetComponentsInChildren<SpriteRenderer>().First(s=>s.name=="Visual");
                var half=kind.sprite.bounds.extents*kind.VisualScale;
                if(body.sprite!=kind.sprite || Mathf.Abs(circle.radius-kind.Radius)>.001f || circle.isTrigger) throw new Exception("body "+kind.name);
                // 충돌 범위가 그림 밖으로 나가지 않고 너무 작지도 않아야 한다.
                float ratio=circle.radius/Mathf.Min(half.x,half.y);
                if(ratio<.5f || ratio>1.05f) throw new Exception($"collider {kind.name} {ratio:0.00}");
                if(unit.transform.Find("HealthAnchor").localPosition.y<half.y) throw new Exception("damage number inside the body "+kind.name);
                var ai=unit.GetComponent<EnemyAI>();
                var view=unit.GetComponent<EnemyAttackView>();
                Color first=default,late=default;
                bool pose=false,gone=false;
                for(int i=0;i<600 && !gone;i++)
                {
                    Place(middle);
                    hero.RestoreFull();
                    yield return null;
                    if(ai.State==EnemyState.Windup && ai.Progress is >.15f and <.6f) first=view.WarningColor;
                    if(ai.State==EnemyState.Attack && !ai.Struck) late=view.WarningColor;
                    pose|=body.sprite==kind.windupPose;
                    if(!ai.Struck) continue;
                    yield return null;
                    if(view.Telegraphing) throw new Exception("telegraph after the blow "+kind.name);
                    gone=true;
                }
                static bool Red(Color c)=>c.r>.9f && c.g<.2f && c.b<.2f;
                if(!gone || !pose || !Red(first) || !Red(late) || first.a>.6f || late.a<.85f || late.g>=first.g) throw new Exception($"telegraph {kind.name} {first} {late}");
                Object.Destroy(unit.gameObject);
                yield return null;
            }
            Require(true,"every rank: translucent red windup, vivid red before the blow, removed after it");
            m.player.enabled=true;
        }

        // 몸이 커진 보스도 벽에 걸리지 않고 플레이어에게 다가온다.
        static IEnumerator BigChase()
        {
            yield return Stand();
            var room=m.Run.Stage.Rooms.First(r=>r.Type==RoomType.MiniBoss);
            var spots=new List<Vector2>();
            for(int y=0;y<room.Cave.H;y++) for(int x=0;x<room.Cave.W;x++)
                if(room.Cave.Clear(new Vector2Int(x,y),1)) spots.Add(Origin(room)+room.Cave.Center(x,y));
            var rng=new System.Random(9);
            int chased=0;
            foreach(var kind in Monsters().Where(k=>k.Radius>.45f)) for(int n=0;n<4;n++)
            {
                var from=spots[rng.Next(spots.Count)];
                var goal=spots.OrderByDescending(p=>(p-from).sqrMagnitude).Skip(rng.Next(20)).First();
                Place(goal);
                yield return Frames(2);
                var unit=Foe(kind,from,m.Hero);
                float best=99;
                float reach=kind.attackRange+kind.ReachBonus+.1f;
                for(int i=0;i<1500 && best>reach;i++)
                {
                    m.Hero.RestoreFull();
                    Place(goal);
                    yield return null;
                    best=Mathf.Min(best,((Vector2)unit.transform.position-goal).magnitude);
                }
                if(best>reach) throw new Exception($"{kind.name} stuck at {unit.transform.position} goal {goal}, {best:0.0} away");
                chased++;
                Object.Destroy(unit.gameObject);
                yield return null;
            }
            Require(chased>=16,chased+" large monsters reach the far side of the room");
            m.player.enabled=true;
        }

        // ---------------------------------------------------------------- 자기 공격 피해

        static IEnumerator SelfDamage(int first,int end)
        {
            yield return Stand();
            var hero=m.Hero;
            foreach(var kind in Monsters().Skip(first).Take(end-first))
            {
                bool boss=kind.rank==EnemyRank.Boss;
                hero.RestoreFull();
                hero.Effects.Clear();
                Place(middle);
                // 같은 몬스터 둘을 공격 범위가 겹치도록 붙여 놓고 플레이어는 공격하지 않는다.
                var pair=new[]{Foe(kind,middle+Vector2.left*Gap(kind),hero,d=>{ if(boss) d.allowedPhases=7; }),Foe(kind,middle+Vector2.up*Gap(kind),hero)};
                if(boss) pair[0].Health.TakeDamage(new DamageInfo(null,pair[0].Health,Faction.Player,new TagSet(),8.5e5f,1,0,1));
                var level=pair.Select(u=>u.Health.Current).ToArray();
                var used=new HashSet<string>();
                int blows=0,taken=0;
                hits=0;
                bool was=false;
                int goal=boss?14:6;
                for(int i=0;i<2600 && blows<goal;i++)
                {
                    Place(middle);
                    hero.RestoreFull();
                    yield return null;
                    var ai=pair[0].GetComponent<EnemyAI>();
                    if(ai.Struck && !was) { blows++;used.Add(ai.Strike.title+ai.Strike.shape+ai.Strike.range); }
                    was=ai.Struck;
                    for(int u=0;u<2;u++) if(pair[u].Health.Current!=level[u]) taken++;
                }
                if(blows<goal || taken>0 || hits==0) throw new Exception($"{kind.name} blows {blows} own damage {taken} player hits {hits}");
                if(boss && used.Count<4 && kind.name!="MiniBoss" || kind.name=="MiniBoss" && used.Count<5) throw new Exception(kind.name+" used only "+used.Count);
                Debug.Log($"WORLD OK {kind.name}: {blows} blows with {used.Count} attacks hit the player {hits} times, own side lost no health");

                // 진영 값이 잘못되어도 소유자 검사로 막히고, 플레이어의 공격은 그대로 들어간다.
                var self=pair[0].Health;
                float Take(GameObject by,Faction team,Health to)=>to.TakeDamage(new DamageInfo(by,to,team,new TagSet(),500,1,0,1)).FinalDamage;
                var part=self.transform.GetChild(0).gameObject;
                if(Take(self.gameObject,Faction.Enemy,self)+Take(self.gameObject,Faction.Neutral,self)+Take(self.gameObject,Faction.Player,self)+Take(part,Faction.Neutral,self)>0) throw new Exception("own attack hurts "+kind.name);
                if(Take(self.gameObject,Faction.Enemy,pair[1].Health)>0) throw new Exception("friendly fire "+kind.name);
                if(Take(m.player.gameObject,Faction.Player,self)<=0) throw new Exception("player cannot hurt "+kind.name);
                foreach(var u in pair) Object.Destroy(u.gameObject);
                yield return Frames(2);
            }

        }

        // 실제 전투와 같이 자동 스킬과 상태이상이 켜진 채 보스가 공격하면, 줄어든 체력은 모두 플레이어의 피해다.
        static IEnumerator LiveBoss()
        {
            yield return Stand();
            var hero=m.Hero;
            Fill(0);
            foreach(var s in skills) m.player.Equip(s);
            m.player.enabled=true;
            var lord=Foe(Monsters().Single(k=>k.name=="FinalBoss"),middle+Vector2.left*1.7f,hero,d=>d.allowedPhases=7);
            var mind=lord.GetComponent<EnemyAI>();
            var causes=new Dictionary<string,int>();
            int foreign=0,during=0;
            float sum=0,start=lord.Health.Current;
            lord.Health.Damaged+=r=>
            {
                string cause=r.Info.Cause.ToString();
                causes[cause]=causes.GetValueOrDefault(cause)+1;
                sum+=r.FinalDamage;
                if(r.Info.SourceTeam!=Faction.Player || r.Info.Attacker!=m.player.gameObject) foreign++;
                if(mind.State is EnemyState.Windup or EnemyState.Attack) during++;
            };
            hits=0;
            for(int i=0;i<1500;i++) { Place(middle);hero.RestoreFull();yield return null; }
            Require(foreign==0 && during>0 && hits>0 && Mathf.Abs(start-lord.Health.Current-sum)<sum*.02f+1,
                $"live fight: every lost point came from the player ({string.Join(", ",causes.Select(c=>c.Key+" "+c.Value))}), {during} of them while the boss was attacking");
            Object.Destroy(lord.gameObject);
            Fill(0);
            yield return Frames(3);
        }

        // ---------------------------------------------------------------- 장착 칸이 가득 찼을 때의 획득

        static void FillWorn()
        {
            Fill(Worn);
            if(m.player.Slots.FirstEmpty(false)>=0 || m.player.Slots.StoredUsed!=0) throw new Exception("15 equipped");
        }
        static void FillAll()
        {
            Fill(All);
            if(m.player.Slots.Free!=0) throw new Exception("25 held");
        }
        static SharedSlots.Entry[] Held()=>Enumerable.Range(0,All).Select(i=>m.player.Slots[i]).ToArray();
        static InventoryBagView View()=>Object.FindAnyObjectByType<InventoryBagView>();
        static string Shown()=>string.Join("\n",View().window.Find("Trade").GetComponentsInChildren<Text>().Select(t=>t.text));

        static IEnumerator Replacing()
        {
            Restart(11,1,1);
            yield return Frames(4);
            Arena();
            m.player.enabled=true;
            m.player.enabled=false;
            var slots=m.player.Slots;
            var synergy=m.player.Synergies;
            var economy=m.Run.Economy;

            // 빈 장착 칸이 있으면 창을 열지 않고 바로 장착한다.
            Fill(Worn-1);
            bool? result=null;
            Require(bag.Acquire(skills[0],ItemSource.Event,ok=>result=ok) && result==true && slots[Worn-1].Item==skills[0] && bag.Hidden && Time.timeScale==1,"empty slot equips at once");
            // 장착 칸만 찼으면 보관 칸에 들어가고 가방은 열리지 않는다.
            for(int i=Worn;i<All;i++)
            {
                result=null;
                if(!bag.Acquire(skills[0],ItemSource.Event,ok=>result=ok) || result!=true || slots[i]?.Item!=skills[0] || slots[i].Skill.Active || !bag.Hidden) throw new Exception("auto store "+i);
            }
            Require(slots.Free==0 && Time.timeScale==1,"equipped full: ten more go straight into storage, inactive, bag closed");

            // 이벤트 보상
            FillAll();
            var before=Held();
            var item=skills[0];
            Require(bag.Acquire(item,ItemSource.Event) && bag.Comparing && !bag.Hidden && Time.timeScale==0,"event reward opens the bag by itself");
            yield return Frames(2);
            string text=Shown();
            Require(text.Contains("획득 대기") && text.Contains(item.displayName) && text.Contains("교체 대상") && text.Contains(slots[0].Item.displayName) &&
                text.Contains(item.description) && text.Contains(slots[0].Item.description) && text.Contains("시너지 변화"),"new item, target and synergy shown together");
            var relicAt=slots.Equipped(SharedItemType.Relic).First();
            int relicSlot=relicAt.Slot;
            bag.Select(relicSlot);
            yield return Frames(2);
            Require(Shown().Contains(ItemStyleData.NameOf(((RelicData)relicAt.Item).rarity)) && Shown().Contains(relicAt.Item.displayName),"relic grade and details of the target");
            yield return Shot("replace");
            yield return Tap(Key.Escape);
            yield return Frames(2);
            Require(bag.Hidden && Held().SequenceEqual(before) && Time.timeScale==1,"cancel keeps the bag as it was");
            bag.Acquire(item,ItemSource.Event);
            yield return Frames(2);
            bag.Select(relicSlot);
            Click(View().confirm.name);
            yield return Frames(3);
            Require(slots[relicSlot].Item==item && slots[relicSlot].Skill.Active && !relicAt.Relic.Active && slots.Used==All &&
                !m.Rewards.Active && bag.Hidden && Time.timeScale==1,"skill replaces a relic and the game resumes");

            // 미리보기는 실제 교체 뒤의 집계와 항상 같다.
            var rng=new System.Random(3);
            int same=0,moved=0;
            foreach(var next in skills.Cast<SharedItemData>().Concat(relics).Concat(skills).Concat(skills))
            {
                FillAll();
                if(!m.player.CanAcquire(next,ItemSource.Event) || bag.Acquire(next,ItemSource.Event)==false) continue;
                int at=rng.Next(All);
                bag.Select(at);
                object[] args={next,at,false};
                var plan=((TagCounter)View().GetType().GetMethod("After",Any).Invoke(View(),args)).Counts();
                var old=synergy.Tags.Counts();
                if(!bag.ConfirmReplacement()) throw new Exception("confirm "+next.name+" "+at);
                if(!plan.SequenceEqual(synergy.Tags.Counts())) throw new Exception("preview differs "+next.name+" at "+at);
                if(at>=Worn && !old.SequenceEqual(plan)) throw new Exception("stored item gives tags");
                if(!old.SequenceEqual(plan)) moved++;
                if(!bag.Hidden || Time.timeScale!=1 || slots[at].Item!=next) throw new Exception("event close");
                same++;
            }
            Require(same>25 && moved>8,$"synergy preview equals the result in {same} replacements, {moved} changed tags");

            // 보관 칸의 아이템과 바꾸면 효과와 시너지는 없다.
            FillAll();
            var life=relics.First(r=>r.id=="ImmortalHeart");
            var steel=slots.Equipped().First(e=>e.Skill!=null);
            int steelSlot=steel.Slot;
            for(int i=0;i<All;i++) if(slots[i].Item==life) m.player.TryReplace(i,skills[1],out _);
            float health=m.player.Stats.Final.maxHealth;
            var tags=synergy.Tags.Counts();
            Require(bag.Acquire(life,ItemSource.Event,ok=>result=ok),"event offer opens");
            bag.Select(20);
            yield return Frames(2);
            Require(Shown().Contains("시너지를 제공하지 않습니다"),"storage note");
            yield return Shot("replace_storage");
            yield return Tap(Key.Enter);
            Require(slots[20].Item==life && slots.Used==All && m.player.Stats.Final.maxHealth==health && synergy.Tags.Counts().SequenceEqual(tags) && bag.Hidden && Time.timeScale==1,"stored item stays inactive");
            Require(!m.player.CanAcquire(life,ItemSource.Event) && !bag.Acquire(life,ItemSource.Event) && bag.Hidden,"duplicate relic refused");

            // 유물 효과와 스킬 재사용 대기시간은 교체 즉시 바뀐다.
            m.player.TryReplace(20,skills[1],out _);
            bag.Acquire(life,ItemSource.Event,ok=>result=ok);
            bag.Select(steelSlot);
            bag.ConfirmReplacement();
            Require(result==true && slots[steelSlot].Relic?.Active==true && m.player.Stats.Final.maxHealth>health*1.1f && !steel.Skill.Active,
                $"relic effect starts when it replaces a skill, health {health} -> {m.player.Stats.Final.maxHealth}, {result} {slots[steelSlot].Item.name} {steel.Skill.Active}");
            float with=m.player.Stats.Final.maxHealth;
            bag.Acquire(skills[2],ItemSource.Event);
            bag.Select(steelSlot);
            bag.ConfirmReplacement();
            var fresh=slots[steelSlot].Skill;
            Require(m.player.Stats.Final.maxHealth<with && fresh.Active && fresh!=steel.Skill && Mathf.Abs(fresh.FinalCooldown-m.player.Cooldown(skills[2]))<.02f,"relic effect ends, new skill starts its own cooldown");
            bag.Acquire(skills[2],ItemSource.Event);
            bag.Select(slots.Equipped(SharedItemType.Relic).First().Slot);
            tags=synergy.Tags.Counts();
            bag.ConfirmReplacement();
            Require(slots.SkillCount(skills[2].id)>=2 && Enumerable.Range(0,TagCounter.Kinds).All(k=>synergy.Tags.Count(k)<=tags[k]),"duplicate skill allowed, tag counted once");

            // 이벤트 획득을 취소
            result=null;
            before=Held();
            Require(bag.Acquire(skills[0],ItemSource.Event,ok=>result=ok) && Time.timeScale==0,"event pauses");
            yield return Frames(2);
            Click(View().cancel.name);
            Require(result==false && bag.Hidden && Time.timeScale==1 && Held().SequenceEqual(before),"event cancelled");
            bag.Acquire(skills[0],ItemSource.Event,ok=>result=ok);
            result=null;
            yield return Frames(2);
            yield return Tap(Key.Escape);
            Require(result==false && bag.Hidden && Time.timeScale==1 && Held().SequenceEqual(before),"event cancelled by key");

            // 상점: 취소하면 골드가 그대로이고 확정할 때만 빠진다.
            FillAll();
            before=Held();
            Set(m.Run,"Gold",100000);
            var shop=(RewardOffer)Call(economy,"Shop",m.Current.Room);
            Call(m.Rewards,"Show",shop);
            int pick=Enumerable.Range(0,shop.Items.Count).First(i=>economy.CanReceive(shop,i));
            m.Rewards.Select(pick);
            yield return Frames(2);
            Click("구매");
            yield return Frames(2);
            Require(bag.Comparing && m.Run.Gold==100000,"shop opens the bag before paying");
            bag.CancelReplacement();
            yield return Frames(3);
            Require(m.Rewards.Active && m.Run.Gold==100000 && !shop.Sold(pick) && Held().SequenceEqual(before),"shop cancelled, nothing paid");
            m.Rewards.Select(pick);
            yield return Frames(2);
            Click("구매");
            yield return Frames(2);
            bag.Select(4);
            bag.ConfirmReplacement();
            yield return Frames(3);
            Require(slots[4].Item==shop.Items[pick] && m.Run.Gold==100000-m.economyData.Price(shop.Items[pick]) && shop.Sold(pick) && Time.timeScale==0,"shop bought into the chosen slot");
            m.Rewards.Close();
            yield return Frames(2);
            Require(Time.timeScale==1 && bag.Hidden,"shop resumes");


            m.player.enabled=true;
            Fill(0);
        }
    }
}
