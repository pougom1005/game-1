using System.Collections.Generic;
using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    public readonly struct StatusEffectContext
    {
        public readonly DamageInfo Hit;
        public readonly bool FromSpread;
        public StatusEffectContext(DamageInfo hit, bool fromSpread = false)
        {
            Hit = hit;
            FromSpread = fromSpread;
        }
    }

    public sealed class StatusEffectInstance
    {
        public readonly StatusEffectData Data;
        public readonly Health Target;
        public StatusEffectContext Context { get; private set; }
        public GameObject Attacker => Context.Hit.Attacker;
        public int Stacks => deadlines.Count;
        public float Remaining => Stacks == 0 ? 0 : Mathf.Max(0, deadlines[0] - Time.time);
        public float UntilTick => Mathf.Max(0, NextTick - Time.time);
        public float TickDamage => Data.interval > 0 ? Data.amount * Stacks : 0;
        SynergyController owner;
        SynergyModifiers snapshot, applied;
        bool initialized, live;
        float lastInterval, lastDuration;
        public SynergyModifiers Bonuses => live && owner ? owner.Bonuses : snapshot;
        public float Bonus(SynergyEffect type) => Bonuses?.Value(type) ?? 0;
        // 유물 보정은 부여한 캐릭터의 현재 능력치에서 읽어 해제 즉시 사라진다.
        internal float StatBonus(StatKind stat) => Attacker && Attacker.TryGetComponent<CharacterStats>(out var stats) ? stats.Bonus(stat) : 0;
        public int Capacity => Mathf.Max(1, Data.maxStacks + (Data.effectType == StatusEffectType.Burn ?
            Mathf.RoundToInt(Bonus(SynergyEffect.BurnCap)) : 0));
        public float Duration => Data.duration * (Data.effectType == StatusEffectType.Freeze ?
            1 + Bonus(SynergyEffect.FreezeDuration) + StatBonus(StatKind.FreezeDuration) : 1);
        public float Interval => Data.effectType == StatusEffectType.Poison ?
            Mathf.Max(owner ? Mathf.Max(.01f, owner.minimumPoisonInterval) : .01f,
                Data.interval * (1 - Bonus(SynergyEffect.PoisonSpeed))) : Data.interval;
        public float DamageBonus => Data.effectType switch
        {
            StatusEffectType.Burn => Bonus(SynergyEffect.BurnDamage) + StatBonus(StatKind.BurnDamage),
            StatusEffectType.Pressure => Bonus(SynergyEffect.PressureDamage),
            StatusEffectType.Freeze => Bonus(SynergyEffect.FreezeDamage),
            StatusEffectType.Shock => Bonus(SynergyEffect.ShockDamage) + StatBonus(StatKind.ShockDamage),
            StatusEffectType.Poison => Bonus(SynergyEffect.PoisonDamage) + StatBonus(StatKind.PoisonDamage),
            _ => 0
        };
        public bool HasOriginal => propagated.Contains(false);
        internal float NextTick;
        internal bool AtLimit;
        readonly List<float> deadlines = new List<float>();
        readonly List<bool> propagated = new List<bool>();
        readonly List<StatusEffectContext> sources = new();

        internal StatusEffectInstance(StatusEffectData data, Health target)
        {
            Data = data;
            Target = target;
        }

        // 기본은 최초 부여 시점 고정. 실시간 모드에서는 진행한 주기의 비율을 보존한다.
        internal bool Sync()
        {
            if (!initialized || applied == Bonuses) return false;
            applied = Bonuses;
            if (Data.interval > 0 && lastInterval > 0)
                NextTick = Time.time + Mathf.Max(0, NextTick-Time.time) * Interval / lastInterval;
            if (Data.effectType == StatusEffectType.Freeze)
                for (int i=0; i<Stacks; i++) deadlines[i] += Duration - lastDuration;
            lastInterval = Interval;
            lastDuration = Duration;
            if (Stacks > Capacity) Remove(Stacks - Capacity);
            AtLimit = Stacks >= Capacity;
            return true;
        }

        // 독립 지속 시간은 오래된 스택부터 만료하고, 전체 갱신은 틱 주기를 초기화하지 않는다.
        internal void Add(StatusEffectContext context, int count)
        {
            if (!initialized)
            {
                initialized = true;
                // 첫 지속시간부터 부여한 캐릭터의 보정을 읽을 수 있어야 한다.
                Context = context;
                owner = context.Hit.Synergies;
                live = owner && owner.liveStatuses;
                snapshot = applied = context.Hit.Bonuses;
                lastInterval = Interval;
                lastDuration = Duration;
                NextTick = Data.interval > 0 ? Time.time + Interval : float.PositiveInfinity;
            }
            else Sync();
            if (Data.effectType == StatusEffectType.Pressure)
                count += Mathf.RoundToInt(Bonus(SynergyEffect.PressureGain));
            float end = Data.duration > 0 ? Time.time + Duration : float.PositiveInfinity;
            if (Data.stacking == StackMode.Replace) Remove(Stacks);
            if (Data.refresh == DurationMode.RefreshAll)
                for (int i = 0; i < Stacks; i++) deadlines[i] = end;
            if (Data.refresh == DurationMode.Keep && Stacks > 0) end = deadlines[0];
            int cap = Capacity;
            // 이미 가득 찬 원본 스택의 출처를 확산으로 덮어쓰지 않는다.
            if (Stacks >= cap && Data.refresh != DurationMode.Independent)
            {
                if (!context.FromSpread && (context.Hit.OriginRelic == null || sources[Stacks-1].Hit.OriginRelic != null))
                {
                    propagated[Stacks - 1] = false;
                    var previous = sources[Stacks - 1].Hit.OriginRelic;
                    sources[Stacks - 1] = context;
                    if (previous != null && !Contains(previous)) previous.Forget(Target.Effects, Data.effectType);
                    Context = context;
                }
                return;
            }
            Context = context;
            for (int i = 0; i < Mathf.Min(count, cap); i++)
            {
                if (Stacks >= cap)
                {
                    if (Data.refresh != DurationMode.Independent) break;
                    Remove(1);
                }
                deadlines.Add(end);
                sources.Add(context);
                propagated.Add(context.FromSpread);
            }
        }

        internal float FirstExpiry => deadlines[0];

        internal void ForgetSources()
        {
            foreach (var source in sources)
                source.Hit.OriginRelic?.Forget(Target.Effects, Data.effectType);
        }

        internal bool Contains(RelicInstance relic)
        {
            foreach (var source in sources)
                if (source.Hit.OriginRelic == relic) return true;
            return false;
        }

        internal void Remove(int count)
        {
            count = Mathf.Min(count, Stacks);
            deadlines.RemoveRange(0, count);
            propagated.RemoveRange(0, count);
            for (int i = 0; i < count; i++)
            {
                var source = sources[0].Hit.OriginRelic;
                sources.RemoveAt(0);
                if (source != null && !Contains(source)) source.Forget(Target.Effects, Data.effectType);
            }
            if (Stacks > 0) Context = sources[Stacks-1];
            if (Stacks < Capacity) AtLimit = false;
        }

        internal bool RemoveSource(RelicInstance source)
        {
            int before = Stacks;
            for (int i = Stacks - 1; i >= 0; i--)
            {
                if (sources[i].Hit.OriginRelic != source) continue;
                deadlines.RemoveAt(i);
                propagated.RemoveAt(i);
                sources.RemoveAt(i);
            }
            if (Stacks == before) return false;
            if (Stacks > 0) Context = sources[Stacks-1];
            AtLimit = false;
            return true;
        }
    }
}
