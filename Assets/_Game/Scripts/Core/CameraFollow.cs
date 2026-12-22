using UnityEngine;

namespace DarkFantasy
{
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFollow : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField, Min(0f)] float followSpeed = 9f;
        public CameraShakeController shake = new();

        void OnDisable() => shake.Remove(transform);

        void LateUpdate()
        {
            shake.Remove(transform);
            if (!target) return;
            Follow(Time.deltaTime);
            shake.Apply(transform);
        }

        void Follow(float deltaTime)
        {
            // 추적은 XY 평면에서만 처리한다. 카메라 확대는 Camera의 Size로 조정한다.
            Vector3 current = transform.position;
            Vector3 goal = target.position;
            goal.z = current.z;
            float blend = 1f - Mathf.Exp(-followSpeed * deltaTime);
            transform.position = Vector3.Lerp(current, goal, blend);
        }
    }
}
