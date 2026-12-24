using System.Collections.Generic;
using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy.Data
{
    [System.Serializable] public sealed class EnvironmentHazardData
    {
        public HazardKind kind;
        public Color color;
        [Min(0)] public float strength;
        [Tooltip("테스트 주기(초)"),Min(.1f)] public float interval=1;
        [Range(.25f,.72f)] public float radius=.65f;
        public ElementTag status;
    }
}
namespace DarkFantasy
{
    public sealed class EnvironmentZone:MonoBehaviour
    {
        public EnvironmentHazardData Rule {get;private set;}
        readonly Dictionary<Health,float> inside=new();
        StatModifier modifier;
        float scale;
        readonly TagSet empty=new();

        internal static void Place(RoomController room)
        {
            var run=room.Owner.Run;
            // 전역 설정이 꺼져 있으면 피해, 상태이상, 이펙트를 만드는 구역 자체를 생성하지 않는다.
            if(!run.Balance.environmentHazards) return;
            var theme=run.Theme;
            var type=room.Room.Type;
            if (!room.Room.Combat || room.Room.Cleared) return;
            bool enhanced=run.Data.kind==LabyrinthKind.AwakeningLabyrinth;
            var rng=new System.Random(room.Seed^98023);
            int count=type is RoomType.Boss or RoomType.MiniBoss?theme.bossHazards:
                enhanced?rng.Next(1,4):rng.Next(type==RoomType.Elite?1:0,3);
            if(theme.hazards==null || theme.hazards.Length==0) return;
            // 이동을 막는 기둥은 지형 효과를 다시 켜더라도 전투방에 만들지 않는다.
            var own=System.Array.FindAll(theme.hazards,h=>h!=null && h.kind!=HazardKind.Pillar);
            if(own.Length==0) return;
            var choices=own;
            if (enhanced && count>1 && theme.additionalHazards?.Length>0)
            {
                var all=new List<EnvironmentHazardData>(choices);
                all.AddRange(System.Array.FindAll(theme.additionalHazards,h=>h!=null && h.kind!=HazardKind.Pillar));
                choices=all.ToArray();
            }
            var floor=room.transform.Find("Floor").GetComponent<SpriteRenderer>();
            // 중심 십자 통로, 생성 지점, 상자 위치에서 분리한 네 모서리.
            int start=rng.Next(4);
            int index=rng.Next(own.Length);
            for(int i=0;i<Mathf.Min(count,4);i++)
            {
                var rule=choices[enhanced?(index+i)%choices.Length:index];
                if(rule==null) continue;
                int side=(i+start)%4;
                var zone=new GameObject(rule.kind.ToString()).AddComponent<EnvironmentZone>();
                zone.transform.SetParent(room.transform,false);
                zone.transform.localPosition=new Vector3((side&1)==0?-3:3,(side&2)==0?-1.25f:1.25f);
                zone.scale=enhanced?run.Balance.awakeningDamage:1;
                zone.Rule=rule;
                var sprite=zone.gameObject.AddComponent<SpriteRenderer>();
                sprite.sprite=floor.sprite;
                sprite.sharedMaterial=floor.sharedMaterial;
                sprite.color=rule.color;
                sprite.sortingOrder=-4;
                var size=sprite.sprite.bounds.size;
                zone.transform.localScale=new Vector3(2*rule.radius/size.x,2*rule.radius/size.y,1);
                var box=zone.gameObject.AddComponent<BoxCollider2D>();
                box.size=size;
                box.isTrigger=true;
                if(rule.kind is HazardKind.Blessing or HazardKind.DeepWater)
                    zone.modifier=new StatModifier(rule.kind==HazardKind.Blessing?StatKind.Attack:StatKind.MoveSpeed,
                        rule.kind==HazardKind.Blessing?rule.strength:-rule.strength);
            }
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if(!other.TryGetComponent<Health>(out var h) || h.IsDead ||
                (other.TryGetComponent<EnemyController>(out var enemy) && enemy.Data.Immune(Rule.kind))) return;
            if(!inside.TryGetValue(h,out var next))
            {
                Change(h,true);
                next=Time.time+(Rule.kind is HazardKind.Crystal or HazardKind.Collapse?Rule.interval:0);
                inside.Add(h,next);
            }
            if(Time.time<next || (other.TryGetComponent<PlayerDodge>(out var dash) && dash.Invincible)) return;
            inside[h]=Time.time+Mathf.Max(.1f,Rule.interval);
            bool direct=Rule.kind is HazardKind.Collapse or HazardKind.Lava;
            var hit=new DamageInfo(gameObject,h,Faction.Neutral,empty,direct?h.Maximum*Rule.strength*scale:0,1,0,1,environment:true);
            if(direct) h.TakeDamage(hit);
            if(Rule.status!=ElementTag.NonElemental && !h.IsDead && ElementEffectResolver.Catalog)
            {
                var status=ElementEffectResolver.Catalog.FindFoe(Rule.status);
                var current=status?h.Effects.Get(status.effectType):null;
                // 플레이어가 쌓아 둔 더 강한 상태이상을 장판의 약한 값으로 덮어쓰지 않는다.
                if(current==null || current.Data==status)
                    h.Effects.Apply(status,new StatusEffectContext(hit),
                        Rule.kind==HazardKind.Spores?Mathf.Max(1,Mathf.RoundToInt(Rule.strength)):1);
            }
        }

        void Change(Health h,bool enter)
        {
            float value=(enter?1:-1)*Rule.strength;
            switch (Rule.kind)
            {
                case HazardKind.Curse: h.DamageTakenIncrease+=value; break;
                case HazardKind.Blessing:
                case HazardKind.DeepWater:
                    if(h.TryGetComponent<CharacterStats>(out var stats)) stats.SetModifier(modifier,enter);
                    else if(Rule.kind==HazardKind.Blessing) h.ZoneAttack+=value;
                    else h.ZoneSlow+=value;
                    break;
                case HazardKind.Ice: h.Inertia=enter?Mathf.Max(1,Rule.strength):1; break;
                case HazardKind.Wind: h.Wind+=value; break;
            }
        }
        void OnTriggerExit2D(Collider2D other)
        {
            if(other.TryGetComponent<Health>(out var h) && inside.Remove(h)) Change(h,false);
        }
        void OnDisable()
        {
            foreach(var h in inside.Keys) if(h) Change(h,false);
            inside.Clear();
        }
    }
}
