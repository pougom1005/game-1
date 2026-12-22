using UnityEngine;

namespace Labyrinth.Combat
{
    public enum Weapon { Sword, Dagger, Bow }
    public enum Technique { BattleFervor, WindStep, Volley }

    [CreateAssetMenu(menuName="Labyrinth/Hero")]
    public sealed class HeroDefinition : ScriptableObject
    {
        public string displayName;
        public Weapon weapon;
        public string weaponName;
        public string passive;
        public int healthBonus;
        public float movementBonus;
        [Min(.1f)] public float attackRate=1;
        public Technique technique;
        public string skillName;
        [Min(0)] public float duration;
        [Min(.01f)] public float cooldown;
        [Min(0)] public float bonus;

        public string Details => technique switch
        {
            Technique.BattleFervor => $"{duration}초간 공격 속도 +{bonus:P0}",
            Technique.WindStep => $"{duration}초간 이동 속도 +{bonus:P0}",
            _ => "전방에 화살 7발 발사"
        };

        public Strike GetStrike(CombatTuning combat,int combo)
        {
            var swing=combat.Swing(combo);
            if(weapon==Weapon.Dagger)
            {
                swing.reach*=.78f;
                swing.arc*=.8f;
                swing.damage=Mathf.Max(1,swing.damage-1);
                swing.knockback*=.55f;
            }
            return swing;
        }
    }

    public sealed class HeroSkill
    {
        public float Remaining { get; private set; }
        public float Cooldown { get; private set; }
        public bool Active => Remaining>0;
        public void Reset() { Remaining=Cooldown=0; }

        public void Advance(float dt)
        {
            Remaining=Mathf.Max(0,Remaining-dt);
            Cooldown=Mathf.Max(0,Cooldown-dt);
        }

        public bool Activate(HeroDefinition hero)
        {
            if(Cooldown>0 || Active) return false;
            Remaining=hero.duration;
            Cooldown=hero.cooldown;
            return true;
        }
    }
}
