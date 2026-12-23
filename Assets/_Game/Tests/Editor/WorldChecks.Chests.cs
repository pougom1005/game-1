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
    // 상자 유물의 개별 수령, 남은 자리만 바꾸는 리롤, 가방이 가득 찼을 때 모든 유물을 한 목록에 보여 주는 처리
    public static partial class WorldChecks
    {
        static Button[] Takes()=>Object.FindObjectsByType<Button>().Where(b=>b.isActiveAndEnabled && b.name=="수령").OrderBy(b=>ScreenOf(b).x).ToArray();
        // 원하는 개수의 유물이 나올 때까지 상자를 다시 연다.
        static IEnumerator OpenBox(RoomType type,int count)
        {
            for(int i=0;i<200;i++)
            {
                if(m.Rewards.Active) m.Rewards.Close();
                Call(m.Run.Economy,"LeaveStage");
                var box=Box(type);
                Call(m.Rewards,"Show",box);
                if(box.Items.Count==count) break;
            }
            yield return Frames(3);
            if(!m.Rewards.Active || m.Rewards.Current.Items.Count!=count) throw new Exception("box "+type+" "+count);
        }

        static IEnumerator SingleClaims()
        {
            Restart(11,1,1);
            yield return Frames(4);
            Arena();
            var slots=m.player.Slots;
            var economy=m.Run.Economy;
            Set(m.Run,"Gold",100000);

            // ---- 카드 정보와 개별 수령
            Fill(Worn-1);
            yield return OpenBox(RoomType.Boss,6);
            var chest=m.Rewards.Current;
            var got=chest.Items.ToArray();
            Require(Takes().Length==6 && Find("전부 수령") && got.All(r=>TextHas(r.displayName) && TextHas(ItemStyleData.NameOf(((RelicData)r).rarity))),"six relics with name, grade and their own button");
            var boxes=Takes().Select(b=>Area(b)).ToArray();
            for(int i=1;i<6;i++) if(boxes[i].Overlaps(boxes[i-1])) throw new Exception("buttons overlap");
            m.Rewards.Select(2);
            yield return Frames(2);
            Require(TextHas(got[2].description) && TextHas(InventoryTags(got[2])) && slots.Used==Worn-1,"clicking a relic describes it without taking it");
            yield return Shot("chest_six");
            // 실제 마우스로 빠르게 두 번 누른다.
            var spot=ScreenOf(Takes()[2]);
            yield return Tap(spot);
            yield return Tap(spot);
            Require(slots[Worn-1]?.Item==got[2] && slots[Worn-1].Relic.Active && slots.Used==Worn && chest.Sold(2) && chest.Remaining==5 &&
                m.Rewards.Active && bag.Hidden && Time.timeScale==0 && Takes().Length==5 && TextHas("수령 완료"),"double click takes only that relic, once, and the chest stays open");
            yield return Shot("chest_claimed");
            m.Rewards.Claim(2);
            yield return null;
            m.Rewards.Claim(4);
            m.Rewards.Claim(5);
            Require(slots.Used==Worn+1 && slots[Worn].Item==got[4] && !slots[Worn].Relic.Active && !chest.Sold(5),"equipped full: next goes to storage, two calls in one frame give one relic");

            // ---- 닫았다 열어도 상태 유지
            yield return Frames(2);
            m.Rewards.Close();
            yield return Frames(2);
            Require(!m.Rewards.Active && Time.timeScale==1,"chest can be left");
            Call(m.Rewards,"Show",chest);
            yield return Frames(3);
            Require(chest.Items.SequenceEqual(got) && Takes().Length==4 && chest.Sold(2) && chest.Sold(4),"reopened chest keeps what was taken");

            // ---- 리롤은 남은 자리만, 받은 뒤 버린 유물도 다시 나오지 않는다.
            m.player.Unequip(Worn);
            int cost=chest.Rules.refreshCost,rolls=0;
            while(economy.CanRefresh(chest))
            {
                var prior=chest.Items.ToArray();
                int gold=m.Run.Gold;
                m.Rewards.Refresh();
                yield return Frames(2);
                if(chest.Refreshes!=++rolls || m.Run.Gold!=gold-cost) throw new Exception("reroll cost");
                if(chest.Items.Count!=6 || chest.Items[2]!=got[2] || chest.Items[4]!=got[4] || !chest.Sold(2) || !chest.Sold(4) || chest.Remaining!=4) throw new Exception("reroll touched a claimed relic");
                if(chest.Items.Select(x=>x.id).Distinct().Count()!=6) throw new Exception("reroll repeats a relic");
                if(chest.Items.SequenceEqual(prior)) throw new Exception("reroll changed nothing");
            }
            Require(rolls==m.economyData.maxRefreshes,$"{rolls} rerolls change only the four unclaimed relics, normal price and limit");

            // ---- 전부 수령은 남은 것만
            var left=Enumerable.Range(0,6).Where(i=>!chest.Sold(i)).Select(i=>chest.Items[i]).ToArray();
            int had=slots.Used;
            yield return Frames(2);
            Click("전부 수령");
            yield return Frames(3);
            Require(chest.Complete && slots.Used==had+4 && left.All(r=>slots.Items().Count(e=>e.Item==r)==1) && slots.Items().Count(e=>e.Item==got[2])==1 &&
                slots.Items().All(e=>e.Item!=got[4]) && !m.Rewards.Active && bag.Hidden && Time.timeScale==1,"take all gives only the remaining relics and closes the chest");
            Call(m.Rewards,"Show",chest);
            Require(!m.Rewards.Active,"finished chest does not open again");
            // 마지막 하나를 개별 수령해도 끝난다.
            Fill(0);
            yield return OpenBox(RoomType.Combat,2);
            chest=m.Rewards.Current;
            yield return Tap(ScreenOf(Takes()[0]));
            Require(m.Rewards.Active,"one left");
            yield return Tap(ScreenOf(Takes()[0]));
            Require(chest.Complete && !m.Rewards.Active && slots.Used==2 && Time.timeScale==1,"taking the last one by hand completes the chest");
        }

        static IEnumerator RelicQueue()
        {
            var slots=m.player.Slots;
            var economy=m.Run.Economy;
            var view=View();
            var popup=Read<RectTransform>(view,"popup");
            // ---- 한 칸 남은 상태에서 하나씩 받다가 가득 찬다.
            Fill(All-1);
            yield return OpenBox(RoomType.Boss,6);
            var chest=m.Rewards.Current;
            var got=chest.Items.ToArray();
            yield return Tap(ScreenOf(Takes()[0]));
            Require(slots[All-1]?.Item==got[0] && bag.Hidden && m.Rewards.Active,"last free storage slot filled, bag still closed");
            yield return Tap(ScreenOf(Takes()[1]));
            var before=Held();
            var scroll=Read<ScrollRect>(view,"deskScroll");
            Require(!bag.Hidden && Offers().Length==6 && Enumerable.Range(0,6).All(i=>Offer(i).title.text==got[i].displayName && Offer(i).card.icon.sprite==got[i].icon &&
                Offer(i).kind.text==ItemStyleData.NameOf(((RelicData)got[i]).rarity) && Offer(i).kind.color==view.slots[0].style.Tint(((RelicData)got[i]).rarity)) &&
                Offer(0).state.text=="수령 완료" && !Offer(0).claim.gameObject.activeSelf && Enumerable.Range(1,5).All(i=>Offer(i).state.text=="미수령" && Offer(i).claim.interactable),
                "full bag: the bag opens once with all six relics, the claimed one marked");
            Require(Offers().Take(6).All(r=>Area(r).yMin>=Area(scroll.viewport).yMin-1),"six relics fit without scrolling");
            yield return Shot("queue_six");

            // ---- 클릭: 상세 창과 전환, 닫기
            yield return Tap(ScreenOf(Offer(3).title));
            Require(popup.gameObject.activeSelf && PopupText().Contains(got[3].displayName) && PopupText().Contains("효과   "+got[3].description) && PopupText().Contains("수치   ") &&
                PopupText().Contains("시너지   "+InventoryTags(got[3])) && Held().SequenceEqual(before),"clicking a waiting relic opens its details");
            Rect box=Area(popup);
            if(box.Overlaps(Area(scroll.viewport)) || view.slots.Any(s=>Area(s).Overlaps(box))) throw new Exception("details cover the bag");
            yield return Shot("queue_detail");
            yield return Tap(ScreenOf(Offer(4).title));
            Require(PopupText().Contains(got[4].displayName),"another relic switches the window");
            yield return Tap(ScreenOf(Read<Button>(view,"closePopup")));
            if(popup.gameObject.activeSelf || !m.Rewards.Active) throw new Exception("close button");
            yield return Tap(ScreenOf(Offer(4).title));
            yield return Tap(new Vector2(3,3));
            if(popup.gameObject.activeSelf || bag.Hidden) throw new Exception("outside");
            yield return Tap(ScreenOf(Offer(4).title));
            yield return Tap(Key.Escape);
            Require(!popup.gameObject.activeSelf && !bag.Hidden,"button, outside click and Esc close only the details");

            // ---- 교체 취소와 확정
            yield return Drag(ScreenOf(Offer(3).title),Cell(2),0);
            Require(view.Confirming && Held().SequenceEqual(before) && !popup.gameObject.activeSelf,"drop on an item asks, nothing removed yet");
            yield return Sure("취소");
            Require(Held().SequenceEqual(before) && Offer(3).state.text=="미수령" && !chest.Sold(3) && chest.Remaining==5,"cancelled swap leaves the relic waiting");
            yield return Drag(ScreenOf(Offer(3).title),Cell(2),0);
            yield return Sure();
            Require(slots[2].Item==got[3] && slots[2].Relic.Active && !bag.Hidden && Time.timeScale==0 && Offers().Length==6 && Offer(3).state.text=="수령 완료" && chest.Remaining==4,
                "equipped swap done, the other relics stay in the list");
            yield return Drag(ScreenOf(Offer(3).title),Cell(5),0);
            Require(!view.Confirming && !Read<BagCell>(view,"ghost").gameObject.activeSelf,"a claimed relic cannot be dragged");
            // 수령 버튼: 빈 칸이 없으면 고른 채로 기다리고 칸을 눌러 바꾼다.
            yield return Tap(ScreenOf(Offer(4).claim));
            Require(TextHas("빈 칸이 없습니다") && !chest.Sold(4) && !popup.gameObject.activeSelf,"take button without room asks for a slot");
            yield return Tap(Cell(20));
            Require(view.Confirming,"clicking a stored item asks to swap");
            yield return Sure();
            Require(slots[20].Item==got[4] && !slots[20].Relic.Active && chest.Remaining==3,"stored swap gives no effect");

            // ---- 휴지통 포기
            yield return Drag(ScreenOf(Offer(1).title),Bin(),0);
            Require(view.Confirming,"trash asks");
            yield return Sure();
            Require(chest.Sold(1) && chest.Waived(1) && Offer(1).state.text=="포기 완료" && slots.Items().All(e=>e.Item!=got[1]) && !bag.Hidden,"given up relic is marked and the list stays");
            yield return Shot("queue_states");

            // ---- 나갔다 돌아와도 유지, 포기한 유물은 리롤에도 안 나온다.
            yield return Tap(Key.Escape);
            Require(bag.Hidden && m.Rewards.Active && Takes().Length==2 && TextHas("포기 완료") && TextHas("수령 완료") && Time.timeScale==0,"back to the chest with every state kept");
            m.Rewards.Refresh();
            yield return Frames(3);
            Require(chest.Refreshes==1 && chest.Items[1]==got[1] && chest.Waived(1) && new[]{0,3,4}.All(i=>chest.Items[i]==got[i]) && chest.Items.Select(x=>x.id).Distinct().Count()==6,"reroll keeps finished places");
            got=chest.Items.ToArray();
            m.Rewards.Close();
            yield return Frames(2);
            Call(m.Rewards,"Show",chest);
            yield return Frames(3);

            // ---- 전부 수령: 남은 둘. 기존 아이템을 지우면 수령 버튼이 그 칸을 쓴다.
            Click("전부 수령");
            yield return Frames(3);
            Require(!bag.Hidden && Offers().Length==6 && chest.Remaining==2,"take all with no room opens the same list");
            int first=Offers().First(r=>r.claim.gameObject.activeSelf).Index-1000,second=Offers().Last(r=>r.claim.gameObject.activeSelf).Index-1000;
            yield return Drag(Cell(7),Bin(),0);
            yield return Sure();
            Require(slots[7]==null && chest.Remaining==2 && TextHas("빈 칸이 있습니다"),"freed slot shown");
            yield return Tap(ScreenOf(Offer(second).claim));
            Require(slots[7]?.Item==got[second] && chest.Remaining==1 && !bag.Hidden,"take button uses the freed slot");
            // 끄는 동안에는 어떤 키로도 닫히지 않는다.
            pointer=new MouseState{position=ScreenOf(Offer(first).title)};
            yield return Frames(2);
            pointer=pointer.WithButton(MouseButton.Left);
            yield return Frames(2);
            pointer=new MouseState{position=Cell(9)}.WithButton(MouseButton.Left);
            yield return Frames(3);
            yield return Tap(Key.Escape);
            yield return Tap(Key.V);
            Require(!bag.Hidden && Read<BagCell>(view,"ghost").gameObject.activeSelf && Time.timeScale==0,"keys do not close the bag while dragging");
            pointer=new MouseState{position=Cell(9)};
            yield return Frames(3);
            yield return Sure();
            Require(chest.Complete && slots[9].Item==got[first] && slots.Used==All && bag.Hidden && !m.Rewards.Active && Time.timeScale==1 &&
                slots.Items(SharedItemType.Relic).GroupBy(e=>e.Item.id).All(g=>g.Count()==1),"last relic placed: chest finished, game resumes, no duplicates");

            // ---- 유물 1~6개 모두 한꺼번에 나온다.
            foreach(var (type,count) in new[]{(RoomType.Combat,1),(RoomType.Elite,4),(RoomType.MiniBoss,5)})
            {
                FillAll();
                yield return OpenBox(type,count);
                Click("전부 수령");
                yield return Frames(3);
                if(Offers().Length!=count || m.Rewards.Current.Remaining!=count) throw new Exception("listed "+count);
                yield return Tap(Key.Escape);
                m.Rewards.Close();
                yield return Frames(2);
            }
            Require(true,"1, 4 and 5 relics are all listed at once");
            // 목록이 화면보다 길면 스크롤한다. 실제 상자는 6개까지라 시험용으로만 늘린다.
            Fill(0);
            for(int i=0;i<All;i++) m.player.Equip(skills[0]);
            var big=Box(RoomType.Boss);
            Call(m.Rewards,"Show",big);
            typeof(RewardOffer).GetProperty("Items").SetValue(big,relics.Take(10).Cast<SharedItemData>().ToList());
            yield return Frames(2);
            m.Rewards.Claim(0);
            yield return Frames(3);
            Require(Offers().Length==10 && scroll.verticalScrollbar.gameObject.activeSelf,"ten relics: scrollbar appears");
            for(int i=0;i<12;i++)
            {
                pointer=new MouseState{position=Area(scroll.viewport).center,scroll=new Vector2(0,-1)};
                yield return null;
                pointer=new MouseState{position=pointer.position};
                yield return Frames(2);
            }
            Require(Area(Offer(9)).yMin>=Area(scroll.viewport).yMin-1,"wheel reaches the last waiting relic");
            yield return Drag(ScreenOf(Offer(9).title),Cell(0),0);
            yield return Sure();
            Require(slots[0].Item==relics[9] && big.Remaining==9,"scrolled relic can be dragged into the bag");
            Call(m.Rewards,"Back");
            m.Rewards.Close();
            yield return Frames(2);

            // ---- 레벨업 스킬도 같은 영역, 고른 하나만
            FillAll();
            yield return Raise();
            var level=m.Rewards.Current;
            yield return Choose(1);
            Require(Offers().Length==1 && Offer(1).title.text==level.Items[1].displayName && !Find("전부 수령"),"level up lists only the chosen skill in the same area");
            yield return Tap(ScreenOf(Offer(1).title));
            Require(popup.gameObject.activeSelf && PopupText().Contains(level.Items[1].displayName),"waiting skill opens the same details");
            yield return Tap(ScreenOf(Offer(1).claim));
            yield return Tap(Cell(4));
            yield return Sure();
            Require(slots[4].Item==level.Items[1] && level.Complete && bag.Hidden && Time.timeScale==1,"one of three skills taken, game resumes");
            Fill(0);
            m.player.enabled=true;
        }
    }
}
