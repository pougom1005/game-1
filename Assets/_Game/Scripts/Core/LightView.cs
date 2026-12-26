using UnityEngine;

/// 빛 하나. 뒤를 비추는 넓은 원과, 그 가운데에 떠 있는 빛무리.
public class LightView : MonoBehaviour
{
    const int Order = 18; // 캐릭터와 지형까지 함께 밝힌다.

    SpriteRenderer pool, halo;
    Color color;
    float core, flicker, seed, fade, age;

    public LightView Setup(float radius, Color c, float coreAlpha, float shake, Material lamp)
    {
        (color, core, flicker, seed) = (c, coreAlpha, shake, Random.value * 50);
        pool = Art.Draw("fx_light", transform, Vector2.zero, Order);
        pool.sharedMaterial = lamp;
        pool.transform.localScale = Vector3.one * radius * 2 / pool.sprite.bounds.size.x;
        if (core > 0)
        {
            halo = Art.Draw("fx_glow", transform, Vector2.zero, Order + 1);
            halo.transform.localScale = Vector3.one * radius * .75f / halo.sprite.bounds.size.x;
        }
        Show();
        return this;
    }

    /// time 동안 사그라들고 사라진다.
    public void Fade(float time) => fade = time;

    public Color Tint { set => color = value; }

    void Update()
    {
        if (fade > 0 && (age += Time.deltaTime) >= fade) { Destroy(gameObject); return; }
        Show();
    }

    void Show()
    {
        float power = (fade > 0 ? 1 - age / fade : 1) * (1 - flicker + flicker * 2 * (Mathf.PerlinNoise(Time.time * 7, seed) - .5f));
        pool.color = new Color(color.r, color.g, color.b, color.a * power);
        if (halo != null) halo.color = new Color(color.r, color.g, color.b, color.a * core * power);
    }
}
