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
        public ScriptableObject uniqueAbility;

        [Min(0)] public float attackPower;
        // 공격 속도는 공격 간격의 역수로 표현해 두 값의 불일치를 방지한다.
        [Min(0.001f)] public float attackInterval;
        public float AttacksPerSecond => 1f / attackInterval;
        [Min(0)] public float range;
        [Range(0, 360)] public float angle;
        [Min(0)] public float damageMultiplier = 1f;
        [Header("대기 자세 · 오른쪽 손 기준")]
        public Vector2 handOffset = new(.34f,-.18f);
        [Range(-180,180)] public float idleAngle = 62;
        [Min(0)] public float gripToCenter = .54f;
        [Header("무기별 동작 · 해제하면 컨트롤러 설정 사용")]
        public bool customMotion;
        [Min(0)] public float windup=.12f, swing=.1f, recovery=.18f;
        [Range(0,120)] public float halfArc=90;
        public AnimationCurve rotation = AnimationCurve.EaseInOut(0,0,1,1);
        public bool allowMovement = true;
    }
}
