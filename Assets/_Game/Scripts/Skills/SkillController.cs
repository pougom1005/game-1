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
        [Tooltip("켜면 보관 중에도 남은 쿨타임이 감소합니다.")]
        public bool advanceStoredCooldowns;
        [Tooltip("같은 스킬을 여러 개 장착했을 때 하나가 발동한 뒤 다음 것이 발동하기까지의 간격(초). 0이면 동시에 발동한다."), Min(0)]
        public float repeatDelay = .1f;
        // 스킬 종류마다 다음 것이 발동할 수 있는 시각
        readonly System.Collections.Generic.Dictionary<string,float> nextCast = new();
        PlayerAim aim;
        WeaponController weapon;
        PetController pet;
        // 씬과 프리팹을 고치지 않고 처음 쓸 때 붙인다.
        public PetController Pet => pet ? pet : pet = TryGetComponent(out PetController own) ? own : gameObject.AddComponent<PetController>();
        public SkillInstance WeaponSkill {get;private set;}
        public event Action<SkillInstance> WeaponSkillUsed;
        public bool InTown => weapon && weapon.InTown;
        // 무기마다 재사용 대기시간을 따로 보관한다. 무기를 바꿨다가 되돌려도 대기시간이 초기화되지 않는다.
        readonly System.Collections.Generic.Dictionary<CommonSkillData,SkillInstance> weaponSkills=new();
        bool started;
        public bool WeaponSkillReady => WeaponSkill!=null && WeaponSkill.Ready;

        // 장착 무기의 고유 스킬로 바꾼다. 공용 슬롯과 자동 시전 목록은 건드리지 않는다.
        void BindWeaponSkill()
        {
            if(!started) return;
            var ability=weapon && weapon.Equipped ? weapon.Equipped.uniqueAbility : null;
            if(ability && (!ability.isCooldownDefined || ability.cooldownSeconds<=0)) ability=null;
            if(WeaponSkill?.Data==ability) return;
            WeaponSkill?.Deactivate();
            WeaponSkill=null;
            if(!ability) return;
            if(!weaponSkills.TryGetValue(ability,out var skill)) weaponSkills.Add(ability,skill=new SkillInstance(ability,this,-1));
            skill.Activate();
            WeaponSkill=skill;
        }

        // 실행기만 공유하고 자동 시전 목록과 장비 태그에는 등록하지 않는다. 대상이 없어도 조준 방향으로 발동한다.
        internal bool UseWeaponSkill(Vector2 direction)
        {
            var skill=WeaponSkill;
            if(!WeaponSkillReady) return false;
            Targeting.BeginFrame();
            if(!Targeting.TrySelect(skill,direction,out var cast)) cast=Targeting.Untargeted(skill,direction);
            if(!SkillExecutor.Execute(skill,cast)) return false;
            skill.Restart();
            WeaponSkillUsed?.Invoke(skill);
            return true;
        }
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

        // 태그를 제공하는 장비만 열거한다. 펫도 포함하며 무기 고유 능력은 별도로 세지 않는다.
        public System.Collections.Generic.IEnumerable<ItemData> TagSources()
        {
            if (weapon && weapon.Equipped) yield return weapon.Equipped;
            foreach (var entry in Slots.Equipped()) yield return entry.Item;
            if (Pet.Equipped) yield return Pet.Equipped;
        }

        void Awake()
        {
            Stats = GetComponent<CharacterStats>();
            Synergies = GetComponent<SynergyController>();
            aim = GetComponent<PlayerAim>();
            weapon = GetComponent<WeaponController>();
            Targeting = new SkillTargetingSystem(targets, walls);
            Slots.EquipmentChanged += TrackSkill;
            if(weapon) weapon.EquipmentChanged += BindWeaponSkill;
        }

        // 슬롯 자체는 단일 원본으로 유지하고 틱이 필요한 인스턴스만 캐시한다.
        void TrackSkill(SharedSlots.Entry entry, bool added)
        {
            if (entry.Skill == null) return;
            if (added) activeSkills.Add(entry.Skill);
            else activeSkills.Remove(entry.Skill);
        }

        void OnDestroy()
        {
            Slots.EquipmentChanged -= TrackSkill;
            if(weapon) weapon.EquipmentChanged -= BindWeaponSkill;
        }

        void OnEnable() => Stats.Health.Died += StopEffects;
        void OnDisable()
        {
            Stats.Health.Died -= StopEffects;
            StopEffects();
        }

        void Start()
        {
            started=true;
            // 마을에서는 무기 고유 스킬만 준비한다. 공용 스킬은 미궁에 들어갈 때 장착한다.
            if(!InTown) ResetLoadout();
            BindWeaponSkill();
        }
        public void ResetLoadout()
        {
            // 유물은 유지하고 공용 스킬만 초기화한다.
            for (int i = 0; i < Slots.Capacity; i++)
                if (Slots[i]?.Skill != null) Unequip(i);
            foreach (var skill in initialSkills) Equip(skill);
        }

        public int Equip(ItemData item, ItemSource source=ItemSource.General)
        {
            int index = Slots.FirstEmpty(false);
            return AcquireAt(index >= 0 ? index : Slots.FirstEmpty(true),item,source);
        }

        public bool CanAcquire(ItemData item, ItemSource source) =>
            Stats && !Stats.Health.IsDead && Slots.CanOffer(item,source) &&
            (item is not CommonSkillData skill || SkillPool.Allowed(skill,Stats.Class ? Stats.Class.excludedSkillTags : null));

        public int AcquireAt(int index,ItemData item,ItemSource source)
        {
            if (!CanAcquire(item,source) || index<0 || index>=Slots.Capacity || Slots[index]!=null) return -1;
            if (item is RelicData && !TryGetComponent<RelicController>(out _))
                gameObject.AddComponent<RelicController>();
            int placed=Slots.Equip(item,this,index,source);
            if(placed>=0) Campaign.Acquired(item,source);
            return placed;
        }

        // 저장된 아이템을 원래 칸에 되돌린다. 새로 얻은 것이 아니므로 도감과 과제에는 세지 않는다.
        internal bool Restore(int index,SharedItemData item)
        {
            if (index<0 || index>=Slots.Capacity || Slots[index]!=null) return false;
            if (item is RelicData && !TryGetComponent<RelicController>(out _))
                gameObject.AddComponent<RelicController>();
            return Slots.Equip(item,this,index,item is RelicData?ItemSource.Event:ItemSource.General)>=0;
        }

        // 획득 조건과 기존 아이템 처리 정책은 교체를 요청한 쪽에서 결정한다.
        public bool TryReplace(int slot, SharedItemData item, out SharedItemData previous, ItemSource source=ItemSource.General)
        {
            previous = null;
            if (!CanAcquire(item,source) || !Slots.CanReplace(slot,item,source)) return false;
            if (item is RelicData && !TryGetComponent<RelicController>(out _))
                gameObject.AddComponent<RelicController>();
            if(!Slots.Replace(slot,item,this,out previous,source)) return false;
            Campaign.Acquired(item,source);
            return true;
        }

        public bool Unequip(int slot) => Slots.Remove(slot);

        public void ResetRun()
        {
            for (int i = 0; i < Slots.Capacity; i++) Slots.Remove(i);
        }

        void StopEffects()
        {
            WeaponSkill?.StopEffects();
            foreach (var skill in activeSkills) skill.StopEffects();
        }

        public float Cooldown(CommonSkillData data)
        {
            float reduction = Mathf.Clamp(Stats.Final.cooldownReduction + Stats.SkillCooldownBonus, 0, reductionCap);
            return Mathf.Max(Mathf.Max(.01f, minimumCooldown), data.cooldownSeconds * (1f - reduction));
        }

        public bool CanCast(CommonSkillData data) => isActiveAndEnabled && !Campaign.Loading && Time.timeScale > 0 &&
            !Stats.Health.IsDead && !Stats.Health.Effects.Frozen;

        internal DamageInfo Damage(CommonSkillData data, Health target, float multiplier = 1, float? baseDamage = null)
        {
            var stats = Stats.Final;
            float power = stats.TotalAttack(weapon && weapon.Equipped ? weapon.Equipped.attackPower : 0);
            return new DamageInfo(gameObject, target, Faction.Player, data.tags,
                (baseDamage ?? data.baseDamage) + data.attackCoefficient * power, multiplier, stats.criticalChance, stats.criticalMultiplier,
                item: data, attackPortion: data.attackCoefficient * power);
        }

        void Update()
        {
            if (Time.timeScale <= 0 || Stats.Health.IsDead) return;
            foreach (var skill in weaponSkills.Values) skill.Advance(Time.deltaTime);
            // 마을에서는 자동 시전을 하지 않는다.
            if (InTown) return;
            if (advanceStoredCooldowns)
                for (int i=SharedSlots.EquippedCapacity;i<Slots.Capacity;i++)
                {
                    var stored = Slots[i]?.Skill;
                    if (stored == null || stored.Remaining <= 0) continue;
                    stored.TickStored(Time.deltaTime);
                    CooldownChanged?.Invoke(stored);
                }
            Targeting.BeginFrame();
            for (int i = activeSkills.Count - 1; i >= 0; i--)
            {
                if (i >= activeSkills.Count) continue;
                var skill = activeSkills[i];
                if (skill.Advance(Time.deltaTime)) CooldownChanged?.Invoke(skill);
                if (!skill.Ready) continue;
                // 같은 스킬은 한꺼번에 나가지 않고 차례로 발동한다. 쿨타임은 각자 발동한 순간부터 센다.
                if (nextCast.TryGetValue(skill.Data.id, out float next) && Time.time < next - .0001f) continue;
                if (!Targeting.TrySelect(skill, aim.Direction, out var cast))
                {
                    skill.WaitingForTarget = true;
                    if (skill.Data.noTargetPolicy == NoTargetPolicy.WaitReady) continue;
                    skill.Restart();
                }
                else
                {
                    if (!SkillExecutor.Execute(skill, cast)) continue;
                    // 발동 이벤트에서 보관으로 옮겨도 이미 시작한 주기는 유지한다.
                    skill.Restart();
                    nextCast[skill.Data.id] = Time.time + repeatDelay;
                    Cast?.Invoke(skill);
                }
                if (!skill.Active) continue;
                CooldownChanged?.Invoke(skill);
            }
        }
    }
}
