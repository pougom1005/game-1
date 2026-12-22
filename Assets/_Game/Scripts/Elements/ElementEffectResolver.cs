using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    [CreateAssetMenu(menuName = "Dark Fantasy/Element Catalog")]
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public sealed partial class ElementEffectResolver : ScriptableObject
    {
        public StatusEffectData[] effects;
        static ElementEffectResolver instance;
        public static ElementEffectResolver Catalog => instance ? instance :
            instance = Resources.Load<ElementEffectResolver>("ElementEffects");

        public StatusEffectData Find(ElementTag element)
        {
            if (element != ElementTag.NonElemental)
                foreach (var effect in effects)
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
            foreach (var element in hit.Tags.elementTags)
            {
                var effect = Find(element);
                if (hit.Attacker && hit.Attacker.TryGetComponent<EnemyController>(out var enemy) &&
                    enemy.Data.variant!=null && enemy.Data.variant.status && enemy.Data.variant.element==element) effect=enemy.Data.variant.status;
                if (!effect || effect.trigger == EffectTrigger.Manual || effect.effectType == StatusEffectType.Blessing) continue;
                target.Effects.Apply(effect, new StatusEffectContext(hit));
            }
        }
    }
}
