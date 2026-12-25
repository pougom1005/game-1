using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy.Data
{
    [System.Serializable]
    public struct StatValues
    {
        public float maxHealth, attackPower, defense, moveSpeed;
        // 공격 속도는 무기의 초당 공격 횟수에 곱하는 배율이다.
        public float attackSpeed, criticalChance, criticalMultiplier, cooldownReduction;
        [System.NonSerialized] public float weaponAttackBonus;
        public float TotalAttack(float weaponPower) => attackPower + weaponPower * (1 + weaponAttackBonus);
    }
}

namespace DarkFantasy
{
    [DefaultExecutionOrder(-50), RequireComponent(typeof(Health))]
    public sealed class CharacterStats : MonoBehaviour
    {
        [SerializeField] bool keepHealthRatio;
        public float SkillCooldownBonus { get; private set; }
        readonly System.Collections.Generic.HashSet<StatModifier> modifiers = new();
        public System.Collections.Generic.IReadOnlyCollection<StatModifier> Modifiers => modifiers;

        internal void SetModifier(StatModifier modifier, bool apply)
        {
            float maximum = Health.Maximum, current = Health.Current;
            if (!(apply ? modifiers.Add(modifier) : modifiers.Remove(modifier))) return;
            RefreshStats();
            if (!modifier.RaisesHealth || keepHealthRatio) return;
            // 최대 체력 유물은 늘어난 만큼 현재 체력도 올린다. 해제하면 SetMaximum이 최대 체력까지만 깎는다.
            float change = Mathf.Abs(Health.Maximum - maximum);
            if (!apply) modifier.HealthCredit = Mathf.Max(0, change - (current - Health.Current));
            else
            {
                Health.Heal(change - modifier.HealthCredit);
                modifier.HealthCredit = 0;
            }
        }
        [SerializeField] ClassData characterClass;
        public ClassData Class { get; private set; }
        public StatValues Base { get; private set; }
        public StatValues Final { get; private set; }
        public Health Health { get; private set; }
        public float CurrentHealth => Health.Current;
        StatValues equipment, unarmed;
        float testCooldownBonus;
        WeaponData gear;

        // 배율은 장착 중인 무기 하나에서만 온다. 무기를 바꾸면 이전 배율은 남지 않는다.
        internal void SetWeapon(WeaponData weapon)
        {
            gear = weapon;
            RefreshStats();
        }

        // 성장, 유물, 시너지, 축복을 모두 합산한 뒤 무기 배율을 마지막에 곱한다.
        static StatValues Arm(StatValues v, WeaponData weapon)
        {
            if (!weapon) return v;
            v.attackPower *= weapon.attackScale;
            v.weaponAttackBonus = (1 + v.weaponAttackBonus) * weapon.attackScale - 1;
            v.attackSpeed *= weapon.attackSpeedScale;
            v.defense *= weapon.defenseScale;
            return v;
        }

        // 무기 선택 화면용. 지금 상태에서 해당 무기를 들었을 때의 능력치.
        public StatValues With(WeaponData weapon) => Arm(unarmed, weapon);

        // 디버그 조절 시 장비나 축복에서 받은 보너스를 덮어쓰지 않는다.
        public void SetTestCooldownBonus(float value)
        {
            testCooldownBonus = Mathf.Clamp01(value);
            RefreshStats();
        }

