using UnityEngine;

namespace DarkFantasy.Data
{
    public enum StackMode { Add, Replace }
    public enum DurationMode { RefreshAll, Independent, Keep }
    public enum ConsumeMode { None, One, All }
    // 에셋에 번호로 저장되므로 새 값은 뒤에만 추가한다. OnExpire는 지속 시간이 끝날 때,
    // OnBasicAttack은 걸린 대상이 일반 공격에 맞을 때 한 번 발동한다.
    public enum EffectTrigger { OnApply, AtMaximum, Manual, OnExpire, OnBasicAttack }
    // 상태이상 피해가 추가로 받는 보정. 고르지 않은 보정은 적용하지 않아 이중 적용을 막는다.
    [System.Flags]
    public enum StatusBonus
    {
        None = 0,
        [InspectorName("무속성(평타 피해)")] Basic = 1,
        [InspectorName("바람(원소 피해)")] Element = 2,
        [InspectorName("빛(주는 피해)")] Light = 4,
        [InspectorName("저주(받는 피해)")] Curse = 8,
        [InspectorName("유물과 성장")] Gear = 16
    }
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
        [Tooltip("머리 위에 표시할 아이콘. 비워 두면 표시하지 않는다")]
        public Sprite icon;
        [Tooltip("아이콘과 중첩 수의 색")]
        public Color color = Color.white;
        public GameObject visualEffect;
        [Tooltip("0은 시간 제한 없음")]
        [Min(0)] public float duration;
        [Min(0)] public float interval;
        [Tooltip("처음 걸린 뒤 첫 피해까지의 시간. 0이면 Interval과 같다")]
        [Min(0)] public float firstTick;
        [Tooltip("피해를 줄 때마다 소모하는 중첩의 비율(올림). 소모한 중첩만큼만 피해를 준다. 0이면 소모하지 않고 전체 중첩으로 피해를 준다")]
        [Range(0,1)] public float consumeRate;
        [Tooltip("최대 중첩을 시너지 단계별 공통 표(Resources/CombatRules)에서 읽는다. 끄면 Max Stacks를 쓴다")]
        public bool sharedCap;
        [Min(1)] public int maxStacks = 1;
        [Tooltip("중첩을 다시 얻을 수 있을 때까지의 시간. 한 번에 1개씩만 얻는다. 0은 제한 없음")]
        [Min(0)] public float stackCooldown;
        public float amount;
        [Range(0,1)] public float chance = 1;
        public StackMode stacking;
        public DurationMode refresh;
        public ConsumeMode consume;
        public EffectTrigger trigger;
        public bool dispellable = true;
        public bool spreadable;
        [Tooltip("중첩당 피해에 더 적용할 보정")]
        public StatusBonus bonuses = StatusBonus.Curse | StatusBonus.Gear;
        public bool allowCritical, ignoreDefense, allowFurtherEffects;
        public StatusEffectData additionalEffect;
        public bool percentage;
        public BuffStat buffStat;
        [Min(0)] public float radius;
        [Tooltip("감전 폭발: 연쇄 대상 하나가 받는 고정 피해")]
        [Min(0)] public float chainAmount;
        [Tooltip("감전 폭발: 원래 대상의 폭발 피해 중 연쇄 대상에게 더해 줄 비율")]
        [Min(0)] public float chainShare;
        [Min(1)] public int targetsPerStack = 1;
        [Range(0,1)] public float chainFalloff;
        [Min(1)] public int spreadStacks = 1;
        [Min(0)] public float reactionRadiusMultiplier = 1;
        [Range(0,1)] public float bossResistance;
        [Tooltip("보스에게 중첩과 피해를 적용한다")]
        public bool affectsBoss = true;
        [Tooltip("빙결: 보스의 행동도 멈춘다")]
        public bool stunsBoss;
    }
}
