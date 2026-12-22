using UnityEngine;

namespace DarkFantasy.Data
{
    // 무기, 공용 스킬, 유물에만 태그를 부여한다.
    public abstract class ItemData : ScriptableObject
    {
        public string displayName;
        public TagSet tags = new TagSet();
    }
}
