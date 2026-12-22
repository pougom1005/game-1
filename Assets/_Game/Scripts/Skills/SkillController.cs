using System;
using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    [RequireComponent(typeof(CharacterStats), typeof(PlayerAim), typeof(PlayerDodge))]
    public sealed class SkillController : MonoBehaviour
    {
        [SerializeField] CommonSkillData[] initialSkills = Array.Empty<CommonSkillData>();
        [SerializeField] LayerMask targets, walls;
        [SerializeField, Range(0,1)] float reductionCap = 1f;
        [SerializeField, Min(.01f)] float minimumCooldown = .1f;
        [SerializeField] bool preserveProgress = true;
        PlayerDodge dodge;
        PlayerAim aim;
        WeaponController weapon;
        readonly System.Collections.Generic.List<SkillInstance> activeSkills = new(EquipmentRules.SharedSlotCount);
        public CharacterStats Stats { get; private set; }
        public SynergyController Synergies { get; private set; }
        public bool PreserveProgress => preserveProgress;
        public SharedSlots Slots { get; } = new SharedSlots();
        public SkillTargetingSystem Targeting { get; private set; }
        public event Action<SkillInstance> Cast;
        public event Action<SkillInstance> CooldownChanged;
        public event Action SlotsChanged
        {
            add => Slots.Changed += value;
            remove => Slots.Changed -= value;
        }

        // 태그를 제공하는 장비만 열거한다. 무기 고유 능력은 별도로 세지 않는다.
        public System.Collections.Generic.IEnumerable<ItemData> TagSources()
        {
            if (weapon && weapon.Equipped) yield return weapon.Equipped;
            foreach (var entry in Slots.Items()) yield return entry.Item;
        }

        void Awake()
        {
            Stats = GetComponent<CharacterStats>();
            Synergies = GetComponent<SynergyController>();
            dodge = GetComponent<PlayerDodge>();
            aim = GetComponent<PlayerAim>();
            weapon = GetComponent<WeaponController>();
            Targeting = new SkillTargetingSystem(targets, walls);
            Slots.EquipmentChanged += TrackSkill;
        }

        // 슬롯 자체는 단일 원본으로 유지하고 틱이 필요한 인스턴스만 캐시한다.
        void TrackSkill(SharedSlots.Entry entry, bool added)
        {
            if (entry.Skill == null) return;
            if (added) activeSkills.Add(entry.Skill);
            else activeSkills.Remove(entry.Skill);
        }

        void OnDestroy() => Slots.EquipmentChanged -= TrackSkill;

        void OnEnable() => Stats.Health.Died += StopEffects;
        void OnDisable()
        {
            Stats.Health.Died -= StopEffects;
            StopEffects();
        }

        void Start() => ResetLoadout();
        public void ResetLoadout()
        {
            // 유물은 유지하고 공용 스킬만 초기화한다.
            for (int i = 0; i < Slots.Capacity; i++)
                if (Slots[i]?.Skill != null) Unequip(i);
            foreach (var skill in initialSkills) Equip(skill);
        }

        public int Equip(ItemData item)
        {
            if (!Stats || Stats.Health.IsDead || !item) return -1;
            if (item is RelicData && !TryGetComponent<RelicController>(out _))
                gameObject.AddComponent<RelicController>();
            return Slots.Equip(item, this);
        }

        // 획득 조건과 기존 아이템 처리 정책은 교체를 요청한 쪽에서 결정한다.
        public bool TryReplace(int slot, SharedItemData item, out SharedItemData previous)
        {
            previous = null;
            if (!Stats || Stats.Health.IsDead || !Slots.CanReplace(slot, item)) return false;
            if (item is RelicData && !TryGetComponent<RelicController>(out _))
                gameObject.AddComponent<RelicController>();
            return Slots.Replace(slot, item, this, out previous);
        }

        public bool Unequip(int slot) => Slots.Remove(slot);

        public void ResetRun()
        {
            for (int i = 0; i < Slots.Capacity; i++) Slots.Remove(i);
        }

        void StopEffects()
        {
            foreach (var skill in activeSkills) skill.StopEffects();
        }

        public float Cooldown(CommonSkillData data)
        {
            float reduction = Mathf.Clamp(Stats.Final.cooldownReduction + Stats.SkillCooldownBonus, 0, reductionCap);
            return Mathf.Max(Mathf.Max(.01f, minimumCooldown), data.cooldownSeconds * (1f - reduction));
        }

        public bool CanCast(CommonSkillData data) => isActiveAndEnabled && Time.timeScale > 0 &&
            !Stats.Health.IsDead && !Stats.Health.Effects.Frozen && (data.allowDuringDodge || !dodge.IsDodging);

        internal DamageInfo Damage(CommonSkillData data, Health target, float multiplier = 1)
        {
            var stats = Stats.Final;
            float power = stats.TotalAttack(weapon && weapon.Equipped ? weapon.Equipped.attackPower : 0);
            return new DamageInfo(gameObject, target, Faction.Player, data.tags,
                data.baseDamage + data.attackCoefficient * power, multiplier, stats.criticalChance, stats.criticalMultiplier,
                item: data, attackPortion: data.attackCoefficient * power);
        }

        void Update()
        {
            if (Time.timeScale <= 0 || Stats.Health.IsDead) return;
            Targeting.BeginFrame();
            for (int i = activeSkills.Count - 1; i >= 0; i--)
            {
                if (i >= activeSkills.Count) continue;
                var skill = activeSkills[i];
                if (skill.Advance(Time.deltaTime)) CooldownChanged?.Invoke(skill);
                if (!skill.Ready) continue;
                if (!Targeting.TrySelect(skill, aim.Direction, out var cast))
                {
                    skill.WaitingForTarget = true;
                    if (skill.Data.noTargetPolicy == NoTargetPolicy.WaitReady) continue;
                }
                else
                {
                    if (!SkillExecutor.Execute(skill, cast)) continue;
                    Cast?.Invoke(skill);
                }
                if (!skill.Active) continue;
                skill.Restart();
                CooldownChanged?.Invoke(skill);
            }
        }
    }
}
