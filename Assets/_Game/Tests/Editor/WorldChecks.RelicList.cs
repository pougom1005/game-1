using System;
using System.Collections;
using System.Linq;
using DarkFantasy.Data;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DarkFantasy.Tests
{
    // 슬롯에서 여는 유물 상세 창과 닫기, 무작위 이동에서 복제와 유실이 없는지 실제 마우스로 검사한다.
    public static partial class WorldChecks
    {
        static RelicData Named(string id)=>relics.First(r=>r.id==id);
        static Rect Area(Component c) { var v=new Vector3[4];((RectTransform)c.transform).GetWorldCorners(v);return new Rect(v[0],v[2]-v[0]); }
        static string PopupText()=>string.Join("\n",Read<RectTransform>(View(),"popup").GetComponentsInChildren<Text>().Select(t=>t.text));

        static IEnumerator RelicDetails()
        {
            Restart(11,1,1);
            yield return Frames(4);
            Arena();
            var slots=m.player.Slots;
            var view=View();
            var popup=Read<RectTransform>(view,"popup");
            Fill(0);
            foreach(var r in relics.Take(All)) m.player.Equip(r);
            slots.Move(slots.Items().First(e=>e.Item.id=="HeartOfFlame").Slot,0);
            yield return Tap(Key.E);
            Require(!TextHas("보유 목록") && view.window.GetComponentsInChildren<BagRow>().Length==0 && TextHas("미궁 Lv."),"no held item list, hero info in its place");
            var trash=Read<Image>(view,"trash");
            foreach(var part in new Component[]{view.weapon,trash,view.close}.Concat(view.slots))
            {
                var a=Area(part);
                if(a.xMin<0 || a.yMin<0 || a.xMax>Screen.width+1 || a.yMax>Screen.height+1) throw new Exception("off screen "+part.name);
                if(view.slots.Any(s=>s!=part && Area(s).Overlaps(a))) throw new Exception("overlap "+part.name);
            }
            int shown=0;
            foreach(var e in slots.Items(SharedItemType.Relic).ToArray())
            {
                var r=(RelicData)e.Item;
                yield return Tap(ScreenOf(view.slots[e.Slot]));
                string text=PopupText();
                if(!popup.gameObject.activeSelf || Read<Image>(view,"itemImage").sprite!=r.icon || !text.Contains(r.displayName) || !text.Contains("등급   "+ItemStyleData.NameOf(r.rarity)) ||
                    !text.Contains("효과   "+r.description) || !text.Contains("시너지   "+InventoryTags(r)) || !text.Contains(SharedSlots.IsEquipped(e.Slot)?"상태   장착 중":"상태   보관 중") || !text.Contains("수치   "))
                    throw new Exception("detail "+r.id+"\n"+text);
                if(view.slots.Cast<Component>().Append(trash).Any(s=>Area(s).Overlaps(Area(popup)))) throw new Exception("detail covers "+r.id);
                shown++;
            }
            Require(shown==Mathf.Min(All,relics.Length) && shown>Worn,shown+" relics described from their slots");
            yield return Tap(ScreenOf(view.slots[0]));
            Require(PopupText().Contains("화상 피해 +15%"),"stat number");
            yield return Shot("slot_detail");
            yield return Tap(ScreenOf(Read<Button>(view,"closePopup")));
            if(popup.gameObject.activeSelf || bag.Hidden) throw new Exception("close button");
            yield return Tap(ScreenOf(view.slots[0]));
            yield return Tap(new Vector2(3,3));
            Require(!popup.gameObject.activeSelf && !bag.Hidden,"close button and outside click close only the window");

            Fill(All);
            yield return Frames(3);
            var all=slots.Items().ToHashSet();
            var rng=new System.Random(5);
            for(int i=0;i<25;i++)
            {
                int from=rng.Next(All),to=rng.Next(All);
                var item=slots[from];
                yield return Drag(ScreenOf(view.slots[from]),ScreenOf(view.slots[to]),.3f);
                if(slots[to]!=item || !all.SetEquals(slots.Items()) || popup.gameObject.activeSelf || slots.Items().Any(e=>(e.Relic?.Active ?? e.Skill.Active)!=SharedSlots.IsEquipped(e.Slot))) throw new Exception("random move "+from+" "+to);
            }
            Require(slots.Used==All,"25 random drags: same 25 instances, active only while equipped");
            yield return Shot("slot_full");
            yield return Tap(Key.E);
            Fill(0);
            m.player.enabled=true;
        }
    }
}
