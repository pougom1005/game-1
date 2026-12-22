using System;
using System.Collections.Generic;
using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SkillController))]
    public sealed class RelicController : MonoBehaviour
    {
        SkillController skills;
        CharacterStats stats;
        PlayerMovement movement;
        PlayerDodge dodge;
        Health hp;
        PlayerState lastState;
        readonly List<RelicInstance> equipped = new();
        readonly List<RelicInstance.EffectState> timed = new();
        public IReadOnlyList<RelicInstance> Equipped => equipped;
        public event Action<RelicInstance, RelicInstance.EffectState> Triggered;
        bool evaluating, dispatching;

        void Awake()
        {
            skills = GetComponent<SkillController>();
            stats = GetComponent<CharacterStats>();
            hp = GetComponent<Health>();
            movement = GetComponent<PlayerMovement>();
            dodge = GetComponent<PlayerDodge>();
        }

        void OnEnable()
        {
            skills.Slots.EquipmentChanged += OnEquipment;
            skills.Cast += OnCast;
            hp.Changed += OnHealth;
            hp.Effects.Changed += Evaluate;
            hp.Dealt += OnDealt;
            hp.Damaged += OnDamaged;
            hp.Inflicted += OnStatus;
            hp.Died += StopAll;
            dodge.Started += OnDodge;
            dodge.Completed += OnCompleted;
            foreach (var entry in skills.Slots.Equipped(SharedItemType.Relic)) OnEquipment(entry,true);
        }

        void OnDisable()
        {
            skills.Slots.EquipmentChanged -= OnEquipment;
            skills.Cast -= OnCast;
            hp.Changed -= OnHealth;
            hp.Effects.Changed -= Evaluate;
            hp.Dealt -= OnDealt;
            hp.Damaged -= OnDamaged;
            hp.Inflicted -= OnStatus;
            hp.Died -= StopAll;
            dodge.Started -= OnDodge;
            dodge.Completed -= OnCompleted;
            StopAll();
        }

        public int Equip(RelicData data) => skills.Equip(data);
        public bool Unequip(int slot) => skills.Slots[slot]?.Relic != null && skills.Unequip(slot);

        void OnEquipment(SharedSlots.Entry entry, bool added)
        {
            var relic = entry.Relic;
            if (relic == null) return;
            if (added)
            {
                if (hp.IsDead || relic.Active) return;
                equipped.Add(relic);
                relic.Active = true;
            }
            else
            {
                equipped.Remove(relic);
                for (int i = timed.Count - 1; i >= 0; i--)
                    if (timed[i].Modifier.Source == relic) timed.RemoveAt(i);
                relic.Release();
            }
            Evaluate();
        }

        void StopAll()
        {
            timed.Clear();
            foreach (var relic in equipped) relic.Release();
            equipped.Clear();
        }

        void Update()
        {
            if (equipped.Count == 0 || hp.IsDead) return;
            if (movement && lastState != movement.State)
            {
                lastState = movement.State;
                Evaluate();
            }
            for (int i = timed.Count - 1; i >= 0; i--)
            {
                var state = timed[i];
                if (Time.time < state.expires) continue;
                timed.RemoveAt(i);
                state.Applied = false;
                stats.SetModifier(state.Modifier, false);
            }
        }

        void OnHealth(float current, float maximum) => Evaluate();

        // 조건이 바뀔 때만 등록/해제한다. 최대 체력 변경에 의한 재진입도 차단한다.
        void Evaluate()
        {
            if (evaluating || hp.IsDead || !isActiveAndEnabled) return;
            evaluating = true;
            try
            {
                // 최대 체력 등 상시 보정을 먼저 반영해야 장착 순서와 무관하게 체력 조건이 일치한다.
                for (int pass = 0; pass < 2; pass++)
                foreach (var relic in equipped)
                foreach (var state in relic.Effects)
                {
                    var e = state.Data;
                    if (state.Modifier == null || (pass == 0) != (e.trigger == RelicTrigger.Always)) continue;
                    bool apply;
                    switch (e.trigger)
                    {
                        case RelicTrigger.Always: apply = true; break;
                        case RelicTrigger.HealthRatio: apply = hp.Current <= hp.Maximum * e.threshold; break;
                        case RelicTrigger.HasStatus: apply = hp.Effects.Get(e.requiredStatus) != null; break;
                        case RelicTrigger.PlayerState: apply = movement && movement.State == e.requiredState; break;
                        default: continue;
                    }
                    if (state.Applied == apply) continue;
                    state.Applied = apply;
                    stats.SetModifier(state.Modifier, apply);
                }
            }
            finally { evaluating = false; }
        }

        void OnDealt(DamageResult result, bool lethal)
        {
            var hit = result.Info;
            var target = hit.Target as Health;
            if (!target) return;
            if (lethal && target.Team == Faction.Enemy) Fire(RelicTrigger.Kill, target, hit.OriginRelic);
            if (hit.Depth > 0 || hit.OriginRelic != null || hit.IsStatusDamage) return;
            if (hit.Cause == DamageCause.Weapon) Fire(RelicTrigger.BasicHit, target);
            else if (hit.Cause == DamageCause.Skill) Fire(RelicTrigger.SkillHit, target);
            else return;
            Fire(RelicTrigger.DirectHit, target);
            if (result.IsCritical) Fire(RelicTrigger.Critical, target);
        }

        void OnStatus(Health target, StatusEffectData effect, DamageInfo hit)
        {
            if (hit.OriginRelic == null && hit.Depth == 0) Fire(RelicTrigger.StatusApplied, target);
        }

        void OnDamaged(DamageResult result)
        {
            var hit = result.Info;
            if (hit.OriginRelic == null)
                Fire(RelicTrigger.Damaged, hit.Attacker ? hit.Attacker.GetComponent<Health>() : null);
        }

        void OnDodge() => Fire(RelicTrigger.DodgeStarted, hp);
        void OnCompleted() => Fire(RelicTrigger.DodgeCompleted, hp);
        void OnCast(SkillInstance skill) => Fire(RelicTrigger.SkillCast, hp);

        void Fire(RelicTrigger trigger, Health target, RelicInstance excluded = null)
        {
            if (hp.IsDead || (dispatching && trigger != RelicTrigger.Kill)) return;
            bool previous = dispatching;
            dispatching = true;
            try
            {
                for (int i = equipped.Count - 1; i >= 0; i--)
                {
                    if (i >= equipped.Count) continue;
                    var relic = equipped[i];
                    if (relic == excluded) continue;
                    foreach (var state in relic.Effects)
                    {
                        var e = state.Data;
                        if (!relic.Active || e.trigger != trigger || state.Cooldown > 0 || e.chance <= 0) continue;
                        if (e.chance < 1 && UnityEngine.Random.value >= e.chance) continue;
                        if (!Execute(relic, state, target)) continue;
                        state.readyAt = Time.time + e.cooldown;
                        state.Count++;
                        relic.TriggerCount++;
                        Triggered?.Invoke(relic, state);
                    }
                }
            }
            finally { dispatching = previous; }
        }

        bool Execute(RelicInstance relic, RelicInstance.EffectState state, Health target)
        {
            var e = state.Data;
            switch (e.action)
            {
                case RelicAction.Modify:
                    if (e.duration <= 0) return false;
                    state.expires = Time.time + e.duration;
                    if (!state.Applied)
                    {
                        state.Applied = true;
                        timed.Add(state);
                        stats.SetModifier(state.Modifier, true);
                    }
                    return true;
                case RelicAction.Heal:
                    hp.Heal(e.amount);
                    return true;
                default:
                    if (!target || target.IsDead) return false;
                    var hit = new DamageInfo(gameObject, target, hp.Team, relic.Data.tags,
                        e.amount, 1, 0, 1, depth: 1, item: relic.Data, originRelic: relic);
                    if (e.action == RelicAction.Damage)
                    {
                        if (target.Team == hp.Team) return false;
                        target.TakeDamage(hit);
                        return true;
                    }
                    return e.status && target.Effects.Apply(e.status, new StatusEffectContext(hit),
                        Mathf.Max(1, Mathf.RoundToInt(e.amount)));
            }
        }
    }
}
