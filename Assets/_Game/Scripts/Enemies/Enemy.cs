using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// 적 공통: 몸체, 이동, 피격, 상태 이상, 전리품. 행동은 Brains와 Boss에 있다.
public abstract class Enemy : MonoBehaviour
{
    const float SightX = 14, SightY = 5.5f;
    const float HealthScale = 3, BossHealthScale = 5; // 몬스터와 보스의 체력 배율

    public event System.Action Killed;
    public Health Health { get; private set; }
    public MonsterData Data { get; private set; }

    protected Rigidbody2D Rb;
    protected Vector2 Move; // 땅 위에서는 x만 쓴다.
    public int Facing { get; protected set; } = -1;
    protected Color Tint;
    protected virtual bool Flying => Data.flying;
    protected virtual bool NeedsSight => true;
    protected bool Staggers => !Data.IsElite && !Data.IsBoss;

    BodyView view;
    bool warning, striking;
    // 지금 하는 공격 동작과 그 시각. 앞 동작은 다음 예고가 바로 이어질 때 휘두른 자세를 마저 보여 주는 데 쓴다.
    Dictionary<Act, Sprite[]> moves;
    Act act, lastAct;
    float warnAt, warnFor, follow, strikeAt, settleAt = -9;
    float hurtLeft, stunLeft, frozenLeft, damageScale, power;
    float burnLeft, burnDps, chillLeft, chillPower, poisonLeft, poisonDps, tick;
    int chills, poisonStacks, marks;
    Coroutine brain;

    protected World World => GameManager.Instance.World;
    protected Player Target => GameManager.Instance.Player;
    protected Vector2 Position => transform.position;
    protected Vector2 ToTarget => Target.SeenAt - Position;
    protected bool Grounded => Hits.OnFloor(Rb);
    protected float Damage => Data.damage * damageScale;

    public static Enemy Create(MonsterData data, Vector2 position, RegionData region, World world, float power)
    {
        var go = new GameObject(data.name);
        go.transform.SetParent(world.Root, false);
        go.transform.position = position;
        Enemy e = data.brain switch
        {
            "walker" => go.AddComponent<Walker>(),
            "leaper" => go.AddComponent<Leaper>(),
            "archer" => go.AddComponent<Archer>(),
            "diver" => go.AddComponent<Diver>(),
            "roller" => go.AddComponent<Roller>(),
            "brute" => go.AddComponent<Brute>(),
            "bomber" => go.AddComponent<Bomber>(),
            "caster" => go.AddComponent<Caster>(),
            "floater" => go.AddComponent<Floater>(),
            "blinker" => go.AddComponent<Blinker>(),
            _ => go.AddComponent<Boss>(),
        };
        e.Data = data;
        e.Tint = GameData.Hex(data.color);
        e.damageScale = region.damageScale * Mathf.Sqrt(power);
        e.power = power;
        e.Rb = Hits.AddBody(go, new Vector2(data.w, data.h));
        e.Health = go.AddComponent<Health>();
        e.Health.Setup(Team.Enemy, data.hp * region.hpScale * power * (data.IsBoss ? BossHealthScale : HealthScale));
        e.Health.Damaged += e.OnDamaged;
        e.Health.Died += e.OnDied;
        e.view = BodyView.Create("monster_" + data.id, go.transform, -data.h / 2, 5);
        e.moves = Moves.Load(data);
        // 정예와 보스는 불길한 기운을 두른다.
        if (data.IsBoss || data.IsElite) Fx.Light(go.transform, Vector2.zero, data.IsBoss ? 7 : 4, e.Tint * (data.IsBoss ? .45f : .7f), .14f, .15f);
        e.brain = e.StartCoroutine(e.Run());
        return e;
    }

    IEnumerator Run()
    {
        Move = Vector2.zero;
        warning = striking = false;
        settleAt = -9;
        while (NeedsSight && !SeesTarget()) yield return new WaitForSeconds(.2f);
        yield return new WaitForSeconds(Random.Range(.2f, .5f));
        yield return Brain();
    }

    bool SeesTarget() => Mathf.Abs(ToTarget.x) < SightX && Mathf.Abs(ToTarget.y) < SightY && !Hits.Wall(Position, Target.SeenAt);

    protected abstract IEnumerator Brain();

    // ───────── 행동에 쓰는 도구 ─────────

    protected static readonly WaitForFixedUpdate Tick = new();

    /// 플레이어를 돌아본다. 은신한 플레이어는 찾지 못한다.
    protected void Face()
    {
        if (!Target.Hidden) Facing = ToTarget.x >= 0 ? 1 : -1;
    }

