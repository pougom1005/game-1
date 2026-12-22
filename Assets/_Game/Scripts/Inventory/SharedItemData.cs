using UnityEngine;

namespace DarkFantasy.Data
{
    public enum SharedItemType { CommonSkill, Relic }

    // 기존 필드 이름을 유지하여 스킬 에셋의 직렬화된 값과 참조를 보존한다.
    public abstract class SharedItemData : ItemData
    {
        public string id;
        [TextArea] public string description;
        public Sprite icon;
        public abstract SharedItemType ItemType { get; }
    }
}
