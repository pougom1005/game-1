using System;
using UnityEngine;
using UnityEngine.InputSystem;
using DarkFantasy.Data;

namespace DarkFantasy
{
    [DefaultExecutionOrder(20)]
    [RequireComponent(typeof(CharacterStats), typeof(PlayerAim), typeof(PlayerDodge))]
    public sealed class WeaponController : MonoBehaviour
    {
        [SerializeField] WeaponData selectedWeapon;
        [SerializeField] Transform weaponHolder;
        [SerializeField] InputActionReference attack;
        [SerializeField] AttackShape attackShape;
        CharacterStats stats;
        PlayerAim aim;
        PlayerDodge dodge;
        float readyAt;
        public WeaponData Equipped { get; private set; }
        public WeaponData PreviewWeapon => Equipped ? Equipped : selectedWeapon;
        public bool BlocksMovement => isActiveAndEnabled && Equipped && !Equipped.allowMovement && Time.time < readyAt;
        public event Action<Vector2> Attacked;
        public event Action EquipmentChanged;

        void Awake()
        {
            stats = GetComponent<CharacterStats>();
            aim = GetComponent<PlayerAim>();
            dodge = GetComponent<PlayerDodge>();
            // 입장 시 선택한 전용 슬롯을 고정한다. 공용 슬롯에는 영향을 주지 않는다.
            if (!attackShape || !selectedWeapon || !stats.Class || selectedWeapon.allowedClass != stats.Class ||
                Array.IndexOf(stats.Class.exclusiveWeapons, selectedWeapon) < 0)
            {
                Debug.LogError("직업과 전용 무기 설정을 확인하세요.", this);
                enabled = false;
                return;
            }
            Equipped = selectedWeapon;
            EquipmentChanged?.Invoke();
            if (Equipped.weaponPrefab)
            {
                var model = Instantiate(Equipped.weaponPrefab, weaponHolder);
                if (model.TryGetComponent(out SpriteRenderer sprite)) sprite.sprite = Equipped.weaponSprite;
            }
        }

        void OnEnable() => attack.action.Enable();

        void Update()
        {
            if (!attack.action.WasPressedThisFrame()) return;
            aim.RefreshDirection();
            TryAttack(aim.Direction, Time.time);
        }

        public bool TryAttack(Vector2 direction, float now)
        {
            if (!Equipped || dodge.IsDodging || stats.Health.IsDead || stats.Health.Effects.Frozen || now < readyAt ||
                stats.Final.attackSpeed <= 0 || direction.sqrMagnitude < 0.000001f) return false;

            readyAt = now + Equipped.attackInterval / stats.Final.attackSpeed;
            direction.Normalize();
            attackShape.Strike(direction, Equipped, stats.Final);
            Attacked?.Invoke(direction);
            return true;
        }
    }
}
