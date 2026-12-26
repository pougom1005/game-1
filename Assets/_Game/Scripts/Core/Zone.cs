using System;
using UnityEngine;

/// 한동안 남아 주기적으로 때리는 범위: 불길, 독 웅덩이 등.
public class Zone : MonoBehaviour
{
    Vector2 size;
    float life, interval, tick;
    Team attacker;
    Action<Health> onHit;
    SpriteRenderer view;

    public static void Create(string sprite, Vector2 at, Vector2 size, Color color, Team attacker, float life, float interval, Action<Health> onHit)
    {
        var r = Art.Tile(sprite, GameManager.Instance.World.Root, at, size, 14);
        r.color = color;
        var z = r.gameObject.AddComponent<Zone>();
        (z.size, z.life, z.interval, z.attacker, z.onHit, z.view) = (size, life, interval, attacker, onHit, r);
    }

    void Update()
    {
        life -= Time.deltaTime;
        if (life <= 0) { Destroy(gameObject); return; }
        view.flipX = Mathf.Repeat(Time.time, .24f) < .12f;
        var c = view.color;
        view.color = new Color(c.r, c.g, c.b, Mathf.Min(.85f, life * 2));
        if ((tick -= Time.deltaTime) > 0) return;
        tick = interval;
        foreach (var h in Hits.InBox(transform.position, size, attacker)) onHit(h);
    }
}