        SpriteRenderer visual;
        Sprite original;
        GameObject skinEffect;
        SkinData worn;
        void Dress()
        {
            if(!visual) return;
            var id=Campaign.Record.Hero(Class.id).skin;
            var skin=System.Array.Find(Class.skins,x=>x && x.job==Class && x.id==id && Campaign.Record.skins.Contains(id));
            if (skin==worn) return;
            if (skinEffect) Destroy(skinEffect);
            worn=skin;
            if(TryGetComponent<CombatFeedback>(out var feedback))
            {
                feedback.BaseTint=skin && !skin.motion && skin.id.StartsWith("preview_") && ColorUtility.TryParseHtmlString(skin.ColorHex,out var tint)?tint:Color.white;
                visual.color=feedback.BaseTint;
            }
            visual.sprite=skin && skin.sprite?skin.sprite:original;
            Animate();
            if(skin && skin.effect) skinEffect=Instantiate(skin.effect,visual.transform);
            if(visual.TryGetComponent<Animator>(out var animator)) animator.runtimeAnimatorController=skin?skin.animationController:null;
        }
        // 지금 입은 그림에 맞는 모션을 고른다. 다른 그림의 스킨에 직업 기본 그림이 섞여 나오지 않게 한다.
        void Animate()
        {
            if(!visual) return;
            var data=worn && worn.animationController?null:worn && worn.motion?worn.motion:Class.motion && Class.motion.idle==visual.sprite?Class.motion:null;
            if(!TryGetComponent<HeroMotion>(out var motion))
            {
                if(!data) return;
                motion=gameObject.AddComponent<HeroMotion>();
            }
            motion.Wear(visual,data);
        }
        void Awake()
        {
            visual=transform.Find("Visual")?.GetComponent<SpriteRenderer>();
            if(visual) original=visual.sprite;
            Health = GetComponent<Health>();
            Health.Team = Faction.Player;
            Class = Campaign.AppliesTo(gameObject) ? Campaign.Job : characterClass;
            if (!Class)
            {
                Debug.LogError("직업 데이터가 필요합니다.", this);
                enabled = false;
                return;
            }
            Base = Class.baseStats;
            if (Campaign.AppliesTo(gameObject)) ApplyProgress();
            else ApplyBonuses(default);
            Animate();
            Health.RestoreFull();
        }

        internal float BasicBonus {get;private set;}
        internal float MeleeBonus {get;private set;}
        internal float OutgoingBonus {get;private set;}

        // 태그, 상태이상, 스킬 조건이 붙는 보정의 합. 같은 종류끼리는 더하고, 출처가 해제되면 바로 빠진다.
        readonly float[] conditional=new float[System.Enum.GetValues(typeof(StatKind)).Length];
        public float Bonus(StatKind stat)=>conditional[(int)stat];

        // 공격 한 번의 태그에 맞는 피해 보정. 상태이상 피해는 그 상태이상의 속성으로만 판단한다.
        internal float DamageBonus(TagSet tags,StatusEffectData status,ItemData item)
        {
            int mask=status?1<<TagCounter.Key(status.element):TagCounter.Mask(tags);
            float When(bool match,StatKind stat)=>match?conditional[(int)stat]:0;
            bool Has(int key)=>(mask&(1<<key))!=0;
            return When(Has(TagCounter.Key(AttackTag.Physical)),StatKind.PhysicalDamage)+
                When(item is CommonSkillData && Has(TagCounter.Key(AttackTag.Magic)),StatKind.MagicSkillDamage)+
                When(Has(TagCounter.Key(AttackTag.Ranged)),StatKind.RangedDamage)+
                When(Has(TagCounter.Key(ElementTag.Fire)),StatKind.FireDamage)+
                When(Has(TagCounter.Key(ElementTag.Light)),StatKind.LightDamage)+
                When(Has(TagCounter.Key(ElementTag.Darkness)),StatKind.DarknessDamage)+
                When(mask>>(TagCounter.Key(ElementTag.NonElemental)+1)!=0,StatKind.ElementalDamage);
        }

        internal void ApplyProgress()
        {
            Class = Campaign.Job;
            Base = Class.baseStats;
            var profile = Campaign.Record;
            var rules = Campaign.Rules;
            // 영구 출처만 교체하여 유물과 일시 효과를 보존한다.
            modifiers.RemoveWhere(m=>m.ProgressionSource!=null);
            Base = Class.AtLevel(profile.level);
            Dress();
            foreach (var passive in rules.For(Class).passives)
            {
                int rank = profile.Rank(Class.id,passive.id);
                if (rank>0 && rank<=passive.ranks.Length)
                    modifiers.Add(new StatModifier(Class.id+"/"+passive.id,passive.stat,passive.ranks[rank-1].totalBonus,passive.mode));
            }
            RefreshStats();
        }

        // 매번 원본에 합산 보너스를 더해 중첩 적용에 의한 오차를 막는다.
        public void ApplyBonuses(StatValues bonus)
        {
            equipment = bonus;
            RefreshStats();
        }

