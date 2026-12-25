using System;
using UnityEngine;

namespace DarkFantasy.Data
{
    // 몬스터의 프레임 애니메이션. 비워 두면 기본 그림을 기울이고 눌러서 움직인다.
    // 모든 그림은 오른쪽을 향하고 기준점에서 발까지의 거리가 같아야 한다. 무기는 그림에 함께 그린다.
    [CreateAssetMenu(menuName="Dark Fantasy/Enemy motion",fileName="EnemyMotion")]
    public sealed class EnemyMotionData : ScriptableObject
    {
        // 공격 하나의 그림. 준비, 타격, 마무리가 각각 실제 공격 시간에 맞춰 넘어간다.
        [Serializable] public struct Clip
        {
            [Tooltip("이 그림을 쓸 공격의 이름. 이름이 같은 동작이 여럿이면 연속 공격에서 번갈아 쓴다.")] public string title;
            public Sprite[] ready, strike, settle;
        }
        public Sprite[] idle=Array.Empty<Sprite>(), walk=Array.Empty<Sprite>();
        [Tooltip("서 있는 그림을 한 바퀴 돌리는 시간"),Min(.1f)] public float breath=1.2f;
        [Tooltip("걷는 그림을 한 바퀴 돌리는 동안 나아가는 거리"),Min(.1f)] public float stride=2.4f;
        [Tooltip("쓰러진 그림. 비워 두면 기본 그림 그대로 사라진다.")] public Sprite down;
        [Tooltip("일반 몬스터를 정예로 올릴 때 바꿔 쓰는, 픽셀 크기가 맞는 큰 그림의 모션")] public EnemyMotionData elite;
        public Clip[] clips=Array.Empty<Clip>();

        public static Sprite At(Sprite[] frames,float t)=>frames==null || frames.Length==0?null:frames[Mathf.Clamp((int)(t*frames.Length),0,frames.Length-1)];
        public bool Find(string title,int blow,out Clip clip)
        {
            clip=default;
            int count=0;
            foreach(var item in clips) if(item.title==title) count++;
            if(count==0) return false;
            int skip=blow%count;
            foreach(var item in clips) if(item.title==title && skip--==0) { clip=item;break; }
            return true;
        }
    }
}
