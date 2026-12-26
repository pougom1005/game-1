using System.Collections;
using UnityEngine;

/// 다가와서 앞을 후려친다.
public class Walker : Enemy
{
    protected override IEnumerator Brain()
    {
        float reach = Data.w / 2 + 1.1f;
        while (true)
        {
            Face();
            if (Mathf.Abs(ToTarget.x) < reach + .3f && Mathf.Abs(ToTarget.y) < 1.6f)
            {
                yield return Warn(.42f, Act.Slash);
                Vector2 at = Position + Vector2.right * Facing * reach * .7f;
                Art.Flash("fx_slash", at, new Vector2(2, 1.6f), Tint, .15f).GetComponent<SpriteRenderer>().flipX = Facing < 0;
                Strike(at, new Vector2(2, 1.5f));
                yield return Recover(.5f);
            }
            Move = Vector2.right * (Mathf.Abs(ToTarget.x) > .3f ? Facing * Data.speed : 0);
            yield return Tick;
        }
    }
}

/// 거리를 재다가 포물선으로 덮친다.
public class Leaper : Enemy
{
    protected override IEnumerator Brain()
    {
        while (true)
        {
            for (float t = Random.Range(.4f, .9f); t > 0 || Mathf.Abs(ToTarget.x) > 6; t -= Time.fixedDeltaTime)
            {
                Face();
                Move = Vector2.right * (Mathf.Abs(ToTarget.x) > 3.5f ? Facing : -Facing * .5f) * Data.speed;
                yield return Tick;
            }
            yield return Warn(Data.IsElite ? .5f : .4f, Act.Leap);
            Move = Vector2.right * Mathf.Clamp(ToTarget.x / .55f, -13, 13);
            Rb.linearVelocity = new Vector2(Move.x, 12.5f);
            bool hit = false;
            yield return Tick;
            yield return Tick;
            for (float t = 1.2f; t > 0 && !Grounded; t -= Time.fixedDeltaTime)
            {
                if (!hit) hit = Strike(Position, new Vector2(Data.w, Data.h));
                yield return Tick;
            }
            if (Data.IsElite)
            {
                GameManager.Instance.View.Shake(.25f);
                for (int side = -1; side <= 1; side += 2)
                {
                    var p = Shoot("fx_wave", Position + new Vector2(side, -Data.h / 2 + .5f), Vector2.right * side * 9, new Vector2(.7f, 1), .7f);
                    p.Ghost = true;
                    p.Life = .8f;
                }
            }
            yield return Recover(.5f);
        }
    }
}

/// 거리를 벌리며 쏜다.
public class Archer : Enemy
{
    protected override IEnumerator Brain()
    {
        while (true)
        {
            for (float t = Random.Range(.8f, 1.4f); t > 0; t -= Time.fixedDeltaTime)
            {
                Face();
                float d = Mathf.Abs(ToTarget.x);
                Move = Vector2.right * (d < 5 ? -Facing : d > 10 ? Facing : 0) * Data.speed;
                yield return Tick;
            }
            yield return Warn(.5f, Act.Shoot);
            Shoot("fx_arrow", Position + Vector2.up * .1f, ToTarget.normalized * 12, new Vector2(1.1f, .3f));
            yield return Recover(.3f);
        }
    }
}

/// 머리 위를 맴돌다 내리꽂는다.
public class Diver : Enemy
{
    protected override bool Flying => true;

    protected override IEnumerator Brain()
    {
        float side = Random.value < .5f ? -1 : 1;
        while (true)
        {
            for (float t = Random.Range(1f, 1.8f); t > 0; t -= Time.fixedDeltaTime)
            {
                Face();
                Vector2 goal = ToTarget + new Vector2(side * 3.5f, 3.3f + Mathf.Sin(Time.time * 4) * .5f);
                Move = Vector2.ClampMagnitude(goal * 2, Data.speed);
                yield return Tick;
            }
            Vector2 dive = ToTarget.normalized;
            yield return Warn(.4f, Act.Dive);
            bool hit = false;
            for (float t = .5f; t > 0; t -= Time.fixedDeltaTime)
            {
                Move = dive * 13;
                if (!hit) hit = Strike(Position, new Vector2(Data.w, Data.h));
                yield return Tick;
            }
            yield return Recover(.1f);
            side = -side;
        }
    }
}

/// 몸을 굴려 돌진한다. 정예는 벽까지 두 번 오간다.
public class Roller : Enemy
{
    protected override IEnumerator Brain()
    {
        while (true)
        {
            for (float t = Random.Range(.6f, 1.2f); t > 0 || Mathf.Abs(ToTarget.x) > 8; t -= Time.fixedDeltaTime)
            {
                Face();
                Move = Vector2.right * Facing * Data.speed;
                yield return Tick;
            }
            for (int i = 0; i < (Data.IsElite ? 2 : 1); i++)
            {
                yield return Warn(.5f, Act.Charge);
                bool hit = false;
                for (float t = .7f; t > 0; t -= Time.fixedDeltaTime)
                {
                    Move = Vector2.right * Facing * 11;
                    if (!hit) hit = Strike(Position, new Vector2(Data.w + .2f, Data.h));
                    yield return Tick;
                }
            }
            yield return Recover(.8f);
        }
    }
}

