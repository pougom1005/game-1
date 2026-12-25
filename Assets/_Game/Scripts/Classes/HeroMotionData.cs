using System;
using UnityEngine;

namespace DarkFantasy.Data
{
    // 플레이어 몸의 이동과 공격 그림. 무기는 WeaponController가 따로 그리므로 몸 그림에 넣지 않는다.
    // 모든 그림은 오른쪽을 향하고, 서 있는 그림과 발밑의 위치가 같아야 한다.
    [CreateAssetMenu(menuName="Dark Fantasy/Hero motion",fileName="HeroMotion")]
    public sealed class HeroMotionData : ScriptableObject
    {
        // 공격 동작 하나. 움직이면서 공격하면 걸음에 맞는 그림을 쓴다.
        [Serializable] public struct Pose
        {
            [Tooltip("서서 공격할 때")] public Sprite stand;
            [Tooltip("걸으면서 공격할 때. 걷는 그림과 장수와 순서가 같다.")] public Sprite[] walk;
        }
        [Tooltip("서 있는 그림")] public Sprite idle;
        [Header("이동")]
        public Sprite[] walk=Array.Empty<Sprite>();
        [Tooltip("걷는 그림마다 몸이 떠오른 높이(픽셀). 손에 든 무기도 같이 움직인다.")] public int[] lift=Array.Empty<int>();
        [Tooltip("걷는 그림을 한 바퀴 돌리는 동안 나아가는 거리"),Min(.1f)] public float stride=2.4f;
        [Tooltip("대시하는 동안의 그림. 비워 두면 걷는 그림을 쓴다.")] public Sprite dash;
        [Header("공격 · 준비, 타격, 마무리")]
        public Pose windup;
        public Pose swing, follow;
        [Tooltip("마무리 자세를 유지하는 비율. 그 뒤에는 서거나 걷는 그림으로 돌아간다."),Range(0,1)] public float hold=.6f;

        public bool Valid => idle && walk.Length>0 && Array.TrueForAll(walk,s=>s) && lift.Length==walk.Length &&
            Complete(windup) && Complete(swing) && Complete(follow);
        bool Complete(Pose pose) => pose.stand && pose.walk!=null && pose.walk.Length==walk.Length && Array.TrueForAll(pose.walk,s=>s);
    }
}
