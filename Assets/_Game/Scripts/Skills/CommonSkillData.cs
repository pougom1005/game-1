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
        [Header("Owner State · 지속시간 동안 시전자에게 적용")]
        [Tooltip("기본 공격 속도 증가 비율. 0.3이면 30%")]
        [Min(0)] public float attackSpeedBonus;
        [Tooltip("최종적으로 받는 피해에 곱하는 배율. 0.7이면 30% 감소")]
        [Range(0,1)] public float damageTakenScale = 1;
        // 반경과 주기가 있으면 시전자를 따라다니며 같은 적을 주기마다 한 번씩 때린다.
        public bool Spins => execution == SkillExecution.OwnerState && radius > 0 && tickInterval > 0;
        [Tooltip("해당 원소가 있으면 원소 시스템에 맡기고 중복 부여하지 않습니다.")]
        public StatusEffectData status;
        public Color tint = Color.white;
        public bool castImmediately, allowDuringDodge;
        public NoTargetPolicy noTargetPolicy;
        // 자동 발동 주기만 정의한다. 남은 시간은 실행 중 각 스킬이 따로 관리한다.
        [Tooltip("체크하기 전에는 재사용 대기시간이 미정입니다.")]
        public bool isCooldownDefined;
        [Min(0)] public float cooldownSeconds;
    }
}
