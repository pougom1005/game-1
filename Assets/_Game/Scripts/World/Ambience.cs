using UnityEngine;

/// 지역마다 다른 공기: 바닥에 깔려 흐르는 안개와 떠다니는 불티, 재, 영혼.
public class Ambience : MonoBehaviour
{
    const int Count = 46;
    const float Wide = 34, Tall = 20;

    class Mote { public SpriteRenderer View; public Vector2 At, Speed; public float Phase, Size, Alpha; }

    readonly Mote[] motes = new Mote[Count];
    readonly SpriteRenderer[] fog = new SpriteRenderer[3];
    Color color;
    float period;

    public static void Create(World world)
    {
        var go = new GameObject("Ambience");
        go.transform.SetParent(world.Root, false);
        go.AddComponent<Ambience>().Setup(world.Region);
    }

    void Setup(RegionData region)
    {
        color = GameData.Hex(region.accent);
        // 떠오르는 속도, 옆으로 흐르는 속도, 재가 섞이는 비율
        var (rise, drift, ash) = region.id switch
        {
            "forest" => (.15f, .5f, .35f),
            "mine" => (.9f, .2f, .3f),
            "grave" => (.5f, .3f, .3f),
            "ruins" => (-.25f, .35f, .6f),
            "abyss" => (.7f, -.3f, .15f),
            _ => (1.5f, .6f, .35f),
        };
        for (int i = 0; i < Count; i++)
        {
            bool dust = Random.value < ash;
            var m = new Mote
            {
                At = new Vector2(Random.Range(0, Wide), Random.Range(0, Tall)),
                Speed = dust ? new Vector2(Random.Range(.2f, .8f), -Random.Range(.3f, .9f)) : new Vector2(drift * Random.Range(.4f, 1.4f), rise * Random.Range(.5f, 1.6f)),
                Phase = Random.value * 10,
                Size = dust ? Random.Range(.06f, .1f) : Random.Range(.18f, .42f),
                Alpha = dust ? .45f : .8f,
            };
            m.View = Art.Draw(dust ? "fx_pixel" : "fx_glow", transform, Vector2.zero, Random.value < .3f ? 22 : -4);
            m.View.color = dust ? new Color(.55f, .52f, .56f, m.Alpha) : color;
            m.View.transform.localScale = Vector3.one * m.Size / m.View.sprite.bounds.size.x;
            motes[i] = m;
        }
        var mist = Color.Lerp(GameData.Hex(region.glow), color, .12f);
        for (int i = 0; i < fog.Length; i++)
        {
            fog[i] = Art.Draw("fx_mist", transform, Vector2.zero, i == 2 ? 23 : -5 - i);
            period = fog[i].sprite.bounds.size.x;
            fog[i].drawMode = SpriteDrawMode.Tiled;
            fog[i].size = new Vector2(period * 4, fog[i].sprite.bounds.size.y);
            fog[i].color = new Color(mist.r * 1.4f, mist.g * 1.4f, mist.b * 1.4f, i == 2 ? .16f : .3f);
        }
    }

    void LateUpdate()
    {
        Vector2 cam = Camera.main.transform.position, corner = cam - new Vector2(Wide, Tall) / 2;
        float dt = Time.deltaTime, now = Time.time;
        foreach (var m in motes)
        {
            m.At += (m.Speed + new Vector2(Mathf.Sin(now * .8f + m.Phase) * .3f, 0)) * dt;
            // 화면을 벗어난 알갱이는 반대쪽에서 다시 들어온다.
            m.View.transform.position = corner + new Vector2(Mathf.Repeat(m.At.x - corner.x, Wide), Mathf.Repeat(m.At.y - corner.y, Tall));
            var c = m.View.color;
            c.a = m.Alpha * (.55f + .45f * Mathf.Sin(now * 2 + m.Phase * 3));
            m.View.color = c;
        }
        for (int i = 0; i < fog.Length; i++)
        {
            float slide = Mathf.Repeat(now * (.25f + i * .22f) * (i == 1 ? -1 : 1) - cam.x * (.2f + i * .3f), period);
            fog[i].transform.position = new Vector3(cam.x + slide - period / 2, cam.y - 5.2f + i * .5f + Mathf.Sin(now * .3f + i) * .3f, 0);
        }
    }
}
