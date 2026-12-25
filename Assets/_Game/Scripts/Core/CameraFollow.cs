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
        Vector3 remainder;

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

        void OnEnable() => GetComponent<Camera>().orthographicSize=PixelScreen.Lens;

        void FrameTown()
        {
            var half=townBounds.extents;
            float aspect=townCamera.aspect;
            float halfHeight=Mathf.Min(PixelScreen.Lens,half.y,half.x/aspect);
            townCamera.orthographicSize=halfHeight;
            float pixel=1/PixelScreen.PixelsPerUnit;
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

        // 지정하면 그 범위를 벗어나지 않게 비춘다. 범위가 화면보다 작은 축은 가운데에 고정한다.
        internal Bounds? Area { get; set; }

        Vector3 Goal()
        {
            var goal=target.position;
            if(Area is not Bounds area) return goal;
            var lens=GetComponent<Camera>();
            float half=lens.orthographicSize;
            float x=Mathf.Max(0,area.extents.x-half*lens.aspect),y=Mathf.Max(0,area.extents.y-half);
            goal.x=Mathf.Clamp(goal.x,area.center.x-x,area.center.x+x);
            goal.y=Mathf.Clamp(goal.y,area.center.y-y,area.center.y+y);
            return goal;
        }

        internal void Snap()
        {
            if(!target) return;
            var goal=Goal();
            remainder=default;
            transform.position=new Vector3(PixelScreen.Snap(goal.x),PixelScreen.Snap(goal.y),transform.position.z);
        }

        void Follow(float deltaTime)
        {
            // 추적은 XY 평면에서만 처리한다. 보이는 범위는 PixelScreen에서 정한다.
            // 화면 픽셀에 맞추며 버린 값은 다음 프레임에 이어 붙여 느린 추적도 멈추지 않게 한다.
            Vector3 current = transform.position + remainder;
            Vector3 goal = Goal();
            goal.z = current.z;
            float blend = 1f - Mathf.Exp(-followSpeed * deltaTime);
            Vector3 place = Vector3.Lerp(current, goal, blend);
            var snapped = new Vector3(PixelScreen.Snap(place.x), PixelScreen.Snap(place.y), place.z);
            remainder = place - snapped;
            transform.position = snapped;
        }
    }
}
