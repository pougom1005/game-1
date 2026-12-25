using UnityEngine;

namespace DarkFantasy.Data
{
    [System.Serializable] public sealed class DashSettings
    {
        [Min(1)] public int charges=1;
        [Min(.01f)] public float duration=.2f, distance=3;
        [Min(0)] public float cooldown=3, immunity=.2f;
    }

    [CreateAssetMenu(menuName = "Dark Fantasy/Class", fileName = "ClassData")]
    public sealed class ClassData : ScriptableObject
    {
        public string id;
        public string displayName;
        [TextArea] public string description;
        public Sprite icon;
        [Tooltip("이동과 공격 그림. 비워 두면 한 장의 그림으로 움직인다.")] public HeroMotionData motion;
        public StatValues baseStats;
        public float attackGrowth, defenseGrowth, healthGrowth;
        [Min(0)] public int unlockPrice=2000;
        public SkinData[] skins=System.Array.Empty<SkinData>();
        public DashSettings dash=new();

        public StatValues AtLevel(int level)
        {
            int steps=Mathf.Clamp(level,1,GrowthData.MaxLevel)-1;
            var value=baseStats;
            value.attackPower+=attackGrowth*steps;
            value.defense+=defenseGrowth*steps;
            value.maxHealth+=healthGrowth*steps;
            return value;
        }
        public ScriptableObject[] passives = System.Array.Empty<ScriptableObject>();

        // 입장 전에 선택할 수 있는 직업 전용 무기 목록이다.
        public WeaponData[] exclusiveWeapons = System.Array.Empty<WeaponData>();

        // 직업 자체의 태그가 아니라 공용 스킬 등장 후보에서 제외할 조건이다.
        public TagSet excludedSkillTags = new TagSet();
    }
}