    /// 공격 예고. 몸이 번쩍이는 동안 피할 수 있다. lead는 예고가 끝나고 실제로 때리기까지의 시간
    protected IEnumerator Warn(float seconds, Act next, float lead = 0)
    {
        follow = striking ? Mathf.Min(.14f, seconds * .5f) : 0;
        (lastAct, act, warnAt, warnFor) = (act, next, Time.time, seconds);
        Move = Vector2.zero;
        Face();
        warning = true;
        if (next == Act.Roar) Sound.Play("roar", null, 1, Data.IsBoss ? .85f : 1);
        else Sound.Play(Staggers ? "growl" : "warn", Position, 1, Mathf.Clamp(1.4f - Data.h * .18f, .7f, 1.25f)); // 큰 몸일수록 낮게 으르렁댄다.
        yield return new WaitForSeconds(seconds);
        warning = false;
        Beat(lead);
    }

    /// 때리는 순간의 자세를 처음부터 다시 보여 준다. 잇달아 던지거나 쏠 때마다 부른다.
    protected void Beat(float delay = 0)
    {
        striking = true;
        strikeAt = Time.time + delay;
        string cry = act switch
        {
            Act.Slash or Act.Upper => Staggers ? "swing" : "swing_heavy", Act.Smash => "swing_heavy", Act.Shoot => "bow", Act.Throw => "throw",
            Act.Cast => "cast", Act.Charge => "charge", Act.Leap or Act.Dive => "leap", Act.Breath => "breath", _ => null,
        };
        Sound.Play(cry, Position, .75f, Staggers ? .9f : .75f, delay);
    }

    protected IEnumerator Recover(float seconds)
    {
        Move = Vector2.zero;
        yield return new WaitForSeconds(.15f);
        striking = false;
        settleAt = Time.time;
        yield return new WaitForSeconds(seconds);
    }

    protected bool Strike(Vector2 center, Vector2 area, float multiplier = 1)
    {
        bool hit = false;
        foreach (var h in Hits.InBox(center, area, Team.Enemy)) hit |= h.Take(Target.Reduce(Damage * multiplier), Position);
        return hit;
    }

    /// 적이 먼저 쓰러져도 투사체는 남으므로 피해량을 미리 계산해 둔다.
    protected Projectile Shoot(string sprite, Vector2 from, Vector2 velocity, Vector2 size, float multiplier = 1)
    {
        float amount = Damage * multiplier;
        var target = Target;
        return Projectile.Fire(sprite, from, velocity, size, Tint, Team.Enemy, h => h.Take(target.Reduce(amount), from));
    }

    /// 바닥에 표시가 뜬 뒤 솟아오르는 공격
    protected IEnumerator Pillar(Vector2 near, float delay, float multiplier = 1)
    {
        float amount = Damage * multiplier;
        var target = Target;
        var at = new Vector2(near.x, Hits.FloorBelow(near + Vector2.up));
        Art.Flash("fx_circle", at + Vector2.up * .15f, new Vector2(1.8f, .6f), Tint, delay, 1.1f);
        yield return new WaitForSeconds(delay);
        Sound.Play("pillar", at, .8f);
        Art.Flash("fx_pillar", at + Vector2.up * 1.5f, new Vector2(1.4f, 3), Tint, .35f, 1.05f);
        Fx.Sparks(at, Vector2.up, Tint, 8, 11, 30);
        Fx.Blink(at + Vector2.up, 4, Tint, .3f);
        foreach (var h in Hits.InBox(at + Vector2.up * 1.4f, new Vector2(1.2f, 2.8f), Team.Enemy)) h.Take(target.Reduce(amount), at);
    }

    // ───────── 상태 이상 ─────────

    public void Ignite(float dps, float seconds)
    {
        burnDps = burnLeft > 0 ? Mathf.Max(burnDps, dps) : dps;
        burnLeft = seconds;
    }

    /// 거듭 걸면 다섯 번째에 얼어붙는다. 정예와 보스는 얼지 않는다.
    public void Chill(float power, float seconds)
    {
        chillPower = power * (Staggers ? 1 : .5f);
        chillLeft = seconds;
        if (++chills < 5) return;
        chills = 0;
        if (!Staggers) return;
        frozenLeft = 1.2f;
        Sound.Play("freeze", Position);
        Art.Burst(Position, new Color(.6f, .95f, 1), 10, 4);
    }

    public void Poison(float dpsPerStack, int maxStacks, float seconds)
    {
        poisonDps = poisonLeft > 0 ? Mathf.Max(poisonDps, dpsPerStack) : dpsPerStack;
        poisonStacks = Mathf.Min(maxStacks, (poisonLeft > 0 ? poisonStacks : 0) + 1);
        poisonLeft = seconds;
    }

    public bool Mark(int needed)
    {
        if (++marks < needed) return false;
        marks = 0;
        return true;
    }

