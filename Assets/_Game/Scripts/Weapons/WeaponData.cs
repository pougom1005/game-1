using UnityEngine;

namespace DarkFantasy.Data
{
    [CreateAssetMenu(menuName = "Dark Fantasy/Weapon", fileName = "WeaponData")]
    public sealed class WeaponData : ItemData
    {
        public string id;
        [TextArea] public string description;
        public Sprite icon;
        public Sprite weaponSprite;
        public ClassData allowedClass;
        public GameObject weaponPrefab;
        [Tooltip("우클릭 고유 스킬. 미지정 시 시전하지 않습니다. 공용 슬롯에 등록되지 않습니다.")]
        public CommonSkillData uniqueAbility;

        [Min(0)] public float attackPower;
        // 공격 속도는 공격 간격의 역수로 표현해 두 값의 불일치를 방지한다.
        [Min(0.001f)] public float attackInterval;
        public float AttacksPerSecond => 1f / attackInterval;
        [Min(0)] public float range;
        // 화면 크기에 맞춘 실제 판정 거리
        public float Reach => range * CombatRulesData.Reach;
        [Range(0, 360)] public float angle;
        [Min(0)] public float damageMultiplier = 1f;
        [Header("장착 중 능력치 배율 · 1이 기준")]
        [Min(0)] public float attackScale = 1;
        [Min(0)] public float attackSpeedScale = 1, defenseScale = 1;
        [Header("반대 손 장비 · 방패")]
        public Sprite offhandSprite;
        public Vector2 offhandOffset = new(-.3f,-.12f);
        [Header("대기 자세 · 오른쪽 손 기준")]
        public Vector2 handOffset = new(.34f,-.18f);
        [Range(-180,180)] public float idleAngle = 62;
        [Min(0)] public float gripToCenter = .54f;
        [Tooltip("두 손으로 쥐는 무기")] public bool twoHanded;
        [Header("무기별 동작 · 해제하면 컨트롤러 설정 사용")]
        public bool customMotion;
        [Min(0)] public float windup=.12f, swing=.1f, recovery=.18f;
        [Range(0,120)] public float halfArc=90;
        [Tooltip("휘두를 때 무기를 앞으로 더 내미는 거리")]
        public float extraReach;
        public AnimationCurve rotation = AnimationCurve.EaseInOut(0,0,1,1);
        public bool allowMovement = true;
    }
}
