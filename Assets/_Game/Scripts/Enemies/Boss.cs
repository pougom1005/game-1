using System.Collections;
using System.Linq;
using UnityEngine;

/// 지역 보스. monsters.json의 patterns에 적힌 공격을 섞어 쓰고, 체력이 절반이 되면 빨라진다.
public class Boss : Enemy
{
    const int MaxMinions = 3;

    protected override bool NeedsSight => false;
    bool Enraged => Health.Current < Health.Max * .5f;
    float Middle => World.Width / 2;
    string last;
    bool roared;

    protected override IEnumerator Brain()
    {
        while (true)
        {
            for (float t = Enraged ? .5f : 1; t > 0; t -= Time.fixedDeltaTime)
            {
                Face();
                if (Flying) Move = Vector2.ClampMagnitude(new Vector2(ToTarget.x * .5f, Hits.FloorBelow(Target.SeenAt) + 5 - Position.y + Mathf.Sin(Time.time * 2)), Data.speed);
                else Move = Vector2.right * (Mathf.Abs(ToTarget.x) > 3 ? Facing * Data.speed : 0);
                yield return Tick;
            }
            if (Enraged && !roared)
            {
                roared = true;
                GameHud.Toast($"{Data.name}의 기세가 거칠어집니다", Tint);
                GameManager.Instance.View.Shake(.5f);
                yield return Warn(.35f, Act.Roar);
                yield return new WaitForSeconds(.45f);
            }
            var options = Data.patterns.Where(p => p != last && (p != "summon" || World.Enemies.Count <= MaxMinions)).ToArray();
            string pick = options.Length > 0 ? options[Random.Range(0, options.Length)] : Data.patterns[0];
            last = pick;
            yield return Warn(Enraged ? .45f : .65f, Moves.OfPattern(pick));
            yield return pick switch
            {
                "charge" => Charge(), "slam" => Slam(), "volley" => Volley(), "pillars" => Pillars(), "rain" => Rain(),
                "boulders" => Boulders(), "breath" => Breath(), "spiral" => Spiral(), "blink" => Blink(), _ => Summon(),
            };
            yield return Recover(Enraged ? .35f : .8f);
        }
    }

    IEnumerator Charge()
    {
        for (int i = 0; i < (Enraged ? 2 : 1); i++)
        {
            if (i > 0) yield return Warn(.3f, Act.Charge);
            bool hit = false;
            for (float t = .85f; t > 0; t -= Time.fixedDeltaTime)
            {
                Move = Vector2.right * Facing * 16;
                if (!hit) hit = Strike(Position, new Vector2(Data.w, Data.h), 1.2f);
                yield return Tick;
            }
        }
    }

    IEnumerator Slam()
    {
        Move = Vector2.right * Mathf.Clamp(ToTarget.x / .85f, -14, 14);
        Rb.linearVelocity = new Vector2(Move.x, 19);
        yield return new WaitForSeconds(.2f);
        for (float t = 2; t > 0 && !Grounded; t -= Time.fixedDeltaTime) yield return Tick;
        Move = Vector2.zero;
        GameManager.Instance.View.Shake(.45f);
        Vector2 foot = Position + Vector2.down * (Data.h / 2 - .5f);
        Fx.Quake(foot, 3, Tint);
        Strike(foot, new Vector2(5.5f, 1.4f), 1.2f);
        for (int side = -1; side <= 1; side += 2)
        {
            var p = Shoot("fx_wave", foot + Vector2.right * side * 2, Vector2.right * side * 10, new Vector2(.9f, 1.3f), .8f);
            p.Ghost = true;
            p.Life = 2;
        }
    }

    IEnumerator Volley()
    {
        for (int wave = 0; wave < (Enraged ? 3 : 2); wave++)
        {
            Face();
            Beat();
            for (int i = -2; i <= 2; i++) Shoot("fx_orb", Position, Quaternion.Euler(0, 0, i * 14 + wave * 7) * ToTarget.normalized * 9, Vector2.one * .55f, .7f);
            yield return new WaitForSeconds(.4f);
        }
    }

