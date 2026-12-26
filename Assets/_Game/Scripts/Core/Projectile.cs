using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// 날아가는 공격. 성질은 Fire가 돌려준 값에 이어서 정한다.
public class Projectile : MonoBehaviour
{
    public float Life = 3;
    public float Blast;     // 0보다 크면 닿은 곳에서 폭발
    public int Pierce;      // 관통할 수 있는 대상 수
    public bool Ghost;      // 지형을 통과
    public float Homing;    // 초당 꺾는 각도
    public float Fall;      // 중력
    public float Spin;

    Vector2 velocity, size;
    Team attacker;
    Action<Health> onHit;
    Color color;
    float trail;
    LightView lamp;
    string sprite;
    readonly HashSet<Health> struck = new();

    public static Projectile Fire(string sprite, Vector2 at, Vector2 velocity, Vector2 size, Color color, Team attacker, Action<Health> onHit)
    {
        var r = Art.Draw(sprite, GameManager.Instance.World.Root, at, 15);
        r.color = color;
        var unit = r.sprite.bounds.size;
        r.transform.localScale = new Vector3(size.x / unit.x, size.y / unit.y, 1);
        var p = r.gameObject.AddComponent<Projectile>();
        p.velocity = velocity;
        p.size = size;
        p.color = color;
        p.attacker = attacker;
        p.onHit = onHit;
        p.sprite = sprite;
        p.lamp = Fx.Light(GameManager.Instance.World.Root, at, 1.6f + Mathf.Max(size.x, size.y) * .9f, color, .45f, .1f);
        p.Aim();
        return p;
    }

    void Aim()
    {
        if (Spin == 0) transform.right = velocity;
        else transform.Rotate(0, 0, Spin * Time.deltaTime);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt == 0) return;
        if (Homing > 0) Seek(dt);
        velocity.y -= Fall * dt;
        transform.position += (Vector3)(velocity * dt);
        Aim();
        if (lamp != null) lamp.transform.position = transform.position;
        if ((trail += dt) > .03f) Trail();
        if ((Life -= dt) <= 0) { End(); return; }

        // 긴 투사체도 회전한 방향에 상관없이 비슷하게 맞도록 짧은 변을 넓혀 판정한다.
        float near = Mathf.Min(size.x, 1.2f);
        float wide = Mathf.Max(size.y, .4f);
        var area = Mathf.Abs(velocity.y) > Mathf.Abs(velocity.x) ? new Vector2(wide, near) : new Vector2(near, wide);
        foreach (var h in Hits.InBox(transform.position, area, attacker))
        {
            if (h.Invulnerable || !struck.Add(h)) continue;
            if (h.Soft) { onHit(h); continue; } // 풀은 베고 지나간다.
            if (Blast > 0) { End(); return; }
            onHit(h);
            if (h.Team == Team.Object && !Ghost || Pierce-- <= 0) { End(); return; }
        }
        if (!Ghost && Hits.Solid(transform.position)) End();
    }

    // 지나온 자리에 몸체의 잔상과 불티를 남긴다.
    void Trail()
    {
        trail = 0;
        Vector2 at = transform.position;
        float angle = Vector2.SignedAngle(Vector2.right, velocity);
        if (sprite == "fx_bomb") { Art.Flash("fx_glow", at, size * .8f, color, .25f, .3f); return; }
        if (sprite == "fx_orb") Art.Flash("fx_glow", at, size * 1.5f, new Color(color.r, color.g, color.b, .55f), .28f, .15f);
        else Art.Flash(sprite, at, size, new Color(color.r, color.g, color.b, .3f), .14f, .8f, angle);
        if (UnityEngine.Random.value > .4f) return;
        var spark = Art.Flash("fx_glow", at + UnityEngine.Random.insideUnitCircle * size.y * .4f, Vector2.one * UnityEngine.Random.Range(.15f, .3f), color, .45f, .2f);
        spark.Velocity = -velocity * .08f + UnityEngine.Random.insideUnitCircle;
    }

    void OnDestroy()
    {
        if (lamp != null) Destroy(lamp.gameObject);
    }

    void Seek(float dt)
    {
        Vector2 at = transform.position;
        Vector2? goal = null;
        if (attacker == Team.Enemy) goal = GameManager.Instance.Player.transform.position;
        else
        {
            var e = GameManager.Instance.World.Enemies.Where(x => !struck.Contains(x.Health))
                .OrderBy(x => ((Vector2)x.transform.position - at).sqrMagnitude).FirstOrDefault();
            if (e != null && Vector2.Distance(e.transform.position, at) < 10) goal = e.transform.position;
        }
        if (goal == null) return;
        velocity = Vector3.RotateTowards(velocity, (Vector3)(goal.Value - at).normalized * velocity.magnitude, Homing * Mathf.Deg2Rad * dt, 0);
    }

    void End()
    {
        if (Blast > 0)
        {
            Fx.Explode(transform.position, Blast, color);
            foreach (var h in Hits.InCircle(transform.position, Blast, attacker)) onHit(h);
        }
        else
        {
            Art.Flash("fx_ring", transform.position, Vector2.one * .5f, color, .18f, 2.4f);
            Fx.Sparks(transform.position, -velocity, color, 5, 7, 60);
        }
        Destroy(gameObject);
    }
}
