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
        public bool allowMovement = true;
    }
}
