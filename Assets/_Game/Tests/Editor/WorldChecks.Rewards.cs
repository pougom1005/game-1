using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DarkFantasy.Data;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace DarkFantasy.Tests
{
    // 장착과 보관 칸이 모두 찼을 때만 가방을 열어 보상을 실제 마우스로 끌어 교체, 보관, 포기하는 검사
    public static partial class WorldChecks
    {
        // 획득 대기 목록의 줄. 번호를 생략하면 고른 보상, 없으면 처리하지 않은 첫 보상이다.
        static BagRow[] Offers()=>View().window.GetComponentsInChildren<BagRow>().Where(r=>r.name=="Reward").ToArray();
        static BagRow Offer(int i)=>Offers().FirstOrDefault(r=>r.Index==1000+i);
        static BagRow Card()
        {
            var list=Offers();
            int pending=(int)m.Rewards.GetType().GetProperty("Pending",Any).GetValue(m.Rewards);
            return list.FirstOrDefault(r=>r.Index==1000+pending) ?? list.FirstOrDefault(r=>r.claim.gameObject.activeSelf);
        }
        static Vector2 Bin()=>ScreenOf(Read<Image>(View(),"trash"));
        static Vector2 Cell(int i)=>ScreenOf(View().slots[i]);
        static RewardOffer Box(RoomType type)
        {
            // 상자 규칙만 바꿔 네 종류의 상자를 같은 방에서 연다.
            var offer=(RewardOffer)Activator.CreateInstance(typeof(RewardOffer),Any,null,new object[]{ItemSource.Chest,m.economyData.Chest(type),type+" 상자",0,0},null);
            Set(m.Run.Stage.Rooms.First(r=>r.Combat),"Chest",offer);
            return offer;
        }
        static IEnumerator Sure(string name="확인") { yield return Frames(2);Click(name);yield return Frames(3); }
        static IEnumerator Choose(int i) { m.Rewards.Select(i);yield return Frames(2);Click("획득");yield return Frames(3); }

        static IEnumerator RewardBag()
        {
            Restart(11,1,1);
            yield return Frames(4);
            Arena();
            var slots=m.player.Slots;
            var economy=m.Run.Economy;
            var synergy=m.player.Synergies;
            var view=View();
            int[] Tags()=>synergy.Tags.Counts();
            int Records()=>Campaign.Record.discoveries.Sum(d=>d.count);
            // 획득 대기 화면: 가방이 열려 있고 게임은 멈춰 있다.
            void Waiting(string at) { if(Time.timeScale!=0 || bag.Hidden || !m.Rewards.Active || !Card()) throw new Exception("not waiting "+at); }
            // 보상 목록 화면: 가방은 닫혀 있고 게임은 멈춰 있다.
            void Listing(string at) { if(Time.timeScale!=0 || !bag.Hidden || !m.Rewards.Active) throw new Exception("not listing "+at); }
            void Resumed(string at) { if(Time.timeScale!=1 || !bag.Hidden || m.Rewards.Active) throw new Exception("not resumed "+at); }

            // ---- 장착 칸이 하나라도 비었으면 보관함이 가득 차 있어도 가방을 열지 않는다.
            foreach(int hole in new[]{0,7,14})
            {
                Fill(All);
                m.player.Unequip(hole);
                yield return Raise();
                Listing("empty slot");
                var pick=m.Rewards.Current.Items[2];
                yield return Choose(2);
                Resumed("empty slot");
                if(slots[hole].Item!=pick || !slots[hole].Skill.Active || slots.Used!=All) throw new Exception("auto equip "+hole);
            }
            Require(true,"one empty equipped slot: the skill goes there and the bag stays closed");
            // 장착 칸이 모두 찼으면 빈 보관 칸에 들어가고 가방은 열리지 않는다.
            foreach(int hole in new[]{Worn,20,All-1})
            {
                FillAll();
                m.player.Unequip(hole);
                var worn=Tags();
                yield return Raise();
                m.Rewards.Select(1);
                yield return Frames(2);
                if(!Object.FindObjectsByType<Text>().Any(t=>t.isActiveAndEnabled && t.text.Contains("보관함에 넣습니다") && t.text.Contains("1칸"))) throw new Exception("storage notice");
                var pick=m.Rewards.Current.Items[1];
                yield return Choose(1);
                Resumed("auto store");
                if(slots[hole].Item!=pick || slots[hole].Skill.Active || slots.Used!=All || !worn.SequenceEqual(Tags())) throw new Exception("auto store "+hole);
            }
            Require(true,"equipped full: the skill goes to storage, inactive and without tags, bag stays closed");
            FillAll();
            yield return Raise();
            var offer=m.Rewards.Current;
            Listing("cards first");
            var before=Held();
            yield return Choose(0);
            Waiting("full");
            var item=offer.Items[0];
            var desk=Read<RectTransform>(view,"desk");
            var shown=string.Join("\n",desk.GetComponentsInChildren<Text>().Select(t=>t.text));
            Require(shown.Contains("획득 대기") && shown.Contains(item.displayName) && shown.Contains(item.description) && shown.Contains(InventoryTags(item)) && Held().SequenceEqual(before) && !offer.Complete,
                "full slots: the bag opens and only the chosen skill waits, nothing gained yet");
            Require(ScreenOf(Card()).x<view.slots.Min(s=>ScreenOf(s).x) && view.slots.Skip(Worn).Max(s=>ScreenOf(s).y)<view.slots.Take(Worn).Min(s=>ScreenOf(s).y) && Bin().x>view.slots.Max(s=>ScreenOf(s).x),"waiting area left, slots right of it, storage below, trash beside the slots");
            yield return Shot("pending_level");

            // 마우스를 올리면 설명이 나온다.
            var popup=Read<RectTransform>(view,"popup");
            pointer=new MouseState{position=Cell(1)};
            yield return Frames(3);
            var held=(RelicData)slots[1].Item;
            shown=string.Join("\n",popup.GetComponentsInChildren<Text>().Select(t=>t.text));
            Require(popup.gameObject.activeSelf && shown.Contains(held.displayName) && shown.Contains(ItemStyleData.NameOf(held.rarity)) && shown.Contains(held.description) && shown.Contains(InventoryTags(held)),"hover describes a held item");
            // 찍는 동안에는 캔버스가 바뀌어 마우스 위치를 쓸 수 없으므로 같은 처리를 직접 부른다.
            pointer=new MouseState{position=new Vector2(3,3)};
            yield return Frames(3);
            view.slots[1].Hover();
            yield return Shot("pending_hover");
            view.slots[1].Leave();

            // 잘못된 위치
            foreach(var at in new[]{new Vector2(3,3),ScreenOf(desk)+Vector2.down*20,ScreenOf(Card())+Vector2.up*10})
            {
                yield return Drag(ScreenOf(Card()),at,0);
                Waiting("drop outside");
                if(!Held().SequenceEqual(before) || view.Confirming || m.Rewards.Current!=offer) throw new Exception("dropped at "+at);
            }
            // 끄는 도중에는 ESC, V, 닫기로 화면이 닫히지 않고 그림이 마우스를 따라온다.
            var ghost=Read<BagCell>(view,"ghost");
            pointer=new MouseState{position=ScreenOf(Card())};
            yield return Frames(2);
            pointer=pointer.WithButton(MouseButton.Left);
            yield return Frames(2);
            foreach(var at in new[]{Cell(6),new Vector2(3,3)})
            {
                pointer=new MouseState{position=at}.WithButton(MouseButton.Left);
                yield return Frames(3);
                if(!ghost.gameObject.activeSelf || (ScreenOf(ghost)-at).magnitude>3 || popup.gameObject.activeSelf) throw new Exception("ghost "+ScreenOf(ghost)+" "+at);
            }
            yield return Tap(Key.Escape);
            yield return Tap(Key.E);
            bag.Close();
            m.Rewards.Close();
            Waiting("keys while dragging");
            Require(ghost.gameObject.activeSelf && Held().SequenceEqual(before),"dragged card follows the mouse and nothing closes the bag");
            pointer=new MouseState{position=new Vector2(3,3)};
            yield return Frames(3);
            Require(!ghost.gameObject.activeSelf && Card().GetComponent<CanvasGroup>().alpha==1,"dropping outside returns the card");

            // 돌아가면 보상이 그대로 남아 다른 카드를 고를 수 있다.
            yield return Tap(Key.Escape);
            Listing("back");
            Require(m.Rewards.Current==offer && Held().SequenceEqual(before) && Find("획득"),"going back keeps the three cards");

            // ---- 교체 확인과 취소
            yield return Choose(1);
            item=offer.Items[1];
            var tags=Tags();
            yield return Drag(ScreenOf(Card()),Cell(3),0);
            Require(view.Confirming && TextHas(before[3].Item.displayName+"   →   "+item.displayName) && Held().SequenceEqual(before),"replacing asks first");
            yield return Shot("pending_replace");
            yield return Sure("취소");
            Waiting("cancel");
            Require(Held().SequenceEqual(before) && before[3].Relic.Active && tags.SequenceEqual(Tags()) && !offer.Complete,"cancel keeps the bag as it was");
            yield return Drag(ScreenOf(Card()),Cell(3),0);
            object[] args={item,3,false};
            var plan=((TagCounter)view.GetType().GetMethod("After",Any).Invoke(view,args)).Counts();
            yield return Sure();
            Resumed("replaced");
            Require(slots[3].Item==item && slots[3].Skill.Active && !before[3].Relic.Active && slots.Used==All && plan.SequenceEqual(Tags()) && offer.Complete && economy.Waiting==0,"replace swaps one item, updates synergies at once and resumes");
            yield return Tap(Key.E);
            Require(!bag.Hidden && !desk.gameObject.activeSelf && view.close.isActiveAndEnabled,"plain bag has no waiting area");
            yield return Tap(Key.E);

            // ---- 연속 레벨업: 휴지통으로 포기하면 다음 카드로 이어진다.
            var levels=Read<Queue<int>>(economy,"levels");
            levels.Enqueue(economy.Level+1);levels.Enqueue(economy.Level+2);
            Set(economy,"Level",economy.Level+2);
            yield return Frames(4);
            offer=m.Rewards.Current;
            before=Held();
            int records=Records();
            yield return Choose(2);
            yield return Drag(ScreenOf(Card()),Bin(),0);
            Require(view.Confirming && TextHas(offer.Items[2].displayName+"\n이 스킬의 획득을 포기"),"giving up a skill asks");
            yield return Shot("pending_giveup");
            yield return Tap(Key.Escape);
            Waiting("cancel give up");
            Require(!view.Confirming && !offer.Complete,"cancelled give up keeps the skill waiting");
            yield return Drag(ScreenOf(Card()),Bin(),0);
            yield return Sure();
            Listing("next level");
            Require(offer.Complete && m.Rewards.Current!=offer && m.Rewards.Current.IsLevel && Held().SequenceEqual(before) && Records()==records,"gave up one skill, the next level shows its cards");
            // 보관 칸의 아이템과 바꾸기: 효과와 태그가 없다.
            offer=m.Rewards.Current;
            tags=Tags();
            yield return Choose(0);
            yield return Drag(ScreenOf(Card()),Cell(20),0);
            yield return Sure();
            Resumed("stored");
            Require(slots[20].Item==offer.Items[0] && !slots[20].Skill.Active && tags.SequenceEqual(Tags()) && economy.Waiting==0,"dropping on storage keeps the skill inactive and resumes");

            // ---- 같은 스킬 중복 허용, 태그는 한 번만
            FillAll();
            yield return Raise();
            offer=m.Rewards.Current;
            int twin=0;
            for(int i=0;i<3;i++) if(slots.SkillCount(offer.Items[i].id,true)>1) twin=i;
            item=offer.Items[twin];
            m.player.TryReplace(1,item,out _);
            for(int k=0;k<All;k++) if(k!=1 && slots[k].Item==item) m.player.TryReplace(k,skills.First(s=>s!=item),out _);
            tags=Tags();
            var target=slots[0];
            m.player.TryReplace(0,item,out _);
            var twice=Tags();
            m.player.TryReplace(0,target.Item,out _);
            yield return Choose(twin);
            yield return Drag(ScreenOf(Card()),Cell(0),0);
            yield return Sure();
            Require(slots.SkillCount(item.id,true)==2 && twice.SequenceEqual(Tags()) && Enumerable.Range(0,TagCounter.Kinds).All(k=>twice[k]<=tags[k]),"duplicate skill accepted, its tags count once");

            // ---- 상자 4종: 빈 칸 수만큼 자동 장착하고 가득 차면 하나씩 처리한다.
            foreach(var type in new[]{RoomType.Combat,RoomType.Elite,RoomType.MiniBoss,RoomType.Boss})
            {
                Fill(0);
                for(int i=0;i<All-1;i++) m.player.Equip(skills[i%skills.Length]);
                RewardOffer chest=null;
                int most=m.economyData.Chest(type).maximum;
                for(int i=0;i<60 && chest?.Items.Count!=most;i++)
                {
                    if(m.Rewards.Active) { m.Rewards.Close();Call(economy,"LeaveStage");yield return Frames(2); }
                    chest=Box(type);
                    Call(m.Rewards,"Show",chest);
                }
                yield return Frames(3);
                Listing("chest "+type);
                if(chest.Items.Count!=most) throw new Exception("chest size "+type);
                // 리롤
                Set(m.Run,"Gold",100000);
                m.Rewards.Select(0);
                yield return Frames(2);
                Click(Object.FindObjectsByType<Button>().Single(b=>b.isActiveAndEnabled && b.name.StartsWith("리롤")).name);
                yield return Frames(3);
                Listing("reroll "+type);
                if(chest.Refreshes!=1 || m.Run.Gold!=100000-chest.Rules.refreshCost) throw new Exception("reroll "+type);
                var got=chest.Items.ToArray();
                int count=got.Length;
                Click("전부 수령");
                yield return Frames(3);
                // 첫 유물만 마지막 보관 칸에 들어가고 둘째부터 가방이 열린다.
                Waiting("chest full "+type);
                if(slots[All-1]?.Item!=got[0] || slots[All-1].Relic.Active || !chest.Sold(0) || chest.Remaining!=count-1 || false) throw new Exception("first relic "+type);
                if(Offers().Length!=count || Offers().Count(r=>r.claim.gameObject.activeSelf)!=count-1) throw new Exception("not every relic listed "+type);
                yield return Shot("pending_chest_"+type);
                // 돌아가도 나머지는 상자에 남고, 이어서 받을 수 있다.
                if(type==RoomType.Elite)
                {
                    yield return Tap(Key.Escape);
                    Listing("chest back");
                    if(chest.Remaining!=count-1 || slots.Used!=All) throw new Exception("lost relic");
                    Click("전부 수령");
                    yield return Frames(3);
                    Waiting("chest continue");
                }
                records=Records();
                // 둘째는 버린다. 다른 유물은 그대로 이어진다.
                yield return Drag(ScreenOf(Card()),Bin(),0);
                yield return Sure();
                if(!chest.Sold(1) || slots.Items().Any(e=>e.Item==got[1]) || Records()!=records || chest.Remaining!=count-2) throw new Exception("discard "+type);
                if((bool)Call(economy,"Receive",chest,1,-1)) throw new Exception("discarded relic can come back");
                int kept=1;
                for(int i=2;i<count;i++)
                {
                    Waiting("relic "+i);
                    if(i==3)
                    {
                        // 기다리는 동안 기존 아이템을 버리면 빈 칸이 생기고, 거기에 놓을 수 있다.
                        var gone=slots[7];
                        yield return Drag(Cell(7),Bin(),0);
                        yield return Sure();
                        if(slots[7]!=null || gone.Skill.Active) throw new Exception("held item stays");
                        Waiting("after deleting");
                        yield return Drag(ScreenOf(Card()),Cell(7),0);
                        if(slots[7]?.Item!=got[i]) throw new Exception("empty slot drop");
                    }
                    else if(i==4)
                    {
                        // 처리 중에 비워 둔 칸이 있으면 다음 유물은 가방 없이 장착된다.
                        m.player.Unequip(8);
                        yield return Drag(ScreenOf(Card()),Cell(16),0);
                        yield return Sure();
                        if(slots[16]?.Item!=got[i] || slots[16].Relic.Active) throw new Exception("storage drop");
                        if(count>5 && (slots[8]?.Item!=got[5] || !chest.Complete)) throw new Exception("recheck empty slot");
                        kept+=count>5?2:1;
                        break;
                    }
                    else
                    {
                        yield return Drag(ScreenOf(Card()),Cell(i),0);
                        if(!view.Confirming) throw new Exception("replace asks "+i);
                        yield return Sure();
                        if(slots[i]?.Item!=got[i] || !slots[i].Relic.Active) throw new Exception("replace "+i);
                    }
                    kept++;
                }
                Resumed("chest done "+type);
                Require(chest.Complete && got.Where((_,i)=>i!=1).All(g=>slots.Items().Count(e=>e.Item==g)==1) && kept==count-1,$"{type} chest of {count}: one auto stored, one given up, {kept-1} placed by hand, each exactly once");
            }

            // ---- 빈 칸이 충분하면 상자도 가방을 열지 않는다.
            Fill(0);
            var easy=Box(RoomType.Boss);
            Call(m.Rewards,"Show",easy);
            yield return Frames(3);
            yield return Shot("chest_plain");
            Click("전부 수령");
            yield return null;
            Require(easy.Complete && slots.EquippedUsed==easy.Items.Count && bag.Hidden && !m.Rewards.Active,"boss chest with room equips everything without the bag");
            yield return Frames(3);
            Resumed("easy chest");

            // ---- 같은 유물은 다시 받을 수 없다.
            FillAll();
            var again=Box(RoomType.Elite);
            Call(m.Rewards,"Show",again);
            yield return Frames(3);
            Click("전부 수령");
            yield return Frames(3);
            Waiting("owned");
            m.player.Unequip(17);
            m.player.AcquireAt(17,again.Items[0],ItemSource.General);
            before=Held();
            yield return Drag(ScreenOf(Card()),Cell(16),0);
            yield return Drag(ScreenOf(Card()),Cell(4),0);
            Require(!view.Confirming && Held().SequenceEqual(before) && !again.Sold(0) && TextHas("획득할 수 없는 보상입니다"),"owned relic refused with a reason");
            m.player.Unequip(17);
            // 확인 창이 떠 있는 사이 칸이 달라지면 아무것도 바뀌지 않는다.
            yield return Drag(ScreenOf(Card()),Cell(1),0);
            m.player.Unequip(1);
            yield return Sure();
            Waiting("stale");
            Require(slots[1]==null && slots.Used==All-2 && !again.Sold(0) && !(bool)Call(m.Rewards,"Take",again,9,1,null) && !(bool)Call(m.Rewards,"Take",again,0,40,null),"stale confirmation and wrong targets change nothing");
            // 가방이 강제로 닫혀도 보상은 남는다.
            Call(bag,"Abort");
            yield return Frames(2);
            Listing("forced close");
            Require(again.Remaining==again.Items.Count,"forced close keeps the reward");
            m.Rewards.Close();
            yield return Frames(2);
            Resumed("left");

            // ---- 직접 고른 교환은 빈 칸이 있어도 가방을 연다.
            Fill(3);
            yield return Raise();
            offer=m.Rewards.Current;
            m.Rewards.Select(0);
            yield return Frames(2);
            Click("기존 아이템과 교환");
            yield return Frames(3);
            Waiting("exchange");
            yield return Drag(ScreenOf(Card()),Cell(2),0);
            yield return Sure();
            Resumed("exchange");
            Require(slots[2].Item==offer.Items[0] && slots.Used==3,"player may still choose to exchange with room left");

            // ---- 최대 체력 유물
            Fill(0);
            var hero=m.Hero;
            var steel=relics.First(r=>r.id=="SteelHeart");
            var life=relics.First(r=>r.id=="ImmortalHeart");
            void Hurt(float to) { hero.RestoreFull();hero.TakeDamage(new DamageInfo(null,hero,Faction.Enemy,new TagSet(),1,1,0,1));Set(hero,"Current",to); }
            float full=hero.Maximum;
            Hurt(full-40);
            m.player.Equip(steel);
            Require(hero.Maximum==full+20 && hero.Current==full-20,"max health relic raises current health by the same amount");
            m.player.Unequip(0);
            Require(hero.Maximum==full && hero.Current==full-20,"taking it off keeps health within the maximum");
            hero.RestoreFull();
            m.player.Equip(steel);
            Require(hero.Current==full+20 && hero.Current==hero.Maximum,"full health stays full");
            m.player.Unequip(0);
            Require(hero.Current==full && hero.Maximum==full,"current health is cut to the maximum");
            Hurt(full-60);
            m.player.Equip(steel);
            for(int i=0;i<6;i++) slots.Move(i%2==0?0:15,i%2==0?15:0);
            Require(Mathf.Abs(hero.Current-(full-40))<.01f && hero.Maximum==full+20,"moving it in and out of storage does not heal");
            m.player.TryReplace(0,life,out _);
            Require(Mathf.Abs(hero.Maximum-full*1.3f)<.01f && Mathf.Abs(hero.Current-(full-40+full*.3f))<.01f,$"replacing raises by the new relic {hero.Current}/{hero.Maximum}");
            Fill(0);
            hero.RestoreFull();
            m.player.enabled=true;
        }
        static string InventoryTags(ItemData item)=>(string)typeof(InventoryBagView).GetMethod("Tags",Any).Invoke(null,new object[]{item});
    }
}