    IEnumerator Pillars()
    {
        for (int i = 0; i < (Enraged ? 7 : 5); i++)
        {
            StartCoroutine(Pillar(Target.SeenAt, .55f));
            StartCoroutine(Pillar(Target.SeenAt + Vector2.right * Random.Range(-5f, 5f), .75f));
            yield return new WaitForSeconds(.32f);
        }
        yield return new WaitForSeconds(.4f);
    }

    IEnumerator Rain()
    {
        for (int i = 0; i < (Enraged ? 16 : 11); i++)
        {
            float x = i % 3 == 0 ? Target.SeenAt.x : Random.Range(1.5f, World.Width - 1.5f);
            Art.Flash("fx_circle", new Vector2(x, .2f), new Vector2(1.3f, .5f), Tint, .7f);
            Sound.Play("meteor", new Vector2(x, 4), .5f, 1.2f);
            Shoot("fx_orb", new Vector2(x, 11), Vector2.down * 13, Vector2.one * .8f, .8f);
            yield return new WaitForSeconds(.13f);
        }
    }

    IEnumerator Boulders()
    {
        for (int i = 0; i < (Enraged ? 5 : 3); i++)
        {
            const float fall = 18, time = 1.1f;
            Beat();
            Vector2 to = ToTarget + Vector2.right * Random.Range(-1.5f, 1.5f);
            var p = Shoot("fx_bomb", Position + Vector2.up * 1.5f, new Vector2(to.x / time, (to.y - 1.5f) / time + fall * time / 2), Vector2.one * 1.1f);
            p.Fall = fall;
            p.Blast = 1.8f;
            p.Spin = 200;
            yield return new WaitForSeconds(.28f);
        }
    }

    IEnumerator Breath()
    {
        for (float t = Enraged ? 1.5f : 1.1f; t > 0; t -= .06f)
        {
            Vector2 mouth = Position + new Vector2(Facing * Data.w * .45f, Data.h * .15f);
            float angle = Mathf.Sin(t * 5) * 14 - 8;
            var p = Shoot("fx_flame", mouth, Quaternion.Euler(0, 0, angle * Facing) * Vector2.right * Facing * 13, Vector2.one * Random.Range(.8f, 1.2f), .6f);
            p.Life = .75f;
            yield return new WaitForSeconds(.06f);
        }
    }

    IEnumerator Spiral()
    {
        int arms = Enraged ? 4 : 3;
        float start = Random.Range(0, 360);
        for (int i = 0; i < 22; i++)
        {
            for (int a = 0; a < arms; a++)
                Shoot("fx_orb", Position, Quaternion.Euler(0, 0, start + i * 13 + a * 360f / arms) * Vector2.right * 6.5f, Vector2.one * .45f, .6f);
            yield return new WaitForSeconds(.09f);
        }
    }

    IEnumerator Blink()
    {
        Sound.Play("vanish", Position, 1, .8f);
        Art.Burst(Position, Tint, 25, 7);
        float x = Mathf.Clamp(Target.SeenAt.x + (Target.SeenAt.x > Middle ? -5 : 5), 3, World.Width - 3);
        Rb.position = new Vector2(x, Flying ? Position.y : Data.h / 2 + .1f);
        yield return Tick;
        yield return Tick;
        Art.Burst(Position, Tint, 25, 7);
        for (int i = 0; i < 8; i++) Shoot("fx_shard", Position, Quaternion.Euler(0, 0, i * 45) * Vector2.right * 8, new Vector2(.8f, .35f), .7f);
    }

    IEnumerator Summon()
    {
        var minion = GameData.Monster(Data.minion);
        Sound.Play("dark", Position, 1, .8f);
        for (int i = -1; i <= 1; i += 2)
        {
            float x = Mathf.Clamp(Position.x + i * 3, 2, World.Width - 2);
            World.Spawn(minion, new Vector2(x, minion.h / 2 + 1), true);
        }
        yield return new WaitForSeconds(.4f);
    }
}
