using System.Collections.Generic;
using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    // 같은 능력치와 수치여도 서로 다른 출처를 별개 객체로 관리한다.
    public sealed class StatModifier
    {
        public readonly RelicInstance Source;
        // 태그 조건부 보정은 캐릭터 상시 능력치와 분리해 공격별로 조회한다.
        public readonly SynergyData SynergySource;
        public readonly int Tier;
        public readonly EffectScope Scope;
        public readonly EffectCondition Condition;
        internal StatModifier(SynergyData source, int tier, SynergyEffectData effect)
        {
            SynergySource = source;
            Tier = tier;
            Scope = effect.scope;
            Condition = effect.condition;
            Mode = effect.unit == EffectUnit.Percent ? ModifierMode.Percent : ModifierMode.Flat;
            Amount = effect.value;
        }
        public readonly StatKind Stat;
        public readonly ModifierMode Mode;
        public readonly float Amount;
        // 최대 체력 유물을 벗은 뒤에도 남아 있는, 장착할 때 받은 체력. 같은 유물을 넣고 빼며 회복하는 것을 막는다.
        internal float HealthCredit;
        internal bool RaisesHealth => Source != null && Stat == StatKind.MaxHealth;
        public readonly string ProgressionSource;
        internal StatModifier(StatKind stat,float amount)
        {
            Stat=stat;
            Mode=ModifierMode.Percent;
            Amount=amount;
        }
        internal StatModifier(string source, StatKind stat, float amount,ModifierMode mode=ModifierMode.Flat)
        {
            ProgressionSource = source;
            Stat = stat;
            Mode = mode;
            Amount = amount;
        }

        internal StatModifier(RelicInstance source, RelicEffect effect)
        {
            Source = source;
            Stat = effect.stat;
            Mode = effect.mode;
            Amount = effect.amount;
        }
    }

    public sealed class RelicInstance
    {
        public sealed class EffectState
        {
            public readonly RelicEffect Data;
            public readonly StatModifier Modifier;
            public int Count { get; internal set; }
            public bool Applied { get; internal set; }
            internal float readyAt, expires;
            public float Cooldown => Mathf.Max(0, readyAt - Time.time);
            public float Remaining => Applied ? Mathf.Max(0, expires - Time.time) : 0;
            internal EffectState(RelicInstance source, RelicEffect effect)
            {
                Data = effect;
                if (effect.action == RelicAction.Modify) Modifier = new StatModifier(source, effect);
            }
        }

        public readonly RelicData Data;
        public readonly CharacterStats Owner;
        public readonly EffectState[] Effects;
        public int Slot { get; internal set; }
        public bool Active { get; internal set; }
        public int TriggerCount { get; internal set; }
        readonly HashSet<(StatusEffectController target, StatusEffectType type)> applied = new();

        internal RelicInstance(RelicData data, CharacterStats owner)
        {
            Data = data;
            Owner = owner;
            Effects = new EffectState[data.effects.Length];
            for (int i = 0; i < Effects.Length; i++) Effects[i] = new EffectState(this, data.effects[i]);
        }

        internal void Track(StatusEffectController target, StatusEffectType type)
        {
            applied.Add((target, type));
        }

        internal void Forget(StatusEffectController target, StatusEffectType type)
        {
            if (Active) applied.Remove((target, type));
        }

        internal void Release()
        {
            Active = false;
            foreach (var state in Effects)
            {
                if (state.Applied && Owner) Owner.SetModifier(state.Modifier, false);
                state.Applied = false;
                state.expires = 0; // 재장착으로 발동 대기시간을 초기화하지 않는다.
            }
            foreach (var pair in applied)
                if (pair.target) pair.target.RemoveSource(pair.type, this);
            applied.Clear();
        }
    }
}
