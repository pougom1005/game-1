using UnityEngine;
using UnityEngine.InputSystem;

namespace DarkFantasy
{
    public enum PlayerState { Idle, Moving, Dodging, Frozen }

    [RequireComponent(typeof(Rigidbody2D), typeof(PlayerDodge), typeof(PlayerAim))]
    public sealed class PlayerMovement : MonoBehaviour
    {
        [SerializeField] InputActionReference move;
        [SerializeField] InputActionReference dodge;
        [SerializeField, Min(0)] float moveSpeed = 5f;

        Rigidbody2D body;
        PlayerAim aim;
        PlayerDodge roll;
        CharacterStats stats;
        WeaponController weapon;
        Vector2 input;

        public PlayerState State { get; private set; }
        // 스스로 가고 있는 방향. 밀려나는 힘은 넣지 않는다. 서 있으면 0이다.
        public Vector2 Heading => State==PlayerState.Dodging ? body.linearVelocity : State==PlayerState.Frozen ? Vector2.zero : input;
        // 장비와 상태 효과의 합산 결과를 기본 속도와 별도로 적용한다.
        public float SpeedMultiplier { get; set; } = 1f;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            aim = GetComponent<PlayerAim>();
            roll = GetComponent<PlayerDodge>();
            stats = GetComponent<CharacterStats>();
            weapon = GetComponent<WeaponController>();
        }

        void OnEnable()
        {
            move.action.Enable();
            dodge.action.Enable();
        }

        void Update()
        {
            if (Campaign.Loading || Time.timeScale <= 0f) { input = Vector2.zero; return; }
            bool pressed = dodge.action.WasPressedThisFrame();
            if (pressed) aim.RefreshDirection();
            ApplyInput(move.action.ReadValue<Vector2>(), pressed);
        }

        void ApplyInput(Vector2 movement, bool dodgePressed)
        {
            input = Vector2.ClampMagnitude(movement, 1f);
            if (dodgePressed && (!stats || !stats.Health.Effects.Frozen))
            {
                roll.TryStart(input.sqrMagnitude > 0f ? input : aim.Direction);
            }
        }

        Vector2 push;
        float pushed;
        const float PushSeconds=.15f;
        // 방패 등에 맞아 밀려나는 이동. 속도로만 더해 벽 충돌을 유지하고, 회피를 쓰면 끊긴다.
        internal void Push(Vector2 direction,float distance)
        {
            if(!isActiveAndEnabled || distance<=0 || direction.sqrMagnitude<.000001f) return;
            push=direction.normalized*(distance/PushSeconds);
            pushed=PushSeconds;
        }

        void FixedUpdate()
        {
            if (stats && stats.Health.Effects.Frozen)
            {
                roll.Cancel();
                roll.Step(Time.fixedDeltaTime,out _);
                body.linearVelocity = Vector2.zero;
                State = PlayerState.Frozen;
                return;
            }
            // 물리 속도는 한 곳에서만 기록해 회피와 일반 이동이 겹치지 않는다.
            if (roll.Step(Time.fixedDeltaTime, out Vector2 velocity))
            {
                State = PlayerState.Dodging;
                pushed=0;
                body.linearVelocity = velocity;
                return;
            }

            // 2단계 이동 테스트 프리팹은 직업 없이도 기존 속도를 사용한다.
            float speed = stats ? stats.Final.moveSpeed : moveSpeed;
            if (weapon && weapon.BlocksMovement) speed = 0f;
            var desired=input*(speed*Mathf.Max(0f,SpeedMultiplier));
            body.linearVelocity=stats?stats.Health.Terrain(body.linearVelocity,desired,stats.Base.moveSpeed):desired;
            if (pushed>0)
            {
                body.linearVelocity+=push*Mathf.Min(1,pushed/Time.fixedDeltaTime);
                pushed-=Time.fixedDeltaTime;
            }
            State = body.linearVelocity.sqrMagnitude > 0f ? PlayerState.Moving : PlayerState.Idle;
        }

        void OnDisable()
        {
            // 프로젝트 공용 액션은 다른 컴포넌트도 사용하므로 비활성화하지 않는다.
            input = Vector2.zero;
            pushed = 0;
            body.linearVelocity = Vector2.zero;
            roll.ResetDodge();
            State = PlayerState.Idle;
        }
    }
}
