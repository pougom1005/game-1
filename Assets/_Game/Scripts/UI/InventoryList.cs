using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using DarkFantasy.Data;

namespace DarkFantasy
{
    // 획득 대기 목록이 쓰는 스크롤 영역과 줄, 그리고 유물 설명 문구를 만든다.
    public sealed partial class InventoryBagView
    {
        const float RowWidth=364;

        // 획득 대기 목록의 세로 스크롤 영역
        ScrollRect BuildScroll(Transform panel,float y,float height)
        {
            var view=Plate(panel,"Viewport",12,y,RowWidth,height,new Color32(0,0,0,1));
            view.gameObject.AddComponent<RectMask2D>();
            var content=Place(new GameObject("Content",typeof(RectTransform)).transform,view.transform,0,0,RowWidth,height);
            var track=Plate(panel,"Scrollbar",382,y,12,height,new Color32(18,17,23,255));
            var handle=Plate(track.transform,"Handle",0,0,12,60,new Color32(131,102,59,255));
            handle.rectTransform.offsetMin=handle.rectTransform.offsetMax=Vector2.zero;
            var bar=track.gameObject.AddComponent<Scrollbar>();
            bar.navigation=new Navigation{mode=Navigation.Mode.None};
            bar.targetGraphic=handle;
            bar.handleRect=handle.rectTransform;
            bar.direction=Scrollbar.Direction.BottomToTop;

            var scroll=view.gameObject.AddComponent<ScrollRect>();
            scroll.viewport=view.rectTransform;
            scroll.content=content;
            scroll.horizontal=false;
            scroll.movementType=ScrollRect.MovementType.Clamped;
            scroll.inertia=false;
            scroll.scrollSensitivity=18;
            scroll.verticalScrollbar=bar;
            scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
            return scroll;
        }

        BagRow BuildRow(Transform content)
        {
            var rim=Plate(content,"Row",0,0,RowWidth,100,Color.white);
            var row=rim.gameObject.AddComponent<BagRow>();
            row.Bag=this;
            row.rim=rim;
            row.surface=Plate(rim.transform,"Surface",0,0,0,0,Color.white);
            row.surface.raycastTarget=false;
            Stretch(row.surface,2);
            // 슬롯과 같은 카드 프리팹을 표시용으로 쓴다. 입력은 줄 전체가 받는다.
            row.card=Preview(rim.transform);
            row.card.gameObject.SetActive(true);
            row.title=Label(rim.transform,"",96,0,190,34,21);
            row.title.resizeTextForBestFit=true;row.title.resizeTextMinSize=14;row.title.resizeTextMaxSize=21;
            row.kind=Label(rim.transform,"",96,0,190,28,18);
            row.mark=Plate(rim.transform,"State",292,0,60,32,Color.white);
            row.mark.raycastTarget=false;
            row.state=Label(row.mark.transform,"",0,0,60,32,18);
            row.state.alignment=TextAnchor.MiddleCenter;
            return row;
        }

        // 스킬은 기존 카드 비율, 유물은 아이콘 중심의 정사각 카드다. 줄의 높이를 돌려준다.
        static float Arrange(BagRow row,Transform content,float y,bool skill)
        {
            float height=skill?108:92;
            row.gameObject.SetActive(true);
            Place(row,content,0,y,RowWidth,height);
            Place(row.card,row.transform,skill?14:8,6,skill?104:100,skill?144:100).localScale=Vector3.one*(skill?.66f:.8f);
            row.title.rectTransform.anchoredPosition=new Vector2(96,-(height*.5f-33));
            row.kind.rectTransform.anchoredPosition=new Vector2(96,-(height*.5f+4));
            return height;
        }

        // ---------------------------------------------------------------- 유물 설명

