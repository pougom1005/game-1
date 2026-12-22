using System;
using System.Collections.Generic;
using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    [CreateAssetMenu(menuName = "Dark Fantasy/Skill Pool")]
    public sealed class SkillPool : ScriptableObject
    {
        [SerializeField] CommonSkillData[] skills = Array.Empty<CommonSkillData>();
        [SerializeField, Range(.01f,1f)] float ownedWeightMultiplier = .9f;
        public IReadOnlyList<CommonSkillData> Registered => skills;

        public static bool Allowed(CommonSkillData skill, TagSet excluded)
        {
            if (!skill || string.IsNullOrWhiteSpace(skill.id) || skill.tags == null || !skill.isCooldownDefined) return false;
            if (excluded == null) return true;
            foreach (var tag in skill.tags.attackTags)
                if (Array.IndexOf(excluded.attackTags, tag) >= 0) return false;
            foreach (var tag in skill.tags.elementTags)
                if (Array.IndexOf(excluded.elementTags, tag) >= 0) return false;
            return true;
        }

        public List<CommonSkillData> Candidates(ClassData job)
        {
            var result = new List<CommonSkillData>();
            foreach (var skill in skills)
                if (Allowed(skill, job ? job.excludedSkillTags : null)) result.Add(skill);
            return result;
        }

        // 같은 스킬이 여러 슬롯에 있어도 보유 배율은 한 번만 적용한다.
        public float Weight(CommonSkillData skill, SharedSlots slots)
        {
            if (slots == null || !slots.CanOffer(skill)) return 0;
            return slots.Contains(SharedItemType.CommonSkill,skill.id) ? ownedWeightMultiplier : 1f;
        }

        public CommonSkillData Pick(ClassData job, SharedSlots slots)
        {
            if (slots == null) return null;
            var valid = Candidates(job);
            float total = 0;
            foreach (var data in valid) total += Weight(data, slots);
            if (total <= 0) return null;
            float roll = UnityEngine.Random.value * total;
            foreach (var data in valid)
            {
                roll -= Weight(data, slots);
                if (roll < 0) return data;
            }
            return valid[valid.Count-1];
        }
    }
}
