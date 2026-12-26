using UnityEngine;

/// 지역마다 하나씩 있는 고유 함정.
public class Trap : MonoBehaviour
{
    string kind;
    float damage, timer, warn;
    SpriteRenderer view;
    Color color;
    Vector2 At => transform.position;

    public static void Create(RegionData region, Vector2 floor, World world)
    {
        var go = new GameObject(region.trapName);
        go.transform.SetParent(world.Root, false);
        go.transform.position = floor;
        var t = go.AddComponent<Trap>();
        t.kind = region.trap;
        t.damage = 9 * region.damageScale;
        t.color = GameData.Hex(region.accent);
        t.timer = Random.Range(.5f, 2);
        float high = region.trap switch { "rocks" => 6.5f, "orbs" => 1.6f, _ => 0 };
        t.view = Art.Draw("trap_" + region.trap, go.transform, new Vector2(0, high), 3, region.trap is "orbs" or "rocks" ? .5f : 0);
        if (region.trap == "orbs") t.view.color = t.color;
    }

    /// 구덩이 바닥의 가시
    public static void Spikes(float x0, float x1, float floor, RegionData region, World world)
    {
        var r = Art.Tile("trap_spikes", world.Root, new Vector2((x0 + x1) / 2, floor + .5f), new Vector2(x1 - x0, 1), 3);
        var t = r.gameObject.AddComponent<Trap>();
        t.kind = "spikes";
        t.damage = 10 * region.damageScale;
        t.view = r;
    }

    void Hurt(Vector2 center, Vector2 size)
    {
        foreach (var h in Hits.InBox(center, size, Team.Enemy)) h.Take(GameManager.Instance.Player.Reduce(damage), At);
    }

    void Update()
    {
        if (Time.timeScale == 0) return;
        timer -= Time.deltaTime;
        var player = GameManager.Instance.Player;
        Vector2 to = (Vector2)player.transform.position - At;
        if (Mathf.Abs(to.x) > 22) return;
        switch (kind)
        {
            case "spikes":
                Hurt(At, new Vector2(view.size.x, .6f));
                break;
            case "thorns": // 밟으면 느려지고 찔린다.
                if (Mathf.Abs(to.x) < 1.1f && to.y is > 0 and < 1.4f) player.Slow(.6f);
                Hurt(At + Vector2.up * .3f, new Vector2(1.6f, .4f));
                break;
            case "rocks": // 아래를 지나면 떨어진다.
                if (timer > 0 || Mathf.Abs(to.x) > 1.4f) break;
                timer = 3;
                Sound.Play("meteor", At + Vector2.up * 6, .7f, .7f);
                var rock = Fire("fx_bomb", At + Vector2.up * 6, Vector2.down * 2, Vector2.one * 1.1f);
                rock.Fall = 28;
                rock.Spin = 200;
                break;
            case "hands": // 주기적으로 땅에서 솟는다.
                bool up = Mathf.Repeat(Time.time + At.x, 2.6f) < 1.1f;
                view.transform.localPosition = Vector3.up * Mathf.MoveTowards(view.transform.localPosition.y, up ? 0 : -1.5f, Time.deltaTime * 8);
                if (up && view.transform.localPosition.y > -.4f) Hurt(At + Vector2.up * .6f, new Vector2(.8f, 1.2f));
                break;
            case "darts": // 일정한 간격으로 양쪽에 화살을 쏜다.
                if (timer > 0) break;
                timer = 2.2f;
                Sound.Play("crossbow", At, .35f, 1.2f);
                for (int side = -1; side <= 1; side += 2) Fire("fx_arrow", At + new Vector2(side * .7f, .8f), Vector2.right * side * 9, new Vector2(1.1f, .3f)).Life = 1.2f;
                break;
            case "orbs": // 위아래로 떠다닌다.
                view.transform.localPosition = Vector3.up * (2 + Mathf.Sin(Time.time * 1.6f + At.x) * 1.6f);
                view.transform.Rotate(0, 0, 90 * Time.deltaTime);
                Hurt(view.transform.position, Vector2.one * .9f);
                break;
            case "flames": // 연기가 난 뒤 불기둥이 솟는다.
                if (timer > 0) break;
                if (warn <= 0) { warn = .6f; }
                warn -= Time.deltaTime;
                Art.Burst(At + Vector2.up * .3f, color, 1, 2);
                if (warn > 0) break;
                timer = 2.4f;
                warn = 0;
                Sound.Play("fire", At, .7f);
                Art.Flash("fx_pillar", At + Vector2.up * 1.6f, new Vector2(1.2f, 3.2f), color, .5f);
                Fx.Sparks(At, Vector2.up, color, 10, 12, 25);
                Fx.Blink(At + Vector2.up, 5, color, .4f);
                Hurt(At + Vector2.up * 1.5f, new Vector2(1, 3));
                break;
        }
    }

    Projectile Fire(string sprite, Vector2 at, Vector2 velocity, Vector2 size)
    {
        float amount = damage;
        var player = GameManager.Instance.Player;
        return Projectile.Fire(sprite, at, velocity, size, color, Team.Enemy, h => h.Take(player.Reduce(amount), at));
    }
}
