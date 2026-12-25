using UnityEngine;

namespace DarkFantasy.Data
{
    public enum DamageRounding { None, Nearest, Up, Down }

    // 모든 피해에 공통으로 쓰는 규칙. Resources/CombatRules 에셋에서 바꾼다.
    [CreateAssetMenu(menuName = "Dark Fantasy/Combat Rules", fileName = "CombatRules")]
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public sealed partial class CombatRulesData : ScriptableObject
    {
        [Header("정수 변환")]
        [Tooltip("모든 배율과 방어력을 계산한 마지막에 한 번만 적용한다")]
        public DamageRounding rounding = DamageRounding.Nearest;
        [Tooltip("플레이어가 받는 피해에도 적용한다. 플레이어는 체력이 적어 소수점의 영향이 크다")]
        public bool roundPlayerDamage;
        [Header("상태이상 최대 중첩")]
        [Tooltip("시너지 0단계부터 순서대로. Shared Cap을 켠 상태이상이 모두 이 표를 쓴다")]
        [Min(1)] public int[] stackCaps = { 50, 200, 400, 600, 800, 1000 };
        public int StackCap(int tier) => Mathf.Max(1, stackCaps[Mathf.Clamp(tier, 0, stackCaps.Length - 1)]);

        public float Round(float damage, Faction target)
        {
            if (damage <= 0 || (target == Faction.Player && !roundPlayerDamage)) return damage;
            // 적중한 피해가 반올림으로 0이 되지는 않는다.
            return rounding switch
            {
                DamageRounding.Nearest => Mathf.Max(1, Mathf.Floor(damage + .5f)),
                DamageRounding.Up => Mathf.Ceil(damage - .001f),
                DamageRounding.Down => Mathf.Max(1, Mathf.Floor(damage + .001f)),
                _ => damage
            };
        }

        [Header("화면 크기에 맞춘 거리")]
        [Tooltip("스킬, 무기, 몬스터 공격의 모든 거리에 곱하는 값. 각 데이터에는 기준 거리를 그대로 적는다."), Range(.3f, 1.5f)]
        public float reachScale = .7f;
        public static float Reach => Load().reachScale;

        static CombatRulesData instance;
        public static CombatRulesData Load()
        {
            if (!instance) instance = Resources.Load<CombatRulesData>("CombatRules");
            return instance ? instance : instance = CreateInstance<CombatRulesData>();
        }
    }
}
