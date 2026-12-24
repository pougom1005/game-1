using UnityEngine;

namespace DarkFantasy.Data
{
    public enum SkillExecution { Projectile, Area, Melee, Chain, PersistentArea, SelfBuff, OwnerState }
    public enum SkillTarget { Nearest, Random, Aim, AroundOwner, AroundTarget, Self }
    public enum NoTargetPolicy { WaitReady, RestartCooldown }

    [CreateAssetMenu(menuName = "Dark Fantasy/Common Skill", fileName = "CommonSkillData")]
    public sealed class CommonSkillData : SharedItemData
    {
        public override SharedItemType ItemType => SharedItemType.CommonSkill;
        [Tooltip("복수 원소 중 카드에 표시할 원소입니다. 태그에 없으면 첫 번째 원소를 사용합니다.")]
        public ElementTag displayElement;

        // 표시만 결정한다. 실제 공격 태그와 시너지 기여도는 원본 배열 그대로 사용한다.
        public ElementTag CardElement
        {
            get
            {
                var elements = tags?.elementTags;
                if (elements == null || elements.Length == 0) return ElementTag.NonElemental;
                return System.Array.IndexOf(elements,displayElement) >= 0 ? displayElement : elements[0];
            }
        }

        public GameObject skillPrefab, visualEffect;
        public AudioClip sound;
        public SkillExecution execution;
        public SkillTarget targeting;
        [Min(0)] public float baseDamage, attackCoefficient;
        [Min(0)] public float radius, searchRange;
        [Range(0, 360)] public float angle = 360;
        [Min(1)] public int maxTargets = 1;
        [Min(0)] public float projectileSpeed, projectileRadius, duration, tickInterval;
        public Vector2 launchOffset;
        [Header("Projectile · 거리와 관통")]
        [Tooltip("투사체가 날아가는 최대 거리. 0이면 탐색 거리(Search Range)와 같다."),Min(0)] public float travelRange;
        [Tooltip("첫 적중 뒤에 더 맞힐 수 있는 적의 수. 0이면 관통하지 않고, -1이면 제한이 없다."),Min(-1)] public int pierceCount;
        [Tooltip("관통할 때마다 쓰는 피해 배율. 첫 항목이 두 번째 적, 다음 항목이 세 번째 적이다. 목록보다 많이 관통하면 마지막 값을 쓰고, 비어 있으면 1이다.")]
        public float[] pierceMultipliers = System.Array.Empty<float>();
        [Tooltip("적에게 부딪힌 자리에서 터지는 폭발의 반경. 0이면 폭발하지 않는다. 관통하지 않는 투사체에만 쓴다."),Min(0)] public float blastRadius;
        [Tooltip("폭발의 기본 피해. 직접 맞은 적도 Base Damage와 따로 한 번 더 받는다."),Min(0)] public float blastDamage;
        [Tooltip("폭발 그림이 보이는 시간(초). 피해는 터지는 순간 한 번만 준다."),Min(0)] public float blastTime = .4f;
        public float TravelRange => travelRange > 0 ? travelRange : searchRange;
        // order는 같은 투사체가 맞힌 순서이며 첫 적이 0이다.
        public float PierceMultiplier(int order) => order <= 0 || pierceMultipliers == null || pierceMultipliers.Length == 0
            ? 1 : pierceMultipliers[Mathf.Min(order, pierceMultipliers.Length) - 1];
        [Header("Area · 지속 범위와 낙하")]
        [Tooltip("지속 범위가 시전자를 따라다닌다.")]
        public bool followOwner;
        [Tooltip("지속하는 동안 Radius 안의 가장 가까운 적을 계속 겨눈다. 대상이 쓰러지거나 벗어나면 다시 찾고, 겨눌 적이 없는 동안에는 피해를 주지 않는다. Follow Owner와 함께 쓴다.")]
        public bool autoAim;
        [Tooltip("Area가 발동한 뒤 피해를 주기까지의 시간(초). 위치는 발동할 때 정해진다."), Min(0)] public float impactDelay;
        [Tooltip("중심에서 Radius까지 퍼지는 파동의 속도(1초에 가는 칸 수). 파동이 닿은 적을 한 번씩 때린다. 0이면 범위 전체를 한꺼번에 때린다."), Min(0)] public float waveSpeed;
        [Tooltip("범위를 부채꼴 대신 앞으로 뻗은 줄기로 바꾼다. 길이는 Radius이고 이 값은 폭이다. 0이면 Angle을 쓴다."), Min(0)] public float beamWidth;
        [Header("Owner State · 지속시간 동안 시전자에게 적용")]
        [Tooltip("기본 공격 속도 증가 비율. 0.3이면 30%")]
        [Min(0)] public float attackSpeedBonus;
        [Tooltip("최종적으로 받는 피해에 곱하는 배율. 0.7이면 30% 감소")]
        [Range(0,1)] public float damageTakenScale = 1;
        // 반경과 주기가 있으면 시전자를 따라다니며 같은 적을 주기마다 한 번씩 때린다.
        public bool Spins => execution == SkillExecution.OwnerState && radius > 0 && tickInterval > 0;
        [Tooltip("해당 원소가 있으면 원소 시스템에 맡기고 중복 부여하지 않습니다.")]
        public StatusEffectData status;
        [Tooltip("타격마다 상태이상을 걸 확률. 상태이상 데이터의 Chance에 곱하며, 피해와 지속시간은 상태이상 데이터를 그대로 쓴다.")]
        [Range(0,1)] public float statusChance = 1;
        public Color tint = Color.white;
        public bool castImmediately, allowDuringDodge;
        public NoTargetPolicy noTargetPolicy;
        // 자동 발동 주기만 정의한다. 남은 시간은 실행 중 각 스킬이 따로 관리한다.
        [Tooltip("체크하기 전에는 재사용 대기시간이 미정입니다.")]
        public bool isCooldownDefined;
        [Min(0)] public float cooldownSeconds;
    }
}
