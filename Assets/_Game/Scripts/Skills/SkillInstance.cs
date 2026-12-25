using System.Collections.Generic;
using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    public sealed class SkillInstance
    {
        public readonly System.Guid InstanceId = System.Guid.NewGuid();
        public readonly CommonSkillData Data;
        public readonly SkillController Owner;
        public int Slot { get; internal set; }
        public float Remaining { get; private set; }
        public float FinalCooldown { get; private set; }
        public bool Active { get; private set; }
        public bool Ready => Active && Remaining <= 0 && Owner.CanCast(Data);
        public bool WaitingForTarget { get; internal set; }
        // 화면에 맞춘 공통 거리 배율과 크기 보너스를 함께 곱한다.
        public float Size => CombatRulesData.Reach * (!Active ? 1 : Mathf.Max(.01f, 1 +
            (Owner.Synergies ? Owner.Synergies.SkillBonus(SynergyEffect.SkillSize, Data) : 0) +
            Owner.Stats.Bonus(StatKind.SkillArea) + (Has(AttackTag.Magic) ? Owner.Stats.Bonus(StatKind.MagicSkillArea) : 0)));
        bool Has(AttackTag tag) => System.Array.IndexOf(Data.tags.attackTags, tag) >= 0;
        public float ProjectileSpeed => Data.projectileSpeed *
            (1 + (Has(AttackTag.Ranged) ? Owner.Stats.Bonus(StatKind.ProjectileSpeed) : 0));
        internal readonly List<SkillEffect> running = new();
        public IReadOnlyList<SkillEffect> Running => running;
        // 시전자에게 걸린 지속 효과의 남은 시간. 재사용 대기시간과는 따로 흐른다.
        public float EffectRemaining => Data.execution == SkillExecution.OwnerState && running.Count > 0 ? running[0].Left : 0;

        internal SkillInstance(CommonSkillData data, SkillController owner, int slot)
        {
            Data = data;
            Owner = owner;
            Slot = slot;
            FinalCooldown = owner.Cooldown(data);
            Remaining = data.castImmediately ? 0 : FinalCooldown;
        }

        internal bool Advance(float dt)
        {
            float old = Remaining;
            float next = Owner.Cooldown(Data);
            bool changed = !Mathf.Approximately(next, FinalCooldown);
            // 진행률을 보존하거나, 진행 중인 주기를 그대로 끝낸다.
            if (changed && Owner.PreserveProgress)
            {
                Remaining *= next / FinalCooldown;
                FinalCooldown = next;
            }
            Remaining = Mathf.Max(0, Remaining - dt);
            return old != Remaining || (changed && Owner.PreserveProgress);
        }

        internal void Restart()
        {
            WaitingForTarget = false;
            FinalCooldown = Remaining = Owner.Cooldown(Data);
        }

        internal void StopEffects()
        {
            while (running.Count > 0) running[running.Count - 1].Finish();
        }

        // 끝난 이펙트를 다음 시전에 다시 쓴다. 장착을 해제하면 함께 정리한다.
        readonly Stack<SkillEffect> idle = new();
        internal SkillEffect TakeIdle()
        {
            while (idle.Count > 0)
                if (idle.Pop() is var effect && effect) return effect;
            return null;
        }
        internal void Return(SkillEffect effect) => idle.Push(effect);

        internal void Activate() => Active = true;

        // 보관 중에는 시너지나 능력치 변화를 재계산하지 않고 기존 남은 시간만 차감한다.
        internal void TickStored(float dt) => Remaining = Mathf.Max(0, Remaining - dt);

        internal void Deactivate()
        {
            Active = false;
            WaitingForTarget = false;
            StopEffects();
            while (TakeIdle() is { } effect) UnityEngine.Object.Destroy(effect.gameObject);
        }
    }
}
