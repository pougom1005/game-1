using UnityEngine;

/// 문이 봉인되어 있으면 어둡고, 열리면 지역 색으로 일렁인다.
public class PortalView : MonoBehaviour
{
    World world;
    SpriteRenderer glow;
    Color color;

    public void Setup(World w, SpriteRenderer frame, Color c)
    {
        world = w;
        color = c;
        glow = Art.Draw("portal_glow", frame.transform, Vector2.zero, frame.sortingOrder + 1, 0);
    }

    void Update()
    {
        float pulse = .75f + .25f * Mathf.Sin(Time.time * 3);
        glow.color = world.Sealed ? new Color(.2f, .2f, .25f, .5f) : new Color(color.r, color.g, color.b, pulse);
        if (!world.Sealed && Random.value < Time.deltaTime * 8)
            Art.Flash("fx_pixel", (Vector2)transform.position + new Vector2(Random.Range(-.7f, .7f), Random.Range(.2f, 2)), Vector2.one * .14f, color, .8f, .5f).Velocity = Vector2.up * 1.5f;
    }
}