/// 정예. 두 번 베고 땅을 내리친다.
public class Brute : Enemy
{
    protected override IEnumerator Brain()
    {
        while (true)
        {
            for (float t = 2; t > 0 && Mathf.Abs(ToTarget.x) > 2.4f; t -= Time.fixedDeltaTime)
            {
                Face();
                Move = Vector2.right * Facing * Data.speed;
                yield return Tick;
            }
            for (int i = 0; i < 2; i++)
            {
                yield return Warn(i == 0 ? .5f : .25f, i == 0 ? Act.Slash : Act.Upper, .1f);
                Move = Vector2.right * Facing * 7;
                yield return new WaitForSeconds(.1f);
                Move = Vector2.zero;
                Vector2 at = Position + Vector2.right * Facing * 1.6f;
                Art.Flash("fx_slash", at, new Vector2(3, 2.4f), Tint, .16f).GetComponent<SpriteRenderer>().flipX = Facing < 0;
                Strike(at, new Vector2(3, 2.2f), .8f);
            }
            yield return Warn(.6f, Act.Smash);
            GameManager.Instance.View.Shake(.3f);
            var wave = Shoot("fx_wave", Position + new Vector2(Facing * 1.4f, -Data.h / 2 + .8f), Vector2.right * Facing * 11, new Vector2(1, 1.6f));
            wave.Ghost = true;
            wave.Life = 1.1f;
            yield return Recover(1);
        }
    }
}

/// 정예. 포물선으로 폭탄을 던진다.
public class Bomber : Enemy
{
    protected override IEnumerator Brain()
    {
        while (true)
        {
            for (float t = .9f; t > 0; t -= Time.fixedDeltaTime)
            {
                Face();
                float d = Mathf.Abs(ToTarget.x);
                Move = Vector2.right * (d < 4 ? -Facing : d > 9 ? Facing : 0) * Data.speed;
                yield return Tick;
            }
            yield return Warn(.45f, Act.Throw);
            for (int i = 0; i < 3; i++)
            {
                const float fall = 20, time = .9f;
                Beat();
                Vector2 to = ToTarget + Vector2.right * (i - 1) * 2.2f;
                var bomb = Shoot("fx_bomb", Position + Vector2.up, new Vector2(to.x / time, (to.y - 1) / time + fall * time / 2), Vector2.one * .7f);
                bomb.Fall = fall;
                bomb.Blast = 1.4f;
                bomb.Spin = 300;
                yield return new WaitForSeconds(.18f);
            }
            yield return Recover(.7f);
        }
    }
}

/// 발밑에서 솟는 마법을 건다.
public class Caster : Enemy
{
    protected override IEnumerator Brain()
    {
        while (true)
        {
            for (float t = Random.Range(1f, 1.6f); t > 0; t -= Time.fixedDeltaTime)
            {
                Face();
                Move = Vector2.right * (Mathf.Abs(ToTarget.x) < 4 ? -Facing : 0) * Data.speed;
                yield return Tick;
            }
            yield return Warn(.4f, Act.Cast);
            // 시전자가 쓰러지면 마법도 멈추도록 이 몸에서 실행한다.
            for (int i = -1; i <= 1; i++) StartCoroutine(Pillar(Target.SeenAt + Vector2.right * i * 2.2f, .65f + Mathf.Abs(i) * .2f));
            yield return Recover(1.1f);
        }
    }
}

/// 떠다니며 추적하는 탄을 쏜다.
public class Floater : Enemy
{
    protected override bool Flying => true;

    protected override IEnumerator Brain()
    {
        while (true)
        {
            float side = Random.value < .5f ? -1 : 1;
            for (float t = Random.Range(1f, 1.6f); t > 0; t -= Time.fixedDeltaTime)
            {
                Face();
                Move = Vector2.ClampMagnitude(ToTarget + new Vector2(side * 6, 2.5f + Mathf.Sin(Time.time * 2)), Data.speed);
                yield return Tick;
            }
            yield return Warn(.5f, Act.Cast);
            for (int i = -1; i <= 1; i += 2)
            {
                var p = Shoot("fx_orb", Position, Quaternion.Euler(0, 0, i * 25) * ToTarget.normalized * 6, Vector2.one * .5f, .8f);
                p.Homing = 60;
                p.Life = 2.5f;
            }
            yield return Recover(.4f);
        }
    }
}

/// 사라졌다가 등 뒤에서 나타나 벤다.
public class Blinker : Enemy
{
    protected override IEnumerator Brain()
    {
        while (true)
        {
            for (float t = Random.Range(.8f, 1.5f); t > 0; t -= Time.fixedDeltaTime)
            {
                Face();
                Move = Vector2.right * (Mathf.Abs(ToTarget.x) < 4 ? -Facing : Facing) * Data.speed * .6f;
                yield return Tick;
            }
            Art.Burst(Position, Tint, 12, 4);
            Vector2 behind = Target.SeenAt + new Vector2(-Target.Facing * 1.5f, .3f);
            if (!Hits.Solid(behind)) Rb.position = behind;
            Art.Burst(behind, Tint, 12, 4);
            Sound.Play("vanish", behind, .7f);
            yield return Warn(.38f, Act.Slash);
            Vector2 at = Position + Vector2.right * Facing * 1.1f;
            Art.Flash("fx_slash", at, new Vector2(2.4f, 1.9f), Tint, .15f).GetComponent<SpriteRenderer>().flipX = Facing < 0;
            Strike(at, new Vector2(2.4f, 1.7f));
            yield return Recover(.8f);
        }
    }
}
