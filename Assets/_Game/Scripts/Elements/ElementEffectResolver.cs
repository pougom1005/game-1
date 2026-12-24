using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    [CreateAssetMenu(menuName = "Dark Fantasy/Element Catalog")]
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public sealed partial class ElementEffectResolver : ScriptableObject
    {
        public StatusEffectData[] effects;
        [Tooltip("몬스터와 장판이 거는 상태이상. 여기 없는 원소는 effects를 쓴다")]
        public StatusEffectData[] foeEffects;
        static ElementEffectResolver instance;
        public static ElementEffectResolver Catalog => instance ? instance :
            instance = Resources.Load<ElementEffectResolver>("ElementEffects");

        public StatusEffectData Find(ElementTag element) => Search(effects, element);
        // 플레이어의 체력은 몬스터보다 훨씬 적으므로 몬스터와 장판은 약한 값을 따로 쓴다.
        public StatusEffectData FindFoe(ElementTag element)
        {
            var own = Search(foeEffects, element);
            return own ? own : Find(element);
        }

        static StatusEffectData Search(StatusEffectData[] list, ElementTag element)
        {
            if (element != ElementTag.NonElemental && list != null)
                foreach (var effect in list)
                    if (effect && effect.element == element) return effect;
            return null;
        }

        public void Resolve(Health target, DamageInfo hit)
        {
            if (target.IsDead || hit.Tags == null || hit.Depth >= 2 || hit.OriginRelic != null) return;
            if (hit.StatusSource)
            {
                // 추가 피해는 명시적으로 연결한 다른 효과만 한정된 깊이에서 허용한다.
                var source = hit.StatusSource;
                if (source.allowFurtherEffects && source.additionalEffect && source.additionalEffect != source)
                    target.Effects.Apply(source.additionalEffect, new StatusEffectContext(hit));
                return;
            }
            // 스킬과 펫은 타격마다의 부여 확률을 따로 가질 수 있다.
            float chance = hit.Item is CommonSkillData skill ? skill.statusChance : hit.Item is PetData pet ? pet.statusChance : 1;
            foreach (var element in hit.Tags.elementTags)
            {
                var effect = hit.SourceTeam == Faction.Enemy ? FindFoe(element) : Find(element);
                if (hit.Attacker && hit.Attacker.TryGetComponent<EnemyController>(out var enemy))
                {
                    // 몬스터가 거는 상태이상은 플레이어의 것과 세기가 다를 수 있다.
                    var own = enemy.Data.variant != null && enemy.Data.variant.status ? enemy.Data.variant.status : enemy.Data.status;
                    if (own && own.element == element) effect = own;
                }
                if (!effect || effect.trigger == EffectTrigger.Manual || effect.effectType == StatusEffectType.Blessing) continue;
                target.Effects.Apply(effect, new StatusEffectContext(hit), chanceScale: chance);
            }
        }
    }
}
