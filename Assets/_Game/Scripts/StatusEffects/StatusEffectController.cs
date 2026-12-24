using System;
using System.Collections.Generic;
using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    [DisallowMultipleComponent]
    public sealed class StatusEffectController : MonoBehaviour
    {
        readonly Dictionary<StatusEffectType, StatusEffectInstance> active = new();
        readonly List<StatusEffectInstance> pending = new();
        // 중첩 획득 제한이 풀리는 시각. 효과가 터지거나 사라진 뒤에도 이어진다.
        readonly Dictionary<StatusEffectType, float> nextGain = new();
        Health health;
        CharacterStats stats;
        EnemyController enemy;
        public event Action Changed;
        public IEnumerable<StatusEffectInstance> Active => active.Values;
        bool IsBoss => enemy && enemy.Data && enemy.Data.rank == EnemyRank.Boss;
        // 행동 불능 여부. 보스는 빙결이 쌓여도 움직일 수 있다.
        public bool Frozen => Get(StatusEffectType.Freeze) is { } ice && (ice.Data.stunsBoss || !IsBoss);
        // 이동 속도를 줄이는 비율
        public float SlowRate => Get(StatusEffectType.Slow) is StatusEffectInstance slow ? Mathf.Clamp(slow.Data.amount * slow.Stacks, 0, .8f) : 0;
        // 마지막으로 빙결이 풀린 시각. 여러 몬스터가 쉬지 않고 얼리는 것을 막는 데 쓴다.
        internal float ThawedAt { get; private set; } = -10;
        public float FlatReduction => Reduction(false);
        public float DefenseRate => Reduction(true);
        public float TakenIncrease => Get(StatusEffectType.Curse) is StatusEffectInstance curse ?
            (curse.Data.amount + curse.Bonus(SynergyEffect.CurseRate)) * (1 + curse.StatBonus(StatKind.CurseEffect)) : 0;

        void Awake()
        {
            health = GetComponent<Health>();
            stats = GetComponent<CharacterStats>();
            enemy = GetComponent<EnemyController>();
            enabled = false;
        }

        public StatusEffectInstance Get(StatusEffectType type) => active.TryGetValue(type, out var value) ? value : null;

        void OnDestroy()
        {
            foreach (var effect in active.Values) effect.ForgetSources();
        }

        float Reduction(bool rate)
        {
            var effect = Get(StatusEffectType.Collapse);
            if (effect == null || effect.Data.percentage != rate) return 0;
            return rate ? Mathf.Clamp01(effect.Data.amount * effect.Stacks + effect.Bonus(SynergyEffect.CollapseRate))
                : effect.Data.amount * effect.Stacks;
        }

        void Notify(StatusEffectType type)
        {
            enabled = active.Count != 0;
            if (type == StatusEffectType.Blessing && stats) stats.RefreshStats();
            Changed?.Invoke();
        }

        public bool Apply(StatusEffectData data, StatusEffectContext context, int count = 1, float chanceScale = 1)
        {
            if (!data || data.element == ElementTag.NonElemental || health.IsDead || health.Untouchable || count <= 0) return false;
            var type = data.effectType;
            if (type == StatusEffectType.Blessing && !stats) return false;
            float chance = data.chance * chanceScale;
            if (!data.affectsBoss && IsBoss) return false;
            if (type == StatusEffectType.Freeze && IsBoss)
                chance *= 1 - data.bossResistance;
            if (chance <= 0 || (chance < 1 && UnityEngine.Random.value >= chance)) return false;
            // 여러 스킬이 동시에 맞아도 정해진 시간마다 한 번만 부여한다.
            if (data.stackCooldown > 0)
            {
                if (nextGain.TryGetValue(type, out float next) && Time.time < next - .0001f) return false;
                nextGain[type] = Time.time + data.stackCooldown;
                count = 1;
            }

            var effect = Get(type);
            if (effect == null || effect.Data != data)
            {
                effect?.ForgetSources();
                effect = new StatusEffectInstance(data, health);
                active[type] = effect;
            }
            bool wasFull = effect.AtLimit;
            effect.Add(context, count);
            var origin = context.Hit.OriginRelic;
            if (origin != null && effect.Contains(origin)) origin.Track(this, type);
            effect.AtLimit = effect.Stacks >= effect.Capacity;
            bool fire = data.trigger == EffectTrigger.OnApply ||
                (data.trigger == EffectTrigger.AtMaximum && effect.AtLimit && !wasFull);
            Notify(type);
            if (context.Hit.Attacker && context.Hit.Attacker.TryGetComponent(out Health source))
                source.ReportStatus(health, data, context.Hit);
            if (fire && Get(type) == effect) Trigger(type);
            return true;
        }

        public void Trigger(StatusEffectType type)
        {
            var effect = Get(type);
            if (effect == null || health.IsDead) return;
            var data = effect.Data;
            int stacks = effect.Stacks;
            // 2차 피해 이벤트가 들어오기 전에 소모하여 같은 최대 중첩을 두 번 처리하지 않는다.
            if (data.consume != ConsumeMode.None)
                Reduce(type, data.consume == ConsumeMode.All ? stacks : 1);
            switch (type)
            {
                case StatusEffectType.Pressure:
                    // 시간이 다 되어 터지는 수압은 쌓인 만큼 강해진다.
                    Deal(effect, health, data.amount * (data.trigger == EffectTrigger.OnExpire ? stacks : 1));
                    break;
                case StatusEffectType.Freeze:
                    if (data.trigger == EffectTrigger.OnExpire) Deal(effect, health, data.amount * stacks);
                    break;
                case StatusEffectType.Shock:
                    // 최대 중첩에서 터지는 감전은 대상에게 직접 방전하고, 그 외에는 주변으로 이어진다.
                    if (data.trigger == EffectTrigger.AtMaximum) Deal(effect, health, data.amount);
                    else ElementReactionSystem.Chain(effect,
                        stacks * (data.targetsPerStack + Mathf.RoundToInt(effect.Bonus(SynergyEffect.ChainTargets))), data.amount);
                    break;
                case StatusEffectType.Spread:
                    ElementReactionSystem.Spread(effect);
                    break;
            }
        }

        // 일반 공격에 맞으면 쌓인 감전을 모두 소모해 터뜨린다. 그 공격에 쓰러졌어도 연쇄는 이어진다.
        internal void OnBasicAttack()
        {
            var effect = Get(StatusEffectType.Shock);
            if (effect == null || effect.Data.trigger != EffectTrigger.OnBasicAttack) return;
            var data = effect.Data;
            float blast = data.amount * effect.Stacks;
            Reduce(StatusEffectType.Shock, effect.Stacks);
            Deal(effect, health, blast);
            // 연쇄 대상 수와 피해는 쌓인 중첩이 아니라 단계와 아래 두 값으로 정한다.
            ElementReactionSystem.Chain(effect, data.targetsPerStack + Mathf.RoundToInt(effect.Bonus(SynergyEffect.ChainTargets)),
                data.chainAmount + blast * data.chainShare);
        }

        internal static void Deal(StatusEffectInstance effect, Health target, float amount)
        {
            if (!target || target.IsDead || amount <= 0) return;
            var hit = effect.Context.Hit;
            var data = effect.Data;
            target.TakeDamage(new DamageInfo(hit.Attacker, target, hit.SourceTeam, hit.Tags, amount, 1 + effect.DamageBonus,
                data.allowCritical ? hit.CriticalChance : 0, hit.CriticalMultiplier, data, hit.Depth + 1,
                hit.Item, hit.OriginRelic, effect.Bonuses));
        }

        public void Reduce(StatusEffectType type, int count = 1)
        {
            var effect = Get(type);
            if (effect == null || count <= 0) return;
            effect.Remove(count);
            if (effect.Stacks == 0)
            {
                active.Remove(type);
                if (type == StatusEffectType.Freeze) ThawedAt = Time.time;
            }
            Notify(type);
        }

        public bool Dispel(StatusEffectType type)
        {
            var effect = Get(type);
            if (effect == null || !effect.Data.dispellable) return false;
            Reduce(type, effect.Stacks);
            return true;
        }

        internal void RemoveSource(StatusEffectType type, RelicInstance source)
        {
            var effect = Get(type);
            if (effect == null || !effect.RemoveSource(source)) return;
            if (effect.Stacks == 0) active.Remove(type);
            Notify(type);
        }

        public void Clear()
        {
            if (active.Count == 0) return;
            bool blessed = active.ContainsKey(StatusEffectType.Blessing);
            foreach (var effect in active.Values) effect.ForgetSources();
            active.Clear();
            nextGain.Clear();
            enabled = false;
            if (blessed && stats) stats.RefreshStats();
            Changed?.Invoke();
        }

        void Update()
        {
            // 피해로 사망하거나 다른 효과가 추가되어도 현재 순회를 안전하게 끝낸다.
            pending.Clear();
            foreach (var item in active.Values) pending.Add(item);
            float now = Time.time;
            foreach (var effect in pending)
            {
                var data = effect.Data;
                if (effect.Sync()) Notify(data.effectType);
                while (Get(data.effectType) == effect)
                {
                    float expiry = effect.FirstExpiry;
                    // 만료와 마지막 틱이 같은 시각이면 피해부터 처리한다.
                    if (effect.NextTick <= now && effect.NextTick <= expiry + .0001f)
                    {
                        effect.Ticked();
                        float damage = effect.TickDamage;
                        // 소모한 뒤에 피해를 주어, 이 피해로 생긴 변화가 이번 계산에 섞이지 않게 한다.
                        if (data.consumeRate > 0) Reduce(data.effectType, effect.TickStacks);
                        Deal(effect, health, damage);
                    }
                    else if (expiry <= now)
                    {
                        if (data.trigger == EffectTrigger.OnExpire)
                        {
                            Trigger(data.effectType);
                            if (Get(data.effectType) == effect) Reduce(data.effectType, effect.Stacks);
                        }
                        else Reduce(data.effectType);
                    }
                    else break;
                }
            }
            pending.Clear();
        }
    }
}
