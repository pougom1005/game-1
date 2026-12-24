using System.Collections.Generic;
using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    // 머리 위에 걸려 있는 상태이상을 한 줄로 보여준다. 머리 기준점의 자식이라 몬스터를 따라다니며,
    // 상태이상이 바뀐 순간에만 다시 그리므로 몬스터가 많아도 매 프레임 드는 비용이 없다.
    public sealed class StatusIconBar : MonoBehaviour
    {
        static readonly StatusEffectType[] order = (StatusEffectType[])System.Enum.GetValues(typeof(StatusEffectType));
        [SerializeField] StatusIcon iconPrefab;
        [SerializeField, Min(0)] float gap = .06f;
        readonly List<StatusIcon> icons = new();
        StatusEffectController effects;
        public int Count { get; private set; }
        public IReadOnlyList<StatusIcon> Icons => icons;

        void Start()
        {
            var health = GetComponentInParent<Health>();
            if (!health || !iconPrefab) return;
            effects = health.Effects;
            effects.Changed += Refresh;
            Refresh();
        }

        void OnDestroy()
        {
            if (effects) effects.Changed -= Refresh;
        }

        void Refresh()
        {
            Count = 0;
            float width = 0;
            foreach (var type in order)
            {
                var effect = effects.Get(type);
                if (effect == null || effect.Stacks == 0 || !effect.Data.icon) continue;
                if (Count == icons.Count) icons.Add(Instantiate(iconPrefab, transform));
                var icon = icons[Count++];
                icon.Show(effect);
                width += icon.Width + (Count > 1 ? gap : 0);
            }
            float left = -width / 2;
            for (int i = 0; i < icons.Count; i++)
            {
                if (i >= Count) { icons[i].Hide(); continue; }
                icons[i].Place(left);
                left += icons[i].Width + gap;
            }
        }
    }
}
