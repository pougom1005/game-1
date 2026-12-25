using UnityEngine;
using UnityEngine.InputSystem;

namespace DarkFantasy
{
    // 카메라가 이동한 뒤 최종 화면 위치를 반영한다.
    [DefaultExecutionOrder(100)]
    public sealed class PlayerAim : MonoBehaviour
    {
        [SerializeField] InputActionReference point;
        [SerializeField] Transform aimPivot;
        [SerializeField] SpriteRenderer visual;
        Camera view;

        PlayerMovement movement;
        WeaponController weapon;
        // 공격이 끝난 뒤에도 잠깐 그쪽을 본다. 연달아 공격할 때 몸이 앞뒤로 뒤집히지 않는다.
        const float Hold=.25f;
        float struck=-1;

        public bool Left => visual.flipX;
        // 마우스를 향한 조준 방향
        public Vector2 Direction { get; private set; } = Vector2.right;
        // 몸이 바라보는 방향. 평소에는 이동하는 쪽, 공격할 때는 공격한 쪽이다.
        public Vector2 Facing { get; private set; } = Vector2.right;

        void Awake()
        {
            movement = GetComponent<PlayerMovement>();
        }

        void OnEnable()
        {
            point.action.Enable();
            view = Camera.main;
        }

        // 회전 동작처럼 조준과 별개로 몸의 방향을 잠시 바꾼다. 다음 프레임의 조준이 다시 덮어쓴다.
        internal void Face(bool left) => visual.flipX = left;

        void LateUpdate()
        {
            if (Time.timeScale <= 0f) return;
            RefreshDirection();
            Look();
        }

        void Look()
        {
            // 무기는 씬에서 나중에 붙을 수 있다.
            if (!weapon) TryGetComponent(out weapon);
            var heading = movement ? movement.Heading : Vector2.zero;
            if (weapon && weapon.Striking)
            {
                struck = Time.time;
                heading = weapon.Heading;
            }
            else if (struck >= 0 && Time.time-struck < Hold && !(movement && movement.State==PlayerState.Dodging)) return;
            // 서 있으면 마지막으로 본 쪽을 유지한다.
            if (heading.sqrMagnitude < .0001f) return;
            Facing = heading.normalized;
            // 위아래로만 움직이면 좌우는 그대로 둔다.
            if (Mathf.Abs(Facing.x) > .1f) Face(Facing.x < 0f);
        }

        public void RefreshDirection()
        {
            if (!view) return;
            AimAt(point.action.ReadValue<Vector2>());
        }

        void AimAt(Vector3 screen)
        {
            screen.z = transform.position.z - view.transform.position.z;
            Vector2 offset = view.ScreenToWorldPoint(screen) - transform.position;
            // 마우스가 정확히 중심에 있으면 마지막 유효 방향을 유지한다.
            if (offset.sqrMagnitude < 0.000001f) return;

            Direction = offset.normalized;
            aimPivot.right = Direction;
        }
    }
}
