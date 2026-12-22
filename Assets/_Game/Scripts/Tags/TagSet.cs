using System;

namespace DarkFantasy.Data
{
    // 새 분류가 확정되면 이곳에 해당 태그 배열을 추가한다.
    [Serializable]
    public sealed class TagSet
    {
        public AttackTag[] attackTags = Array.Empty<AttackTag>();
        public ElementTag[] elementTags = Array.Empty<ElementTag>();
    }
}
