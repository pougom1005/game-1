using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    // 피해 숫자 하나. 위로 떠오르며 흐려지고, 끝나면 풀로 돌아간다.
    [RequireComponent(typeof(PixelNumber))]
    public sealed class DamageNumber : MonoBehaviour
    {
        PixelNumber number;
        DamageNumberData data;
        Vector3 from;
        Color color;
        float age;
        public int Value => number.Value;
        public Color Color => color;

        internal void Play(DamageNumberData source, Vector3 at, float damage, bool critical)
        {
            if (!number) number = GetComponent<PixelNumber>();
            data = source;
            from = at;
            age = 0;
            color = critical ? data.critical : data.normal;
            transform.localScale = Vector3.one * (critical ? data.criticalScale : 1);
            number.Color = color;
            // 1보다 작은 피해도 0으로 보이지 않게 한다.
            number.Show(Mathf.Max(1, Mathf.RoundToInt(damage)));
            transform.position = at;
            gameObject.SetActive(true);
        }

        // 다 사라졌으면 false를 돌려준다.
        internal bool Tick(float step)
        {
            age += step;
            float t = age / data.seconds;
            if (t >= 1) return false;
            transform.position = from + Vector3.up * (data.rise * (1 - (1 - t) * (1 - t)));
            // 앞부분은 또렷하게 두고 뒤로 갈수록 흐려진다.
            var c = color;
            c.a *= 1 - Mathf.InverseLerp(.35f, 1, t);
            number.Color = c;
            return true;
        }
    }
}