    // ───────── 움직임과 표현 ─────────

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        stunLeft -= dt;
        frozenLeft -= dt;
        bool lost = Target.Hidden && !warning && !striking; // 플레이어를 놓치면 제자리에 멈춘다.
        float pace = frozenLeft > 0 || lost ? 0 : chillLeft > 0 ? 1 - chillPower : 1;
        var v = Rb.linearVelocity;
        if (Flying)
        {
            Rb.linearVelocity = stunLeft > 0 ? Vector2.MoveTowards(v, Vector2.zero, 30 * dt) : Move * pace;
            return;
        }
        bool grounded = Grounded;
        v.y = grounded ? -1 : Mathf.Max(v.y - 45 * dt, -22);
        v.x = stunLeft > 0 ? Mathf.MoveTowards(v.x, 0, 40 * dt) : Move.x * pace;
        if (grounded && Move.x != 0 && Cliff(Mathf.Sign(Move.x))) v.x = 0; // 낭떠러지 앞에서 멈춘다.
        if (grounded && Move.x != 0 && stunLeft <= 0 && pace > 0 && Blocked(Mathf.Sign(Move.x))) v.y = 15.5f; // 턱을 뛰어넘는다.
        Rb.linearVelocity = v;
    }

    bool Cliff(float side) => !Physics2D.Raycast(Position + Vector2.right * side * (Data.w / 2 + .4f), Vector2.down, Data.h / 2 + 4.5f, Hits.GroundMask);

    bool Blocked(float side) => Hits.Solid(Position + new Vector2(side * (Data.w / 2 + .3f), -Data.h / 2 + .4f));

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt == 0) return;
        hurtLeft -= dt;
        chillLeft -= dt;
        view.transform.localScale = new Vector3(Facing, 1, 1);

        bool acting = warning || striking || Time.time - settleAt < .24f;
        if (stunLeft > 0 || hurtLeft > 0 && (Staggers || !acting)) view.Show(Art.Hurt); // 정예와 보스는 맞아도 공격 동작이 끊기지 않는다.
        else if (frozenLeft > 0) { }
        else if (acting) ShowAttack();
        else if (Move.sqrMagnitude > .1f || Flying) view.Run(Data.speed);
        else view.Idle();

        Color c = power > 1 ? new Color(1, .82f, .8f) : Color.white; // 깊은 곳의 강한 개체는 붉은 기가 돈다.
        if (hurtLeft > 0) c = new Color(1, .5f, .5f);
        else if (warning && Mathf.Repeat(Time.time, .14f) < .07f) c = Color.Lerp(Tint, Color.white, .3f) * 1.6f;
        else if (frozenLeft > 0) c = new Color(.45f, .85f, 1);
        else if (chillLeft > 0) c = new Color(.7f, .9f, 1);
        else if (burnLeft > 0) c = new Color(1, .75f, .55f);
        else if (poisonLeft > 0) c = new Color(.75f, 1, .6f);
        c.a = 1;
        view.Skin.color = c;
        if (World.InVoid(Position)) { FallOut(); return; }
        TickDamage(dt);
    }

    // 떨어진 적은 전리품 없이 사라지지만 출구 봉인에는 처치로 센다.
    void FallOut()
    {
        World.Enemies.Remove(this);
        World.Kills++;
        Killed?.Invoke();
        Destroy(gameObject);
    }

    void ShowAttack()
    {
        float now = Time.time;
        var (move, frame) = (act, 0);
        if (warning)
        {
            float t = now - warnAt;
            if (t < follow) (move, frame) = (lastAct, Moves.Hit + (t < follow / 2 ? 1 : 2));
            else frame = Moves.Windup((t - follow) / (warnFor - follow));
        }
        else if (striking)
        {
            frame = Moves.Strike(act, now - strikeAt);
            // 뛰는 공격은 시간이 아니라 몸의 움직임을 따른다: 솟구침, 낙하, 착지
            if (act == Act.Leap) frame = now - strikeAt > .06f && Grounded ? Moves.Hit + 2 : Rb.linearVelocity.y > -1 ? Moves.Hit : Moves.Hit + 1;
        }
        else frame = Moves.Settle + (now - settleAt < .11f ? 0 : 1);
        view.Show(moves[move][frame]);
    }

    void TickDamage(float dt)
    {
        burnLeft -= dt;
        poisonLeft -= dt;
        if ((tick += dt) < .5f) return;
        tick = 0;
        if (burnLeft > 0) Dot(burnDps * .5f, new Color(1, .55f, .2f));
        if (poisonLeft > 0) Dot(poisonDps * poisonStacks * .5f, new Color(.55f, .95f, .3f));
    }

    void Dot(float amount, Color color)
    {
        Art.Burst(Position, color, 2, 2);
        Health.Take(amount, Position, false, false, color);
    }

    void OnDamaged(float amount, Vector2 from, bool stagger)
    {
        hurtLeft = .08f;
        if (!stagger || !Staggers || Health.IsDead) return;
        stunLeft = .2f;
        Rb.linearVelocity = new Vector2(Position.x < from.x ? -5 : 5, Flying ? 1.5f : 3);
        StopCoroutine(brain);
        brain = StartCoroutine(Run());
    }

    void OnDied()
    {
        Fx.Soul(Position, new Vector2(Data.w, Data.h), Tint, Data.IsBoss);
        Drops.FromMonster(Data, Position, power);
        Killed?.Invoke();
        World.Enemies.Remove(this);
        GameManager.Instance.EnemyDied(this);
        Destroy(gameObject);
    }
}
