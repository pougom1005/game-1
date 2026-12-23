using System;
using UnityEngine;
using UnityEngine.InputSystem;
using DarkFantasy.Data;

namespace DarkFantasy
{
    [DefaultExecutionOrder(120)]
    [RequireComponent(typeof(CharacterStats), typeof(PlayerAim), typeof(PlayerDodge))]
    public sealed class WeaponController : MonoBehaviour
    {
        [SerializeField] WeaponData selectedWeapon;
        [SerializeField] Transform weaponHolder;
        [SerializeField] InputActionReference attack;
        [SerializeField] AttackShape attackShape;
        [Header("대검 동작")]
        [Min(0)] public float windup = .12f, swing = .10f, recovery = .18f;
        [Range(0,1)] public float contact = .5f;
        [Range(0,120)] public float halfArc = 90;
        public AnimationCurve rotation = AnimationCurve.EaseInOut(0,0,1,1);
        [Min(0)] public float reach = .28f;
        [Header("기본 공격 적중")]
        public HitStopController hitStop = new();
        [Min(0)] public float knockbackDistance = .25f, knockbackSeconds = .08f;
        CameraFollow cameraRig;
        Vector3 rest;
        GameObject model;
        public bool InTown { get; internal set; }
        public bool Striking => striking;
        // 고유 스킬 동작 중인지 여부. 같은 휘두르기를 쓰되 기본 공격 판정 대신 스킬을 발동한다.
        public bool Casting => striking && casting;
        SkillController skills;
        public float Arc => Equipped.customMotion ? Equipped.halfArc : halfArc;
        public AnimationCurve Curve => Equipped.customMotion ? Equipped.rotation : rotation;
        float Windup => Equipped.customMotion ? Equipped.windup : windup;
        float Swing => Equipped.customMotion ? Equipped.swing : swing;
        float Recovery => Equipped.customMotion ? Equipped.recovery : recovery;
        Vector2 heading;
        float began, speed, facing;
        bool striking, resolved, casting;
        public float Sweep { get; private set; } = -1;
        public Vector2 Heading => heading;
        public float Facing => facing;
        public SpriteRenderer Blade { get; private set; }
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
            skills = GetComponent<SkillController>();
            rest = weaponHolder.localPosition;
            if (Camera.main) cameraRig = Camera.main.GetComponent<CameraFollow>();
            // 입장 시 선택한 전용 슬롯을 고정한다. 공용 슬롯에는 영향을 주지 않는다.
            if (Campaign.AppliesTo(gameObject)) selectedWeapon = Campaign.Weapon;
            if (!attackShape || !selectedWeapon || !stats.Class || selectedWeapon.allowedClass != stats.Class ||
                Array.IndexOf(stats.Class.exclusiveWeapons, selectedWeapon) < 0)
            {
                Debug.LogError("직업과 전용 무기 설정을 확인하세요.", this);
                enabled = false;
                return;
            }
            SetWeapon(selectedWeapon);
        }

        internal void SetWeapon(WeaponData data)
        {
            if (Equipped && !InTown) return;
            if (model) { model.SetActive(false); Destroy(model); }
            Equipped = data;
            Blade = null;
            if (data && data.weaponPrefab)
            {
                model = Instantiate(data.weaponPrefab, weaponHolder);
                Blade = model.GetComponent<SpriteRenderer>();
                if (Blade) Blade.sprite = data.weaponSprite;
            }
            ResetPose();
            EquipmentChanged?.Invoke();
        }

        void OnEnable()
        {
            attack.action.Enable();
            stats.Health.Dealt += Impact;
        }

        void OnDisable()
        {
            stats.Health.Dealt -= Impact;
            hitStop.Stop();
            ResetPose();
        }

        void Impact(DamageResult result,bool lethal)
        {
            var info = result.Info;
            if (result.FinalDamage <= 0 || info.Depth != 0 || info.IsStatusDamage) return;
            bool skill = info.Cause == DamageCause.Skill;
            if (!skill && info.Cause != DamageCause.Weapon) return;
            if (cameraRig) cameraRig.shake.Play(result.IsCritical,skill);
            if (skill) return;
            hitStop.Play(result.IsCritical);
            if (!lethal && info.Target is Health target && target.TryGetComponent(out EnemyMovement movement))
                movement.Knockback(target.transform.position-transform.position,knockbackDistance,knockbackSeconds);
        }

        // 팝업을 닫은 프레임의 클릭이 공격으로 다시 처리되지 않게 한다.
        int uiCloseFrame = -1;
        internal void SuppressUiClick() => uiCloseFrame = Time.frameCount;

