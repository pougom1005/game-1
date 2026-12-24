using UnityEngine;

namespace DarkFantasy
{
    // 상태이상 아이콘 하나와 옆에 붙는 중첩 수
    public sealed class StatusIcon : MonoBehaviour
    {
        [SerializeField] SpriteRenderer picture;
        [SerializeField] PixelNumber count;
        [SerializeField, Min(0)] float iconWidth = .4f;
        public StatusEffectInstance Shown { get; private set; }
        public float Width { get; private set; }

        internal void Show(StatusEffectInstance effect)
        {
            Shown = effect;
            picture.sprite = effect.Data.icon;
            picture.color = effect.Data.color;
            bool stacked = effect.Stacks > 1;
            count.gameObject.SetActive(stacked);
            Width = iconWidth;
            if (stacked)
            {
                count.Show(effect.Stacks);
                Width += count.Width * count.transform.localScale.x;
            }
            gameObject.SetActive(true);
        }

        internal void Hide()
        {
            Shown = null;
            gameObject.SetActive(false);
        }

        // 아이콘 왼쪽 끝이 left에 오도록 놓는다.
        internal void Place(float left)
        {
            transform.localPosition = new Vector3(left, 0);
            picture.transform.localPosition = new Vector3(iconWidth / 2, 0);
            count.transform.localPosition = new Vector3(iconWidth, 0);
        }
    }
}