        internal void RefreshStats()
        {
            var bonus = equipment;
            var values = new StatValues
            {
                maxHealth = Mathf.Max(1, Base.maxHealth + bonus.maxHealth),
                attackPower = Mathf.Max(0, Base.attackPower + bonus.attackPower),
                defense = Base.defense + bonus.defense,
                moveSpeed = Mathf.Max(0, Base.moveSpeed + bonus.moveSpeed),
                attackSpeed = Mathf.Max(0, Base.attackSpeed + bonus.attackSpeed),
                criticalChance = Mathf.Clamp01(Base.criticalChance + bonus.criticalChance),
                criticalMultiplier = Mathf.Max(0, Base.criticalMultiplier + bonus.criticalMultiplier),
                cooldownReduction = Mathf.Clamp01(Base.cooldownReduction + bonus.cooldownReduction + testCooldownBonus)
            };
            // 같은 능력치의 고정치를 더한 후 비율 합계를 적용한다.
            float Modified(StatKind stat, float value, bool weaponOnly = false)
            {
                float flat = 0, rate = 0;
                foreach (var mod in modifiers)
                {
                    if (mod.Stat != stat) continue;
                    if (mod.Mode == ModifierMode.Percent) rate += mod.Amount;
                    else if (!weaponOnly) flat += mod.Amount;
                }
                return (value + flat) * Mathf.Max(0, 1 + rate);
            }
            values.maxHealth = Mathf.Max(1, Modified(StatKind.MaxHealth, values.maxHealth));
            values.attackPower = Mathf.Max(0, Modified(StatKind.Attack, values.attackPower));
            values.weaponAttackBonus = Modified(StatKind.Attack, 1, true) - 1;
            values.defense = Modified(StatKind.Defense, values.defense);
            values.moveSpeed = Mathf.Max(0, Modified(StatKind.MoveSpeed, values.moveSpeed));
            values.attackSpeed = Mathf.Max(0, Modified(StatKind.AttackSpeed, values.attackSpeed));
            values.criticalChance = Mathf.Clamp01(Modified(StatKind.CritChance, values.criticalChance));
            values.criticalMultiplier = Mathf.Max(0, Modified(StatKind.CritMultiplier, values.criticalMultiplier));
            values.cooldownReduction = Mathf.Clamp01(Modified(StatKind.CooldownReduction, values.cooldownReduction));
            SkillCooldownBonus = Modified(StatKind.SkillCooldownReduction, 0);
            BasicBonus=Modified(StatKind.BasicDamage,1)-1;
            MeleeBonus=Modified(StatKind.MeleeDamage,1)-1;
            OutgoingBonus=Modified(StatKind.OutgoingDamage,1)-1;
            System.Array.Clear(conditional,0,conditional.Length);
            foreach (var mod in modifiers)
                if (mod.Stat>=StatKind.PhysicalDamage) conditional[(int)mod.Stat]+=mod.Amount;
            Health.StatTakenIncrease=Bonus(StatKind.DamageTaken);
            var buff = Health.Effects.Get(StatusEffectType.Blessing);
            if (buff != null)
            {
                float amount = buff.Data.amount * buff.Stacks;
                float Boost(float value) => buff.Data.percentage ? value * (1 + amount) : value + amount;
                switch (buff.Data.buffStat)
                {
                    case BuffStat.Attack:
                        values.attackPower = Boost(values.attackPower);
                        if (buff.Data.percentage) values.weaponAttackBonus = (1+values.weaponAttackBonus)*(1+amount)-1;
                        break;
                    case BuffStat.Defense: values.defense = Boost(values.defense); break;
                    case BuffStat.MoveSpeed: values.moveSpeed = Boost(values.moveSpeed); break;
                    case BuffStat.AttackSpeed: values.attackSpeed = Boost(values.attackSpeed); break;
                    case BuffStat.CriticalChance: values.criticalChance = Mathf.Clamp01(Boost(values.criticalChance)); break;
                    case BuffStat.CriticalMultiplier: values.criticalMultiplier = Boost(values.criticalMultiplier); break;
                    case BuffStat.CooldownReduction: values.cooldownReduction = Mathf.Clamp01(Boost(values.cooldownReduction)); break;
                }
            }
            unarmed = values;
            Final = Arm(values, gear);
            if (Health.Maximum != Final.maxHealth) Health.SetMaximum(Final.maxHealth, keepHealthRatio);
            Health.Defense = Final.defense;
        }
    }
}