        // 마을 HUD의 버튼처럼 화면 요소를 누른 클릭은 공격으로 처리하지 않는다.
        static bool OverUi(Mouse mouse)
        {
            var events=UnityEngine.EventSystems.EventSystem.current;
            return mouse!=null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame) &&
                events && events.IsPointerOverGameObject();
        }

        void Update()
        {
            hitStop.Tick();
            if (Campaign.Loading || Time.timeScale <= 0 || hitStop.Active) return;
            if (striking) Advance();
            var mouse=Mouse.current;
            bool special=mouse?.rightButton.wasPressedThisFrame==true;
            bool normal=attack.action.WasPressedThisFrame();
            if ((!special && !normal) || uiCloseFrame==Time.frameCount || OverUi(mouse)) return;
            aim.RefreshDirection();
            if (special && TrySkill(aim.Direction,Time.time)) return;
            if (normal) TryAttack(aim.Direction, Time.time);
        }

        bool CanAct(Vector2 direction) => !Campaign.Loading && isActiveAndEnabled && Equipped && Time.timeScale>0 && !hitStop.Active &&
            !dodge.IsDodging && !stats.Health.IsDead && !stats.Health.Effects.Frozen &&
            stats.Final.attackSpeed > 0 && direction.sqrMagnitude >= 0.000001f;

        public bool TryAttack(Vector2 direction, float now)
        {
            if (!CanAct(direction) || now < readyAt) return false;
            Begin(direction,now);
            return true;
        }

        // 기본 공격의 타격이 끝난 뒤라면 후딜레이를 끊고 바로 쓸 수 있다.
        public bool TrySkill(Vector2 direction, float now)
        {
            if (!CanAct(direction) || (striking && (casting || !resolved)) || !skills || !skills.WeaponSkillReady) return false;
            Begin(direction,now);
            casting = true;
            return true;
        }

        void Begin(Vector2 direction, float now)
        {
            readyAt = now + Equipped.attackInterval / stats.Final.attackSpeed;
            // 공격 간격은 기존 공식을 유지하고, 긴 모션만 다음 공격 가능 시점 안으로 압축한다.
            speed = Mathf.Max(1,(Windup+Swing+Recovery)/Mathf.Max(.001f,Equipped.attackInterval)) * stats.Final.attackSpeed;
            heading = direction.normalized;
            facing = heading.x < 0 ? -1 : 1;
            began = Time.time;
            striking = true;
            resolved = false;
            casting = false;
            Sweep = -1;
        }

        void Advance()
        {
            if (stats.Health.IsDead || stats.Health.Effects.Frozen || dodge.IsDodging)
            {
                ResetPose();
                return;
            }
            float elapsed = (Time.time-began)*speed;
            if (elapsed < Windup) return;
            Sweep = Mathf.Clamp01((elapsed-Windup)/Mathf.Max(.0001f,Swing));
            if (!resolved && elapsed >= Windup+Swing*contact)
            {
                resolved = true;
                if (casting) skills.UseWeaponSkill(heading);
                else
                {
                    // 마을에서는 동작과 궤적만 보여 주고 피해 판정은 만들지 않는다.
                    if (!InTown) attackShape.Strike(heading, Equipped, stats.Final);
                    Attacked?.Invoke(heading);
                }
                if (hitStop.Active) Sweep = contact;
            }
            if (elapsed >= Windup+Swing+Recovery && !hitStop.Active) ResetPose();
        }

        // AimPivot은 계속 마우스를 따라가지만 대검은 클릭 시점 방향으로 회전한다.
        void LateUpdate()
        {
            if (!Equipped) return;
            if (!striking) { IdlePose(); return; }
            float elapsed = (Time.time-began)*speed;
            float center = Mathf.Atan2(heading.y,heading.x)*Mathf.Rad2Deg;
            float start = center + facing*Arc;
            float end = center - facing*Arc;
            if (Sweep < 0)
            {
                float t = Curve.Evaluate(Mathf.Clamp01(elapsed/Mathf.Max(.0001f,Windup)));
                Blend(facing,start,rest.magnitude-.4f*reach,t);
            }
            else if (Sweep < 1)
            {
                float angle = Mathf.Lerp(start,end,Curve.Evaluate(Sweep));
                float extension = Mathf.Sin(Mathf.PI*Sweep)-.4f*(1-Sweep);
                Place(angle,Vector3.zero,rest.magnitude+extension*reach);
            }
            else
            {
                float t = Mathf.Clamp01((elapsed-Windup-Swing)/Mathf.Max(.0001f,Recovery));
                Blend(aim.Left ? -1 : 1,end,rest.magnitude,1-Curve.Evaluate(t));
            }
        }

        // 손잡이에서 칼 중심까지의 길이를 유지하며 손의 위치와 각도를 함께 보간한다.
        void Blend(float side,float angle,float distance,float t)
        {
            Vector3 hand = Equipped.handOffset;
            hand.x *= side;
            float idle = side > 0 ? Equipped.idleAngle : 180-Equipped.idleAngle;
            Place(Mathf.LerpAngle(idle,angle,t),hand*(1-t),Mathf.Lerp(Equipped.gripToCenter,distance,t));
        }

        void Place(float angle,Vector3 hand,float distance)
        {
            weaponHolder.rotation = Quaternion.Euler(0,0,angle);
            weaponHolder.position = transform.position + hand + weaponHolder.right*distance;
        }

        void IdlePose()
        {
            if (Equipped && aim && weaponHolder) Blend(aim.Left ? -1 : 1,0,0,0);
        }

        void ResetPose()
        {
            striking = false;
            casting = false;
            Sweep = -1;
            IdlePose();
        }
    }
}
