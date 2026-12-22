using UnityEngine;

namespace DarkFantasy.Data
{
    // 미확정 조합은 데이터 형식만 준비한다. 실제로 등록된 조합은 없다.
    [CreateAssetMenu(menuName = "Dark Fantasy/Element Reaction")]
    public sealed class ElementReactionData : ScriptableObject
    {
        public string id, displayName;
        public ElementTag[] requiredElements;
        public StatusEffectData[] requiredEffects;
        public EffectTrigger trigger;
        public float damage, radius, cooldown;
        public ConsumeMode consume;
        public StatusEffectData additionalEffect;
        public GameObject visualEffect;
    }
}
