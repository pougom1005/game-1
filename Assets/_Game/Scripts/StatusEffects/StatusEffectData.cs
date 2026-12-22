using UnityEngine;

namespace DarkFantasy.Data
{
    public enum StackMode { Add, Replace }
    public enum DurationMode { RefreshAll, Independent, Keep }
    public enum ConsumeMode { None, One, All }
    public enum EffectTrigger { OnApply, AtMaximum, Manual }
    public enum BuffStat { Attack, Defense, MoveSpeed, AttackSpeed, CriticalChance, CriticalMultiplier, CooldownReduction }

    [CreateAssetMenu(menuName = "Dark Fantasy/Status Effect", fileName = "StatusEffectData")]
    public sealed class StatusEffectData : ScriptableObject
    {
        // 원소와 효과를 명시적으로 연결한다. 무속성에는 에셋을 만들지 않는다.
        public ElementTag element;
        public StatusEffectType effectType;
        public string displayName;

        [TextArea] public string description;
        public string id;
        public Sprite icon;
        public GameObject visualEffect;
        [Tooltip("0은 시간 제한 없음")]
        [Min(0)] public float duration;
        [Min(0)] public float interval;
        [Min(1)] public int maxStacks = 1;
        public float amount;
        [Range(0,1)] public float chance = 1;
        public StackMode stacking;
        public DurationMode refresh;
        public ConsumeMode consume;
        public EffectTrigger trigger;
        public bool dispellable = true;
        public bool spreadable;
        public bool allowCritical, ignoreDefense, allowFurtherEffects;
        public StatusEffectData additionalEffect;
        public bool percentage;
        public BuffStat buffStat;
        [Min(0)] public float radius;
        [Min(1)] public int targetsPerStack = 1;
        [Range(0,1)] public float chainFalloff;
        [Min(1)] public int spreadStacks = 1;
        [Min(0)] public float reactionRadiusMultiplier = 1;
        [Range(0,1)] public float bossResistance;
    }
}
