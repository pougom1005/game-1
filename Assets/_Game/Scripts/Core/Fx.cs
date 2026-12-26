using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// 타격, 폭발, 소멸 같은 여러 겹의 효과와 주변을 밝히는 빛.
public static class Fx
{
    static Material glow, lamp;

    /// 색이 더해져 빛나 보이는 재질
    public static Material Glow => glow != null ? glow : glow = Make(BlendMode.One, 1.5f);
    /// 뒤에 있는 그림을 비춰 밝히는 재질
    static Material Lamp => lamp != null ? lamp : lamp = Make(BlendMode.DstColor, 1.7f);

    static Material Make(BlendMode source, float power)
    {
        var m = new Material(Resources.Load<Shader>("Shaders/Light")) { hideFlags = HideFlags.DontSave };
        m.SetFloat("_Src", (float)source);
        m.SetFloat("_Dst", (float)BlendMode.One);
        m.SetFloat("_Power", power);
        return m;
    }

    // ───────── 빛 ─────────

    /// 주변을 밝히는 빛. radius는 비추는 거리, core는 빛무리의 세기, flicker는 흔들림
    public static LightView Light(Transform parent, Vector2 at, float radius, Color color, float core = .25f, float flicker = .06f)
    {
        var go = new GameObject("Light");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = at;
        return go.AddComponent<LightView>().Setup(radius, color, core, flicker, Lamp);
    }

    /// 잠깐 번쩍이는 빛
    public static void Blink(Vector2 at, float radius, Color color, float time = .18f) =>
        Light(GameManager.Instance.World.Root, at, radius, color, .14f, 0).Fade(time);

    // ───────── 겹친 효과 ─────────

    static Color Hot(Color c, float white = .6f) => Color.Lerp(c, Color.white, white);
    static Color Fade(Color c, float a) => new(c.r, c.g, c.b, a);

    /// 한 점에서 튀는 불꽃. direction 쪽으로 spread도 안에서 퍼진다.
    public static void Sparks(Vector2 at, Vector2 direction, Color color, int count, float speed, float spread = 180)
    {
        float middle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        for (int i = 0; i < count; i++)
        {
            float angle = (middle + Random.Range(-spread, spread)) * Mathf.Deg2Rad, fast = speed * Random.Range(.35f, 1.1f);
            var f = Art.Flash("fx_spark", at, new Vector2(Random.Range(.35f, .8f), Random.Range(.08f, .16f)), Hot(color, Random.Range(0, .6f)), Random.Range(.18f, .42f), .3f);
            f.Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * fast;
            f.Gravity = 14;
            f.Along = true;
        }
    }

    /// 천천히 떠오르는 불티나 영혼 조각
    public static void Wisps(Vector2 at, Color color, int count, float area)
    {
        for (int i = 0; i < count; i++)
        {
            float s = Random.Range(.12f, .3f);
            var f = Art.Flash("fx_glow", at + Random.insideUnitCircle * area, Vector2.one * s * 2, color, Random.Range(.5f, 1.1f), .2f);
            f.Velocity = new Vector2(Random.Range(-.8f, .8f), Random.Range(1.2f, 3.6f));
        }
    }

    public static void Smoke(Vector2 at, int count, float area, Color? tint = null)
    {
        for (int i = 0; i < count; i++)
        {
            var c = Color.Lerp(new Color(.09f, .07f, .11f), tint ?? Color.black, .12f);
            var f = Art.Flash("fx_smoke", at + Random.insideUnitCircle * area, Vector2.one * Random.Range(.8f, 1.5f), Fade(c, .6f), Random.Range(.45f, .9f), 1.9f, Random.Range(0, 360));
            f.Velocity = new Vector2(Random.Range(-.8f, .8f), Random.Range(.5f, 1.8f));
            f.GetComponent<SpriteRenderer>().sortingOrder = 17;
        }
    }

    /// 맞은 순간: 십자 섬광과 때린 방향으로 튀는 불꽃
    public static void Hit(Vector2 at, Vector2 direction, Color color, bool heavy)
    {
        at += Random.insideUnitCircle * .2f;
        float size = heavy ? 2.4f : 1.5f;
        Art.Flash("fx_star", at, Vector2.one * size, Hot(color, .4f), heavy ? .16f : .11f, .5f, Random.Range(-35, 35));
        Art.Flash("fx_glow", at, Vector2.one * size, Fade(color, .35f), .16f, .7f);
        Sparks(at, direction, color, heavy ? 12 : 6, heavy ? 15 : 11, 38);
        if (!heavy) return;
        Art.Flash("fx_ring", at, Vector2.one * .8f, Fade(color, .55f), .2f, 3);
        Blink(at, 3.5f, color, .15f);
    }

