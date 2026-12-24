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
        public int Stacks { get; private set; }
        public float Remaining => Stacks == 0 ? 0 : Mathf.Max(0, batches[0].End - Time.time);
        public float UntilTick => Mathf.Max(0, NextTick - Time.time);
        // 이번 틱에 피해로 바뀌는 중첩 수. 소모형은 현재 중첩의 일정 비율을 올림하고, 나머지는 전체 중첩을 쓴다.
        public int TickStacks => Data.consumeRate <= 0 ? Stacks : Mathf.Clamp(Mathf.CeilToInt(Stacks * Data.consumeRate - .0001f), 1, Stacks);
        public float TickDamage => Data.interval > 0 ? Data.amount * TickStacks : 0;
        SynergyController owner;
        SynergyModifiers snapshot, applied;
        bool initialized, live;
        float lastInterval, lastDuration;
        public SynergyModifiers Bonuses => live && owner ? owner.Bonuses : snapshot;
        public float Bonus(SynergyEffect type) => Bonuses?.Value(type) ?? 0;
        // 유물 보정은 부여한 캐릭터의 현재 능력치에서 읽어 해제 즉시 사라진다.
        internal float StatBonus(StatKind stat) => Attacker && Attacker.TryGetComponent<CharacterStats>(out var stats) ? stats.Bonus(stat) : 0;
        public int Capacity => Data.sharedCap ? CombatRulesData.Load().StackCap(Bonuses?.Tier(Data.element) ?? 0) : Mathf.Max(1, Data.maxStacks);
        public float Duration => Data.duration * (Data.effectType == StatusEffectType.Freeze ?
            1 + Bonus(SynergyEffect.FreezeDuration) + StatBonus(StatKind.FreezeDuration) : 1);
        public float Interval => Data.effectType == StatusEffectType.Poison ?
            Mathf.Max(owner ? Mathf.Max(.01f, owner.minimumPoisonInterval) : .01f,
                Data.interval * (1 - Bonus(SynergyEffect.PoisonSpeed))) : Data.interval;
        // 중첩당 피해는 단계와 관계없이 고정이며, 유물의 상태이상 피해 보정만 더해진다.
        public float DamageBonus => Data.effectType switch
        {
            StatusEffectType.Burn => StatBonus(StatKind.BurnDamage),
            StatusEffectType.Shock => StatBonus(StatKind.ShockDamage),
            StatusEffectType.Poison => StatBonus(StatKind.PoisonDamage),
            _ => 0
        };
        public bool HasOriginal => batches.Exists(b => !b.Propagated);
        internal float NextTick;
        internal bool AtLimit;
        bool ticked;

        // 같은 출처의 중첩은 묶어서 센다. 중첩이 1000개여도 목록은 출처 수만큼만 길어진다.
        sealed class Batch
        {
            public float End;
            public int Count;
            public bool Propagated;
            public StatusEffectContext Source;
            public RelicInstance Relic => Source.Hit.OriginRelic;
        }
        readonly List<Batch> batches = new();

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
            // 첫 발동까지의 대기는 간격과 관계없는 고정 시간이다.
            if (Data.interval > 0 && lastInterval > 0 && (ticked || Data.firstTick <= 0))
                NextTick = Time.time + Mathf.Max(0, NextTick-Time.time) * Interval / lastInterval;
            if (Data.effectType == StatusEffectType.Freeze)
                foreach (var batch in batches) batch.End += Duration - lastDuration;
            lastInterval = Interval;
            lastDuration = Duration;
            if (Stacks > Capacity) Remove(Stacks - Capacity);
            AtLimit = Stacks >= Capacity;
            return true;
        }

        internal void Ticked()
        {
            ticked = true;
            NextTick += Mathf.Max(.001f, Interval);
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
                NextTick = Data.interval > 0 ? Time.time + (Data.firstTick > 0 ? Data.firstTick : Interval) : float.PositiveInfinity;
            }
            else Sync();
            float end = Data.duration > 0 ? Time.time + Duration : float.PositiveInfinity;
            if (Data.stacking == StackMode.Replace) Remove(Stacks);
            if (Data.refresh == DurationMode.RefreshAll)
                foreach (var batch in batches) batch.End = end;
            if (Data.refresh == DurationMode.Keep && Stacks > 0) end = batches[0].End;
            int cap = Capacity;
            // 이미 가득 찬 원본 스택의 출처를 확산으로 덮어쓰지 않는다.
            if (Stacks >= cap && Data.refresh != DurationMode.Independent)
            {
                var last = batches[batches.Count-1];
                if (!context.FromSpread && (context.Hit.OriginRelic == null || last.Relic != null))
                {
                    var previous = last.Relic;
                    end = last.End;
                    if (--last.Count == 0) batches.Remove(last);
                    Stacks--;
                    Put(context, 1, end);
                    if (previous != null && !Contains(previous)) previous.Forget(Target.Effects, Data.effectType);
                    Context = context;
                }
                return;
            }
            Context = context;
            count = Mathf.Min(count, cap);
            int over = Stacks + count - cap;
            if (over > 0)
            {
                if (Data.refresh == DurationMode.Independent) Remove(over);
                else count -= over;
            }
            Put(context, count, end);
            Context = context;
        }

        void Put(StatusEffectContext context, int count, float end)
        {
            Stacks += count;
            foreach (var batch in batches)
            {
                if (batch.End != end || batch.Propagated != context.FromSpread || batch.Relic != context.Hit.OriginRelic) continue;
                batch.Count += count;
                batch.Source = context;
                return;
            }
            batches.Add(new Batch { End = end, Count = count, Propagated = context.FromSpread, Source = context });
        }

        internal float FirstExpiry => batches[0].End;

        internal void ForgetSources()
        {
            foreach (var batch in batches) batch.Relic?.Forget(Target.Effects, Data.effectType);
        }

        internal bool Contains(RelicInstance relic)
        {
            foreach (var batch in batches)
                if (batch.Relic == relic) return true;
            return false;
        }

        internal void Remove(int count)
        {
            count = Mathf.Min(count, Stacks);
            Stacks -= count;
            while (count > 0)
            {
                var first = batches[0];
                int taken = Mathf.Min(count, first.Count);
                count -= taken;
                first.Count -= taken;
                if (first.Count > 0) break;
                batches.RemoveAt(0);
                if (first.Relic != null && !Contains(first.Relic)) first.Relic.Forget(Target.Effects, Data.effectType);
            }
            if (Stacks > 0) Context = batches[batches.Count-1].Source;
            if (Stacks < Capacity) AtLimit = false;
        }

        internal bool RemoveSource(RelicInstance source)
        {
            int before = Stacks;
            foreach (var batch in batches) if (batch.Relic == source) Stacks -= batch.Count;
            if (Stacks == before) return false;
            batches.RemoveAll(b => b.Relic == source);
            if (Stacks > 0) Context = batches[batches.Count-1].Source;
            AtLimit = false;
            return true;
        }
    }
}
