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
        public float Size => Active && Owner.Synergies ?
            Mathf.Max(.01f, 1 + Owner.Synergies.SkillBonus(SynergyEffect.SkillSize, Data)) : 1;
        internal readonly List<SkillEffect> running = new();
        public IReadOnlyList<SkillEffect> Running => running;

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

        internal void Activate() => Active = true;

        // 보관 중에는 시너지나 능력치 변화를 재계산하지 않고 기존 남은 시간만 차감한다.
        internal void TickStored(float dt) => Remaining = Mathf.Max(0, Remaining - dt);

        internal void Deactivate()
        {
            Active = false;
            WaitingForTarget = false;
            StopEffects();
        }
    }
}
