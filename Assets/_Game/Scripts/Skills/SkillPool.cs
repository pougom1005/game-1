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
        public IReadOnlyList<CommonSkillData> Registered => skills;

        public static bool Allowed(CommonSkillData skill, TagSet excluded)
        {
            if (!skill) return false;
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

        public CommonSkillData Pick(ClassData job)
        {
            var valid = Candidates(job);
            return valid.Count == 0 ? null : valid[UnityEngine.Random.Range(0, valid.Count)];
        }
    }
}
