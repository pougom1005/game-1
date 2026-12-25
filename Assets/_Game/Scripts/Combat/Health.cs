using System;
using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    public enum Faction { Neutral, Player, Enemy }

    [DefaultExecutionOrder(-100)]
    public sealed class Health : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(1)] float maximum = 100f;
        [SerializeField] float defense;
        public float Maximum => maximum;
        public Faction Team { get; internal set; }
        public float Current { get; private set; }
        internal bool ProtectedInTown { get; set; }
        // 소환 중인 몬스터는 피해와 상태이상을 받지 않는다.
        public bool Untouchable { get; internal set; }
        public bool IsDead => Current <= 0;
        public float Defense { get => defense; set => defense = value; }
        public float DefenseReduction { get; set; }
        public float DamageTakenIncrease { get; set; }
        public event Action<float, float> Changed;
        public event Action<DamageResult> Damaged;
        public event Action<DamageResult, bool> Dealt;
        public event Action<Health, Data.StatusEffectData, DamageInfo> Inflicted;
        internal void ReportStatus(Health target, Data.StatusEffectData effect, DamageInfo hit)
            => Inflicted?.Invoke(target, effect, hit);
        public event Action Died;

        public StatusEffectController Effects { get; private set; }
        public float EffectiveDefense => Mathf.Max(0, (defense - DefenseReduction - Effects.FlatReduction) *
            Mathf.Max(0, 1 - Effects.DefenseRate));
        // 유물 등 능력치에서 오는 받는 피해 보정. 감소는 음수다.
        internal float StatTakenIncrease;
        public float TotalTakenIncrease => DamageTakenIncrease + StatTakenIncrease + Effects.TakenIncrease;

        // 등급 때문에 커진 몸의 두께. 플레이어의 공격 거리는 이만큼 바깥에서 잰다. 일반 몬스터는 0이다.
        internal float Girth;
        internal float DistanceTo(Vector2 point) => Mathf.Max(0,Vector2.Distance(transform.position,point)-Girth);

        // 방패나 회피로 줄어든 뒤 남는 피해의 비율. 상태이상 피해에는 적용하지 않는다.
        internal Func<DamageInfo,float> Mitigation;

        // 보호막처럼 방어력과 다른 피해 감소를 모두 계산한 뒤 마지막에 한 번만 곱하는 배율. 상태이상 피해에도 적용한다.
        internal float FinalDamageScale = 1;

        internal float ZoneAttack, ZoneSlow, Wind, Inertia=1;
        internal Vector2 Terrain(Vector2 previous,Vector2 desired,float speed) =>
            Vector2.Lerp(previous,desired*((1-ZoneSlow)*(1-Effects.SlowRate)),1/Inertia)+Vector2.right*(Wind*speed);
        PlayerDodge dash;
        void Awake()
        {
            dash=GetComponent<PlayerDodge>();
            Current = maximum;
            if (!TryGetComponent(out StatusEffectController effects))
                effects = gameObject.AddComponent<StatusEffectController>();
            Effects = effects;
        }

        public void SetMaximum(float value, bool keepRatio = false)
        {
            float ratio = Current / maximum;
            maximum = Mathf.Max(1, value);
            Current = keepRatio ? ratio * maximum : Mathf.Min(Current, maximum);
            Changed?.Invoke(Current, maximum);
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0 || Current >= maximum) return;
            Current = Mathf.Min(Current + amount, maximum);
            Changed?.Invoke(Current, maximum);
        }

        public DamageResult TakeDamage(DamageInfo info)
        {
            // 공격을 만든 쪽은 진영 설정과 관계없이 자신의 공격에 피해를 받지 않는다.
            if (info.OwnedBy(this) || (dash && dash.Invincible) || ProtectedInTown || Untouchable || IsDead || !ReferenceEquals(info.Target, this) ||
                (Team != Faction.Neutral && Team == info.SourceTeam))
                return new DamageResult(info, false, 0);
            var result = DamageCalculator.Calculate(info, EffectiveDefense, DamageTakenIncrease + StatTakenIncrease, Effects.TakenIncrease);
            if (Mitigation != null && !info.IsStatusDamage)
                result = new DamageResult(info, result.IsCritical, result.FinalDamage * Mathf.Clamp01(Mitigation(info)));
            if (FinalDamageScale != 1)
                result = new DamageResult(info, result.IsCritical, result.FinalDamage * Mathf.Max(0, FinalDamageScale));
            result = new DamageResult(info, result.IsCritical, CombatRulesData.Load().Round(result.FinalDamage, Team));
            Current = Mathf.Max(0, Current - result.FinalDamage);
            bool lethal = IsDead;
            Changed?.Invoke(Current, maximum);
            Damaged?.Invoke(result);
            if (info.Cause == DamageCause.Weapon && info.Depth == 0 && result.FinalDamage > 0) Effects.OnBasicAttack();
            if (lethal)
            {
                Effects.Clear();
                if (dash) dash.Cancel();
                Died?.Invoke();
            }
            else if (!IsDead && ElementEffectResolver.Catalog)
                ElementEffectResolver.Catalog.Resolve(this, info);
            // 처치 여부는 이번 피해가 체력을 0으로 만든 순간에만 참이다.
            if (info.Attacker && info.Attacker.TryGetComponent(out Health source))
                source.Dealt?.Invoke(result, lethal);
            return result;
        }

        // 저장된 도전을 이어 갈 때 당시의 체력으로 되돌린다.
        internal void Restore(float value)
        {
            Current = Mathf.Clamp(value, 1, maximum);
            Changed?.Invoke(Current, maximum);
        }

        // 우두머리가 쓰러져 함께 사라지는 부하. 피해가 아니므로 피해 숫자와 처치 효과가 없다.
        internal void Perish()
        {
            if (IsDead) return;
            Current = 0;
            Changed?.Invoke(0, maximum);
            Effects.Clear();
            Died?.Invoke();
        }

        // 사망 후에는 일반 회복으로 되살아나지 않는다.
        public void RestoreFull()
        {
            Current = maximum;
            Changed?.Invoke(Current, maximum);
        }
    }
}
