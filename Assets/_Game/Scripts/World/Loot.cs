using UnityEngine;

/// 바닥에 튀어나와 플레이어에게 빨려 오는 전리품.
public class Loot : MonoBehaviour
{
    string id;
    int count;
    float age;
    Vector2 velocity;
    bool falling = true;

    public static void Drop(string id, int count, Vector2 at)
    {
        var r = Art.Draw(id == "gold" ? "icon_gold" : GameData.IconOf(id), GameManager.Instance.World.Root, at, 12);
        r.transform.localScale = Vector3.one * .7f;
        Fx.Light(r.transform, Vector2.zero, 2, id == "gold" ? new Color(1, .75f, .3f) : GameData.ColorOf(id), .35f, .1f);
        var l = r.gameObject.AddComponent<Loot>();
        l.id = id;
        l.count = count;
        l.velocity = new Vector2(Random.Range(-4f, 4f), Random.Range(5f, 9f));
    }

    public static void Give(string id, int count)
    {
        var run = GameManager.Instance.Run;
        Sound.Play(id == "gold" ? "coin" : GameData.IsRune(id) ? "rune" : "pickup");
        if (id == "gold") { run.Gold += count; return; }
        run.Add(id, count);
        GameHud.Toast($"{GameData.NameOf(id)} x{count}", GameData.ColorOf(id));
    }

    void Update()
    {
        float dt = Time.deltaTime;
        age += dt;
        var game = GameManager.Instance;
        Vector2 at = transform.position, to = (Vector2)game.Player.transform.position - at;
        float range = game.Phase == Phase.Boss || at.y < game.Player.transform.position.y - 8 ? 60 : 4;
        if (age > .6f && to.magnitude < range && !game.Player.Health.IsDead)
        {
            transform.position = at + to.normalized * Mathf.Min(to.magnitude, (8 + age * 6) * dt);
            if (to.magnitude > .6f) return;
            Give(id, count);
            Destroy(gameObject);
            return;
        }
        if (!falling) return;
        velocity.y -= 25 * dt;
        if (Hits.Solid(at + Vector2.right * Mathf.Sign(velocity.x) * .3f)) velocity.x = 0;
        Vector2 next = at + velocity * dt;
        if (velocity.y < 0)
        {
            var hit = Physics2D.Raycast(at, Vector2.down, .35f - velocity.y * dt, Hits.GroundMask);
            if (hit) { next.y = hit.point.y + .35f; falling = false; }
        }
        transform.position = next;
    }
}
