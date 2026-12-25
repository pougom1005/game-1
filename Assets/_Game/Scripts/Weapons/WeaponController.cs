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
        [Header("기본 무기 동작")]
        [Min(0)] public float windup = .12f, swing = .10f, recovery = .18f;
        [Range(0,1)] public float contact = .5f;
        [Range(0,120)] public float halfArc = 90;
        public AnimationCurve rotation = AnimationCurve.EaseInOut(0,0,1,1);
        [Min(0)] public float reach = .28f;
        [Tooltip("회전 스킬 중 초당 회전 각도")]
        [Min(0)] public float spinSpeed = 1080;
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
        // 회전 스킬이 이어지는 동안에는 기본 공격 대신 무기를 계속 돌린다.
        public bool Spinning => skills && skills.WeaponSkill!=null && skills.WeaponSkill.Data.Spins && skills.WeaponSkill.EffectRemaining>0;
        public float SpinAngle { get; private set; }
        SkillController skills;
        public float Arc => Equipped.customMotion ? Equipped.halfArc : halfArc;
        public AnimationCurve Curve => Equipped.customMotion ? Equipped.rotation : rotation;
        float Windup => Equipped.customMotion ? Equipped.windup : windup;
        float Swing => Equipped.customMotion ? Equipped.swing : swing;
        float Recovery => Equipped.customMotion ? Equipped.recovery : recovery;
        Vector2 heading;
        float began, speed, facing, pace;
        bool striking, resolved, casting;
        public float Sweep { get; private set; } = -1;
        // 휘두른 뒤 자세를 거두는 정도. 0은 막 휘두른 순간, 1은 제자리로 돌아온 순간이다.
        public float Settled => striking && Sweep>=1 ? Mathf.Clamp01(((Time.time-began)*speed-Windup-Swing)/Mathf.Max(.0001f,Recovery)) : 0;
        // 걸음에 맞춰 몸이 오르내리는 만큼 들고 있는 무기와 방패의 그림도 옮긴다. 휘두르는 동안에는 쓰지 않는다.
        internal void Carry(float height)
        {
            if (striking || Spinning || !Equipped) return;
            weaponHolder.position += Vector3.up*height;
            if (Offhand && stats.Health.FinalDamageScale>=1) Offhand.transform.position += Vector3.up*height;
        }
        // 칼을 치켜드는 정도. 준비 동작이 끝나면 1이다.
        internal float Raised => !striking ? 0 : Sweep>=0 ? 1 : Mathf.Clamp01((Time.time-began)*speed/Mathf.Max(.0001f,Windup));
        // 손잡이를 쥔 자리. 판정과 관계없이 그림만 옮긴다.
        internal Vector2 Grip
        {
            get => weaponHolder.position-weaponHolder.right*Equipped.gripToCenter;
            set => weaponHolder.position=(Vector3)value+weaponHolder.right*Equipped.gripToCenter;
        }
        internal Vector2 BladeWay => weaponHolder.right;
        // 앞뒤로 벨 때 칼을 눕혀 보인다. way의 길이가 1보다 짧으면 화면 안팎을 향한 만큼 칼이 짧아 보인다.
        internal void Wield(Vector2 grip,Vector2 way)
        {
            float length=way.magnitude;
            weaponHolder.rotation = Quaternion.Euler(0,0,Mathf.Atan2(way.y,way.x)*Mathf.Rad2Deg);
            weaponHolder.position = grip+way*Equipped.gripToCenter;
            if (Blade) Blade.transform.localScale = new Vector3(length,1,1);
        }
        // 방패를 팔에 붙인다. 보호막으로 앞을 막는 동안에는 막는 자세를 그대로 둔다.
        internal void Brace(Vector2 at)
        {
            if (Offhand && stats.Health.FinalDamageScale>=1) Offhand.transform.position=at;
        }
        // 뒷모습일 때는 앞에 든 무기와 방패가 몸에 가려진다. 칼의 앞뒤 한 자리씩은 팔과 주먹이 쓴다.
        internal void Tuck(SpriteRenderer body,bool behind)
        {
            if (Blade) Blade.sortingOrder = behind ? body.sortingOrder-3 : body.sortingOrder+2;
            if (Offhand) Offhand.sortingOrder = behind ? body.sortingOrder-1 : body.sortingOrder+4;
        }
        public Vector2 Heading => heading;
        public float Facing => facing;
        public SpriteRenderer Blade { get; private set; }
        public SpriteRenderer Offhand { get; private set; }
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
            rest = weaponHolder.localPosition*CombatRulesData.Reach;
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
            if (Offhand) { Offhand.enabled = false; Destroy(Offhand.gameObject); }
            hitStop.Stop();
            Equipped = data;
            Blade = Offhand = null;
            readyAt = 0;
            stats.SetWeapon(data);
            if (data && data.weaponPrefab)
            {
                model = Instantiate(data.weaponPrefab, weaponHolder);
                Blade = model.GetComponent<SpriteRenderer>();
                if (Blade) Blade.sprite = data.weaponSprite;
            }
            if (data && data.offhandSprite)
            {
                Offhand = new GameObject("Offhand").AddComponent<SpriteRenderer>();
                Offhand.transform.SetParent(transform,false);
                Offhand.gameObject.layer = weaponHolder.gameObject.layer;
                Offhand.sprite = data.offhandSprite;
                if (Blade)
                {
                    Offhand.sharedMaterial = Blade.sharedMaterial;
                    Offhand.sortingLayerID = Blade.sortingLayerID;
                    // 사이의 한 자리는 칼을 쥔 팔이 쓴다.
                    Offhand.sortingOrder = Blade.sortingOrder+2;
                }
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
            KeepPace();
            if (striking) Advance();
            var mouse=Mouse.current;
            bool special=mouse?.rightButton.wasPressedThisFrame==true;
            bool normal=attack.action.WasPressedThisFrame();
            if ((!special && !normal) || uiCloseFrame==Time.frameCount || OverUi(mouse)) return;
            aim.RefreshDirection();
            if (special && TrySkill(aim.Direction,Time.time)) return;
            if (normal) TryAttack(aim.Direction, Time.time);
        }

        // 공격 속도가 도중에 바뀌면 진행 중인 동작과 남은 공격 간격에도 바로 반영한다.
        void KeepPace()
        {
            float rate = stats.Final.attackSpeed, now = Time.time;
            if (rate <= 0) return;
            if (pace > 0 && !Mathf.Approximately(rate,pace))
            {
                float ratio = pace/rate;
                if (readyAt > now) readyAt = now+(readyAt-now)*ratio;
                if (striking)
                {
                    began = now-(now-began)*ratio;
                    speed /= ratio;
                }
            }
            pace = rate;
        }

        bool CanAct(Vector2 direction) => !Campaign.Loading && isActiveAndEnabled && Equipped && Time.timeScale>0 && !hitStop.Active &&
            !dodge.IsDodging && !stats.Health.IsDead && !stats.Health.Effects.Frozen &&
            stats.Final.attackSpeed > 0 && direction.sqrMagnitude >= 0.000001f;

        public bool TryAttack(Vector2 direction, float now)
        {
            if (!CanAct(direction) || Spinning || now < readyAt) return false;
            Begin(direction,now);
            return true;
        }

        // 시전자 지속 효과는 휘두르기 없이 즉시 시작한다. 그 밖의 스킬은 기본 공격의 타격이 끝난 뒤
        // 후딜레이를 끊고 휘두르며 쓴다.
        public bool TrySkill(Vector2 direction, float now)
        {
            if (skills && skills.WeaponSkill!=null && skills.WeaponSkill.Data.execution==SkillExecution.OwnerState)
            {
                if (!CanAct(direction) || !skills.UseWeaponSkill(direction.normalized)) return false;
                if (Spinning)
                {
                    // 휘두르던 동작은 회전으로 이어지고 남은 판정은 만들지 않는다.
                    ResetPose();
                    facing = direction.x < 0 ? -1 : 1;
                    SpinAngle = Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg;
                }
                return true;
            }
            if (!CanAct(direction) || (striking && (casting || !resolved)) || !skills || !skills.WeaponSkillReady) return false;
            Begin(direction,now);
            casting = true;
            return true;
        }

        void Begin(Vector2 direction, float now)
        {
            pace = stats.Final.attackSpeed;
            readyAt = now + Equipped.attackInterval / pace;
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

        // AimPivot은 계속 마우스를 따라가지만 무기는 클릭 시점 방향으로 회전한다.
        void LateUpdate()
        {
            if (!Equipped) return;
            PoseShield();
            if (Spinning)
            {
                if (!stats.Health.Effects.Frozen) SpinAngle = Mathf.Repeat(SpinAngle-facing*spinSpeed*Time.deltaTime,360);
                Place(SpinAngle,Vector3.zero,rest.magnitude+Equipped.extraReach*CombatRulesData.Reach);
                aim.Face(Mathf.Cos(SpinAngle*Mathf.Deg2Rad)<0);
                return;
            }
            float reach = (this.reach+Equipped.extraReach)*CombatRulesData.Reach;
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

        // 방패는 반대 손에 들고, 보호막을 쓰는 동안에는 조준 방향으로 내민다.
        void PoseShield()
        {
            if (!Offhand) return;
            bool left = striking ? facing<0 : aim.Left;
            Vector3 hand = Equipped.offhandOffset;
            if (left) hand.x = -hand.x;
            if (stats.Health.FinalDamageScale < 1) hand = (Vector3)aim.Direction*.36f+Vector3.down*.08f;
            Offhand.transform.position = transform.position+hand;
            Offhand.transform.rotation = Quaternion.identity;
            Offhand.flipX = left;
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
            if (Blade) Blade.transform.localScale = Vector3.one;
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
