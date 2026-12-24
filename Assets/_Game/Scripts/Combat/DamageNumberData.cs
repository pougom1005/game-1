using UnityEngine;

namespace DarkFantasy.Data
{
    // 피해 숫자의 색과 움직임. Resources/DamageNumbers 에셋의 값을 바꾸면 모든 몬스터에 적용된다.
    [CreateAssetMenu(menuName = "Dark Fantasy/Damage Numbers", fileName = "DamageNumbers")]
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public sealed partial class DamageNumberData : ScriptableObject
    {
        public DamageNumber prefab;
        public Color normal = Color.white;
        public Color critical = new Color32(255, 219, 50, 255);
        [Min(.1f)] public float criticalScale = 1.3f;
        [Tooltip("떠오르며 사라질 때까지의 시간")]
        [Min(.05f)] public float seconds = .8f;
        [Min(0)] public float rise = .7f;
        [Tooltip("머리 위 기준점에서 띄우는 높이. 상태이상 아이콘 줄보다 위여야 한다")]
        [Min(0)] public float height = .62f;
        [Tooltip("연속 피해 숫자를 흩어 놓는 좌우 간격과 줄 높이")]
        public Vector2 scatter = new(.55f, .42f);
        [Tooltip("이 시간 안에 이어진 피해를 연속으로 보고 다른 칸에 띄운다")]
        [Min(0)] public float burst = .4f;
        [Tooltip("화면에 동시에 띄우는 최대 개수. 넘으면 가장 오래된 숫자를 다시 쓴다")]
        [Min(1)] public int limit = 150;

        static DamageNumberData instance;
        public static DamageNumberData Load() => instance ? instance :
            instance = Resources.Load<DamageNumberData>("DamageNumbers");
    }
}
