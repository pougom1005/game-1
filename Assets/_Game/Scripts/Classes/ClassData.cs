using UnityEngine;

namespace DarkFantasy.Data
{
    [CreateAssetMenu(menuName = "Dark Fantasy/Class", fileName = "ClassData")]
    public sealed class ClassData : ScriptableObject
    {
        public string id;
        public string displayName;
        [TextArea] public string description;
        public Sprite icon;
        public StatValues baseStats;
        public ScriptableObject[] passives = System.Array.Empty<ScriptableObject>();

        // 입장 전에 선택할 수 있는 직업 전용 무기 목록이다.
        public WeaponData[] exclusiveWeapons = System.Array.Empty<WeaponData>();

        // 직업 자체의 태그가 아니라 공용 스킬 등장 후보에서 제외할 조건이다.
        public TagSet excludedSkillTags = new TagSet();
    }
}