        // 등급, 효과, 능력치, 시너지, 상태를 한 줄씩 적는다. relic이 없으면 아직 얻지 않은 유물이다.
        static string Describe(RelicData data,RelicInstance relic,bool stored)
        {
            var text=new System.Text.StringBuilder();
            text.Append("등급   ").Append(ItemStyleData.NameOf(data.rarity));
            text.Append("\n효과   ").Append(data.description);
            var numbers=NumberLines(data).ToArray();
            if(numbers.Length>0) text.Append("\n수치   ").Append(string.Join("\n          ",numbers));
            if(TagCounter.Mask(data.tags)!=0) text.Append("\n시너지   ").Append(Tags(data));
            if(stored) text.Append("\n상태   보관 중\n효과 및 시너지 비활성");
            else if(relic!=null) text.Append("\n상태   장착 중   ·   ").Append(State(relic));
            text.Append('\n');
            // 효과가 여러 개여도 같은 발동 조건은 한 번만 적는다.
            foreach(var line in data.effects.Select(fx=>"\n발동 조건  "+TriggerName(fx)
                +(fx.chance<1?$" · {fx.chance:P0}":"")+(fx.duration>0?$" · {fx.duration:g}초":"")
                +(fx.cooldown>0?$" · 재사용 {fx.cooldown:g}초":"")).Distinct()) text.Append(line);
            return text.ToString();
        }

        internal static string Numbers(RelicData data) => string.Join("   ·   ",NumberLines(data));

        static System.Collections.Generic.IEnumerable<string> NumberLines(RelicData data) => data.effects.Select(Number).Where(s=>s.Length>0)
            .Concat(data.synergyTiers.Where(b=>b.synergy).Select(b=>$"{b.synergy.displayName} 시너지 +{b.tiers}단계"))
            .Concat(data.allSynergyTiers>0?new[]{$"모든 시너지 +{data.allSynergyTiers}단계"}:System.Array.Empty<string>());

        static string Number(RelicEffect fx)
        {
            if(fx.action==RelicAction.Heal) return $"체력 회복 +{fx.amount:0.##}";
            if(fx.action==RelicAction.Damage) return $"추가 피해 {fx.amount:0.##}";
            if(fx.action==RelicAction.ApplyStatus)
                return fx.status ? $"{fx.status.displayName} {Mathf.Max(1,Mathf.RoundToInt(fx.amount))}중첩" : "";
            string sign=fx.amount<0?"":"+";
            // 최대 체력 같은 절대값만 그대로 쓰고, 확률과 배율은 고정 합산이어도 %로 적는다.
            bool plain=fx.mode==ModifierMode.Flat && fx.stat<=StatKind.AttackSpeed;
            return StatName(fx.stat)+" "+sign+(plain ? $"{fx.amount:0.##}" : $"{fx.amount*100:0.##}%"+(fx.mode==ModifierMode.Flat?"p":""));
        }

        static string StatName(StatKind stat)=>stat switch {
            StatKind.MaxHealth=>"최대 체력",StatKind.Attack=>"공격력",StatKind.Defense=>"방어력",
            StatKind.MoveSpeed=>"이동 속도",StatKind.AttackSpeed=>"공격 속도",StatKind.CritChance=>"치명타 확률",
            StatKind.CritMultiplier=>"치명타 피해",StatKind.CooldownReduction=>"재사용 대기시간 감소",
            StatKind.SkillCooldownReduction=>"스킬 재사용 대기시간 감소",StatKind.BasicDamage=>"기본 공격 피해",
            StatKind.MeleeDamage=>"근접 피해",StatKind.OutgoingDamage=>"모든 피해",StatKind.PhysicalDamage=>"물리 피해",
            StatKind.MagicSkillDamage=>"마법 스킬 피해",StatKind.RangedDamage=>"원거리 피해",StatKind.FireDamage=>"불 속성 피해",
            StatKind.LightDamage=>"빛 속성 피해",StatKind.DarknessDamage=>"어둠 속성 피해",StatKind.ElementalDamage=>"원소 피해",
            StatKind.BurnDamage=>"화상 피해",StatKind.ShockDamage=>"감전 피해",StatKind.PoisonDamage=>"독 피해",
            StatKind.FreezeDuration=>"빙결 지속시간",StatKind.CurseEffect=>"저주 효과",StatKind.MagicSkillArea=>"마법 스킬 범위",
            StatKind.SkillArea=>"스킬 범위",StatKind.ProjectileSpeed=>"투사체 속도",_=>"받는 피해"};
    }
}