    /// 폭발: 섬광, 충격파, 불길, 불꽃, 연기
    public static void Explode(Vector2 at, float radius, Color color)
    {
        Sound.Play("explode", at, Mathf.Clamp(.4f + radius * .15f, .5f, 1), Mathf.Clamp(1.25f - radius * .1f, .8f, 1.15f));
        Art.Flash("fx_glow", at, Vector2.one * radius * 3.4f, Fade(color, .8f), .3f, .7f);
        Art.Flash("fx_glow", at, Vector2.one * radius * 1.2f, Hot(color, .5f), .1f, .6f);
        Art.Flash("fx_blast", at, Vector2.one * radius * 1.5f, color, .32f, 1.45f, Random.Range(0, 360));
        Art.Flash("fx_ring", at, Vector2.one * radius * .8f, Fade(Hot(color, .25f), .6f), .26f, 3.1f);
        Sparks(at, Vector2.up, color, Mathf.RoundToInt(8 + radius * 5), 6 + radius * 3.5f);
        Wisps(at, color, Mathf.RoundToInt(3 + radius * 3), radius * .6f);
        Smoke(at, Mathf.RoundToInt(2 + radius * 1.5f), radius * .5f, color);
        Blink(at, radius * 3.5f, color, .35f);
    }

    /// 바닥을 내려친 충격: 땅을 따라 퍼지는 파동과 튀는 돌조각
    public static void Quake(Vector2 at, float radius, Color color)
    {
        Sound.Play("quake", at);
        Art.Flash("fx_ring", at, new Vector2(radius * .9f, radius * .3f), Hot(color), .35f, 2.6f);
        Art.Flash("fx_glow", at, new Vector2(radius * 2.6f, radius * 1.1f), Fade(color, .8f), .35f, 1.1f);
        for (int i = -2; i <= 2; i++)
            Art.Flash("fx_pillar", at + new Vector2(i * radius * .4f, .7f), new Vector2(.7f, 2.6f - Mathf.Abs(i) * .6f), color, .22f + Mathf.Abs(i) * .05f, 1.15f);
        Sparks(at, Vector2.up, color, 18, 14, 70);
        Smoke(at, 6, radius * .7f, color);
        Blink(at, radius * 3, color, .3f);
    }

    /// 쓰러진 몸이 재와 영혼으로 흩어진다.
    public static void Soul(Vector2 at, Vector2 size, Color color, bool grand)
    {
        float big = Mathf.Max(size.x, size.y);
        Sound.Play(grand ? "boss_die" : "die", grand ? null : at, 1, grand ? 1 : Mathf.Clamp(1.35f - big * .15f, .75f, 1.2f)); // 큰 몸일수록 낮게 운다.
        Art.Flash("fx_glow", at, size * 2.4f, Fade(color, .7f), .4f, .5f);
        Art.Flash("fx_ring", at, Vector2.one * big * .5f, Fade(color, .55f), .3f, 3.2f);
        Smoke(at, grand ? 14 : 4, big * .4f, color);
        Wisps(at, color, grand ? 40 : 9, big * .45f);
        Sparks(at, Vector2.up, color, grand ? 40 : 10, grand ? 18 : 10);
        Blink(at, big * 2.5f, color, .4f);
        if (!grand) return;
        for (int i = 0; i < 3; i++) Art.Flash("fx_ring", at, Vector2.one * big * (.6f + i * .5f), Hot(color), .5f + i * .25f, 4.5f);
        Art.Flash("fx_star", at, Vector2.one * big * 3.4f, Hot(color, .5f), .5f, .3f);
        Art.Flash("fx_pillar", at + Vector2.up * 3, new Vector2(3, 11), color, .8f, 1.1f);
    }

    /// 발사하는 순간의 섬광
    public static void Muzzle(Vector2 at, Vector2 direction, Color color, float size)
    {
        Art.Flash("fx_glow", at, Vector2.one * size * 1.6f, Fade(color, .8f), .12f, .6f);
        Art.Flash("fx_star", at, Vector2.one * size, Hot(color), .1f, .5f, Vector2.SignedAngle(Vector2.right, direction));
        Sparks(at, direction, color, Mathf.RoundToInt(3 + size * 3), 9, 25);
    }

    // ───────── 화면 전체의 색감 ─────────

    /// 밝은 곳은 번지고 어두운 곳은 차갑게 가라앉는 화면을 만든다.
    public static void SetupCamera(Camera camera)
    {
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        var volume = camera.gameObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 10;
        var p = volume.profile;
        var bloom = p.Add<Bloom>(true);
        bloom.threshold.value = .78f;
        bloom.intensity.value = 1.15f;
        bloom.scatter.value = .62f;
        var color = p.Add<ColorAdjustments>(true);
        color.contrast.value = 14;
        color.saturation.value = -10;
        color.postExposure.value = .12f;
        p.Add<Tonemapping>(true).mode.value = TonemappingMode.None;
        var vignette = p.Add<Vignette>(true);
        vignette.intensity.value = .3f;
        vignette.smoothness.value = .5f;
        var split = p.Add<SplitToning>(true);
        split.shadows.value = new Color(.36f, .42f, .6f);
        split.highlights.value = new Color(.6f, .52f, .42f);
        split.balance.value = -10;
    }
}
