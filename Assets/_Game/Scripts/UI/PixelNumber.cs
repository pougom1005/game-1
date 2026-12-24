using UnityEngine;

namespace DarkFantasy
{
    // 도트 숫자 그림을 나란히 놓아 숫자를 그린다. 글자 칸은 처음 필요할 때만 만들고 다시 쓴다.
    public sealed class PixelNumber : MonoBehaviour
    {
        [Tooltip("0부터 9까지의 그림")]
        [SerializeField] Sprite[] digits;
        [Tooltip("숫자 앞에 붙는 그림. 비워 두면 붙이지 않는다")]
        [SerializeField] Sprite prefix;
        [SerializeField, Min(.01f)] float advance = .25f;
        [SerializeField] bool centered = true;
        [SerializeField] int sortingOrder = 60;
        [SerializeField] Material material;
        SpriteRenderer[] cells = System.Array.Empty<SpriteRenderer>();
        int used;
        Color color = Color.white;
        public float Width { get; private set; }
        public int Value { get; private set; }
        public Color Color
        {
            get => color;
            set
            {
                color = value;
                for (int i = 0; i < used; i++) cells[i].color = value;
            }
        }

        public void Show(int value)
        {
            Value = value = Mathf.Max(0, value);
            int count = prefix ? 2 : 1;
            for (int rest = value; rest >= 10; rest /= 10) count++;
            if (cells.Length < count)
            {
                int old = cells.Length;
                System.Array.Resize(ref cells, count);
                for (int i = old; i < count; i++)
                {
                    cells[i] = new GameObject("Digit").AddComponent<SpriteRenderer>();
                    cells[i].transform.SetParent(transform, false);
                    cells[i].sortingOrder = sortingOrder;
                    if (material) cells[i].sharedMaterial = material;
                }
            }
            used = count;
            Width = count * advance;
            float left = centered ? -Width / 2 : 0;
            for (int i = cells.Length - 1; i >= 0; i--)
            {
                cells[i].enabled = i < count;
                if (i >= count) continue;
                bool sign = prefix && i == 0;
                cells[i].sprite = sign ? prefix : digits[value % 10];
                if (!sign) value /= 10;
                cells[i].color = color;
                cells[i].transform.localPosition = new Vector3(left + (i + .5f) * advance, 0);
            }
        }
    }
}
