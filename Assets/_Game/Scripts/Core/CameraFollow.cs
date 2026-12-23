using UnityEngine;

namespace DarkFantasy
{
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFollow : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField, Min(0f)] float followSpeed = 9f;
        public CameraShakeController shake = new();
        Camera townCamera;
        Vector2 townCenter;
        Bounds townBounds;

        public void FollowTown(Transform hero,Bounds bounds)
        {
            target=hero;
            townCamera=GetComponent<Camera>();
            townBounds=bounds;
            townCamera.orthographic=true;
            townCenter=hero.position;
            enabled=true;
            FrameTown();
        }

        void FrameTown()
        {
            var half=townBounds.extents;
            float aspect=townCamera.aspect;
            float halfHeight=Mathf.Min(Mathf.Sqrt(.0675f*half.x*half.y/aspect),half.y,half.x/aspect);
            townCamera.orthographicSize=halfHeight;
            float pixel=2*halfHeight/Mathf.Max(1,townCamera.pixelHeight);
            float Snap(float value,float limit,float extent)
            {
                float bound=Mathf.Max(0,Mathf.Floor((limit-extent)/pixel));
                return Mathf.Clamp(Mathf.Round(value/pixel),-bound,bound)*pixel;
            }
            var center=townBounds.center;
            transform.position=new Vector3(center.x+Snap(townCenter.x-center.x,half.x,halfHeight*aspect),
                center.y+Snap(townCenter.y-center.y,half.y,halfHeight),transform.position.z);
        }

        void OnDisable() => shake.Remove(transform);

        void LateUpdate()
        {
            shake.Remove(transform);
            if (!target) return;
            if(townCamera)
            {
                townCenter=Vector2.Lerp(townCenter,target.position,1-Mathf.Exp(-followSpeed*Time.deltaTime));
                FrameTown();
                return;
            }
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
