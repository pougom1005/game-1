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

        public bool Left => visual.flipX;
        public Vector2 Direction { get; private set; } = Vector2.right;

        void OnEnable()
        {
            point.action.Enable();
            view = Camera.main;
        }

        // 회전 동작처럼 조준과 별개로 몸의 방향을 잠시 바꾼다. 다음 프레임의 조준이 다시 덮어쓴다.
        internal void Face(bool left) => visual.flipX = left;

        void LateUpdate() { if (Time.timeScale > 0f) RefreshDirection(); }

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
            if (Mathf.Abs(Direction.x) > 0.001f)
                visual.flipX = Direction.x < 0f;
        }
    }
}
