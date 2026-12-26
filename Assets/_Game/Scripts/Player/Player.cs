using System.Collections;
using UnityEngine;

/// 이동, 점프, 대시, 피격과 자원. 공격은 PlayerCombat이 맡는다.
public class Player : MonoBehaviour
{
    const float Gravity = 45, JumpSpeed = 18.7f, AirJumpSpeed = 17.05f, MaxFall = 22, BaseSpeed = 7.5f;
    const float CoyoteTime = .1f, JumpBuffer = .12f;
    const float ClimbSpeed = 6.5f, HalfHeight = .8f;
    const float DashSpeed = 21, DashTime = .17f, DashCooldown = .8f;
    const float BaseHealth = 100, BaseMana = 100, BaseManaRegen = 6;

    public RunState Run { get; private set; }
    public Stats Stats { get; private set; }
    public SkinData SkinData { get; private set; }
    public Health Health { get; private set; }
    public PlayerCombat Combat { get; private set; }
    public int Facing { get; private set; } = 1;
    public float Mana { get; private set; } = BaseMana;
    public float MaxMana => BaseMana + Stats["mana"];
    public HeroRig Rig { get; private set; }

    Rigidbody2D rb;
    BoxCollider2D body;
    BodyView view;
    float coyote, buffer, dashLeft, dashReady, safeLeft, hiddenLeft, stepLeft, heartLeft, knockLeft, lungeLeft, lungeSpeed, slowLeft;
    bool grounded, airJumped; // airJumped: 공중 점프는 바닥이나 사다리에 다시 설 때까지 한 번뿐이다.
    float squash;
    Ladder ladder; // 붙잡고 있는 사다리
    Vector2 safeSpot; // 낭떠러지에서 떨어지면 돌아올 자리

    public static Player Create(RunState run)
    {
        var go = new GameObject("Player");
        var p = go.AddComponent<Player>();
        p.Run = run;
        p.SkinData = GameData.Skin(run.Skin);
        p.rb = Hits.AddBody(go, new Vector2(.7f, 1.6f));
        p.body = go.GetComponent<BoxCollider2D>();
        p.Health = go.AddComponent<Health>();
        p.Health.Setup(Team.Player, BaseHealth);
        p.Health.Damaged += p.OnDamaged;
        p.Health.Died += p.OnDied;
        p.view = BodyView.Create($"hero_{run.Skin}_body", go.transform, -.8f, 10, Art.HeroFrameCount);
        p.Rig = HeroRig.Create(p.view, run.Skin);
        Fx.Light(go.transform, Vector2.up * .3f, 8.5f, new Color(1.05f, 1, 1.12f), 0, .04f);
        p.Combat = go.AddComponent<PlayerCombat>();
        p.Combat.Owner = p;
        p.Refresh();
        p.Health.Current = p.Health.Max;
        p.Mana = p.MaxMana;
        return p;
    }

    /// 장비가 바뀔 때마다 능력치를 다시 계산한다.
    public void Refresh()
    {
        Stats = Stats.Of(Run);
        float ratio = Health.Current / Health.Max;
        Health.Max = BaseHealth + Stats["hp"];
        if (!Health.IsDead) Health.Current = Mathf.Max(1, Health.Max * ratio);
        Mana = Mathf.Min(Mana, MaxMana);
        Combat.WeaponChanged();
    }

    public void Place(Vector2 position, float safe = 1)
    {
        rb.position = position;
        transform.position = position;
        rb.linearVelocity = Vector2.zero;
        Facing = 1;
        dashLeft = lungeLeft = 0;
        airJumped = false;
        LetGo();
        safeLeft = 0;
        Protect(safe);
        safeSpot = position;
    }

    public void Face(int direction) => Facing = direction;
    public bool Hidden => hiddenLeft > 0;
    /// 적이 알고 있는 위치. 은신하면 사라지기 직전의 자리로 남는다.
    public Vector2 SeenAt => Hidden ? lastSeen : (Vector2)transform.position;
    Vector2 lastSeen;

    /// 은신. 그동안 적은 돌아보거나 따라오지 못한다.
    public void Hide(float seconds)
    {
        lastSeen = SeenAt;
        hiddenLeft = Mathf.Max(hiddenLeft, seconds);
    }

    public void Protect(float seconds)
    {
        safeLeft = Mathf.Max(safeLeft, seconds);
        Health.Invulnerable = true; // 다음 프레임을 기다리지 않고 바로 보호한다.
    }
    public void Slow(float seconds) => slowLeft = Mathf.Max(slowLeft, seconds);

    /// 공격이나 스킬로 앞으로 파고든다.
    public void Lunge(float speed, float seconds)
    {
        lungeSpeed = speed;
        lungeLeft = seconds;
    }

    public bool SpendMana(float amount)
    {
        if (Mana < amount) return false;
        Mana -= amount;
        return true;
    }

    public void OnKill()
    {
        Run.Kills++;
        if (SkinData.passive == "manaflow") Mana = Mathf.Min(MaxMana, Mana + 12);
    }

    /// 방어력과 별개로 패시브가 줄여 주는 피해의 비율. 0.25면 25% 덜 받는다.
    public float Reduction => SkinData.passive == "bulwark" && Health.Current <= Health.Max * .4f ? .25f : 0;

    /// 받는 피해 = 적의 피해 - 방어력. 방어력이 아무리 높아도 1은 받는다.
    public float Reduce(float damage) => Mathf.Max(1, (damage - Stats["def"]) * (1 - Reduction));
    public float ManaRegen => BaseManaRegen + Stats["manaregen"];
    public float DashSaving => Mathf.Min(.6f, Stats["dodge"]);

    void Update()
    {
        if (Health.IsDead) { view.Show(Art.Hurt); return; }
        if (Time.timeScale == 0) return;
        float dt = Time.deltaTime;
        dashReady -= dt;
        safeLeft -= dt;
        hiddenLeft -= dt;
        slowLeft -= dt;
        buffer -= dt;
        Mana = Mathf.Min(MaxMana, Mana + ManaRegen * dt);
        Health.Invulnerable = safeLeft > 0 || dashLeft > 0;

        float move = GameInput.Move;
        if (move != 0 && dashLeft <= 0 && lungeLeft <= 0 && !Combat.Swinging && Combat.Pull <= 0) Facing = move > 0 ? 1 : -1;
        if (GameInput.JumpPressed)
        {
            if (GameInput.Down && grounded) StartCoroutine(DropDown());
            else buffer = JumpBuffer;
        }
        if (GameInput.DashPressed && dashReady <= 0)
        {
            if (move != 0) Facing = move > 0 ? 1 : -1;
            dashLeft = DashTime;
            dashReady = DashCooldown * (1 - DashSaving);
            Health.Invulnerable = true;
            Art.Burst(transform.position + Vector3.down * .6f, new Color(.7f, .75f, .9f), 5, 3);
            Sound.Play("dash");
        }
        if (GameInput.PotionPressed && Health.Current < Health.Max && Run.Spend("potion", 1))
        {
            Sound.Play("potion");
            Health.Heal(Health.Max * .4f);
            Art.Burst(transform.position, new Color(1, .3f, .4f), 12, 4);
        }
        Animate(move);
        Footsteps(move, dt);
    }

    /// 발소리, 사다리 소리, 체력이 얼마 없을 때의 심장 소리
    void Footsteps(float move, float dt)
    {
        bool climbing = ladder != null && (GameInput.Up || GameInput.Down);
        bool walking = grounded && move != 0 && dashLeft <= 0 && !Combat.Swinging;
        stepLeft = climbing || walking ? stepLeft - dt : .08f;
        if (stepLeft <= 0)
        {
            stepLeft = climbing ? .22f : slowLeft > 0 ? .42f : .27f;
            Sound.Play(climbing ? "ladder" : "step");
        }
        heartLeft -= dt;
        if (Health.Current > Health.Max * .25f || heartLeft > 0) return;
        heartLeft = .95f;
        Sound.Play("heart");
    }

    void Animate(float move)
    {
        Rig.Climbing = ladder != null;
        Pose();
        if (ladder != null) view.Show(GameInput.Up || GameInput.Down ? Art.Jump + (int)Mathf.Repeat(Time.time * 6, 2) : Art.Jump);
        else if (dashLeft > 0) view.Show(Art.Run + 1);
        else if (Combat.Swinging) view.Show(Rig.Body(grounded));
        else if (!grounded) view.Show(rb.linearVelocity.y > 0 ? Art.Jump : Art.Fall);
        else if (move != 0) view.Run(8);
        else if (Combat.Pull > 0) view.Show(Art.Windup);
        else view.Idle();
        if (Hidden) { view.Skin.color = new Color(.55f, .45f, .8f, .35f); return; }
        float alpha = dashLeft > 0 ? .6f : safeLeft > 0 && Mathf.Repeat(Time.time, .16f) < .08f ? .4f : 1;
        view.Skin.color = slowLeft > 0 ? new Color(.7f, .8f, 1, alpha) : new Color(1, 1, 1, alpha);
    }

    /// 진행 방향으로 기울기, 뜨고 내릴 때의 늘어남과 눌림. 그림만 움직이고 충돌 크기는 그대로다.
    void Pose()
    {
        float dt = Time.deltaTime;
        squash = Mathf.MoveTowards(squash, 0, dt * 7);
        bool air = !grounded && ladder == null && dashLeft <= 0;
        var v = rb.linearVelocity;
        float angle = air ? Mathf.Clamp(-v.x * v.y * .06f, -8, 8) : 0;
        float stretch = air ? Mathf.Clamp(Mathf.Abs(v.y) * .006f, 0, .1f) : -.16f * squash;
        view.transform.localRotation = Quaternion.Euler(0, 0, angle);
        view.transform.localScale = new Vector3(Facing * (1 - stretch * .7f), 1 + stretch, 1);
    }

    float fallSpeed; // 바로 앞 물리 프레임의 세로 속도

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        var v = rb.linearVelocity;
        bool wasGrounded = grounded;
        grounded = Hits.OnFloor(rb);
        if (grounded)
        {
            airJumped = false;
            if (!wasGrounded)
            {
                squash = 1;
                if (fallSpeed < -7) Sound.Play("land", null, Mathf.InverseLerp(-4, -20, fallSpeed));
            }
        }
        fallSpeed = v.y;
        coyote = grounded ? CoyoteTime : coyote - dt;
        if (grounded && OnSolidGround()) safeSpot = rb.position;
        if (GameManager.Instance.World.InVoid(rb.position)) FallOut();
        if (Health.IsDead) { rb.linearVelocity = new Vector2(0, Fall(v.y, dt)); return; }

        if (Climb(dt)) return;
        if (dashLeft > 0)
        {
            dashLeft -= dt;
            rb.linearVelocity = new Vector2(Facing * DashSpeed, 0);
            return;
        }
        knockLeft -= dt;
        if (lungeLeft > 0)
        {
            lungeLeft -= dt;
            v.x = Facing * lungeSpeed;
        }
        else if (knockLeft <= 0)
        {
            float speed = GameInput.Move * BaseSpeed * (1 + Stats["move"]) * (slowLeft > 0 ? .55f : 1);
            if (Combat.Swinging && grounded) speed *= .45f;
            v.x = Mathf.MoveTowards(v.x, speed, (grounded ? 110 : 75) * dt);
        }
        v.y = Fall(v.y, dt);
        if (v.y > 0 && !GameInput.JumpHeld && knockLeft <= 0) v.y -= Gravity * 1.2f * dt; // 짧게 누르면 낮게 뛴다.
        if (buffer > 0 && coyote > 0)
        {
            v.y = JumpSpeed;
            Sound.Play("jump");
            buffer = coyote = 0;
        }
        else if (buffer > 0 && !grounded && !airJumped) v.y = AirJump();
        rb.linearVelocity = v;
        ClimbStair();
    }

    float AirJump()
    {
        airJumped = true;
        buffer = 0;
        Sound.Play("airjump");
        Vector2 feet = rb.position + Vector2.down * HalfHeight;
        Art.Flash("fx_circle", feet, new Vector2(1.8f, .6f), new Color(.75f, .85f, 1, .9f), .25f, 1.6f);
        Art.Burst(feet, new Color(.75f, .85f, 1), 7, 4);
        return AirJumpSpeed;
    }

    /// 사다리에 붙어 있는 동안은 지형과 부딪치지 않고 사다리 축을 따라서만 움직인다.
    bool Climb(float dt)
    {
        float feet = rb.position.y - HalfHeight;
        int direction = (GameInput.Up ? 1 : 0) - (GameInput.Down ? 1 : 0);
        if (ladder == null)
        {
            if (direction == 0 || dashLeft > 0 || knockLeft > 0 || Combat.Swinging || buffer > 0) return false;
            var near = Ladder.Near(rb.position.x, feet);
            if (near == null || direction > 0 && feet > near.Top - .4f || direction < 0 && feet < near.Bottom + .2f) return false;
            if (direction < 0 && Hits.Solid(new Vector2(near.X, feet - .5f))) return false; // 금이 간 바닥에 막혀 있다.
            ladder = near;
            airJumped = false;
            body.isTrigger = true; // 밟고 있던 발판까지 확실히 통과한다.
        }
        if (buffer > 0 || dashLeft > 0 || knockLeft > 0)
        {
            bool jump = buffer > 0;
            LetGo();
            if (jump) coyote = CoyoteTime;
            return false;
        }
        float y = feet + direction * ClimbSpeed * dt;
        if (direction > 0 && Hits.Solid(new Vector2(ladder.X, feet + HalfHeight * 2 + .2f))) y = feet;
        bool end = y >= ladder.Top || y <= ladder.Bottom;
        y = Mathf.Clamp(y, ladder.Bottom, ladder.Top);
        rb.linearVelocity = Vector2.zero;
        rb.position = new Vector2(ladder.X, y + HalfHeight + (end ? .02f : 0));
        if (end) LetGo();
        return true;
    }

    void LetGo()
    {
        ladder = null;
        body.isTrigger = false;
    }

    /// 위 키를 누른 채 걸으면 계단에 오르고, 계단 위에서는 걷기만 해도 계속 오른다.
    void ClimbStair()
    {
        float move = GameInput.Move;
        if (!grounded || move == 0) return;
        Vector2 feet = rb.position + Vector2.down * HalfHeight;
        bool onStair = IsStair(feet + Vector2.down * .2f);
        if (!GameInput.Up && !onStair) return;
        Vector2 next = feet + new Vector2(Mathf.Sign(move) * .6f, .75f);
        bool ledge = onStair && Hits.Solid(next) && !Hits.Solid(next + Vector2.up * .5f) && !Hits.Solid(next + Vector2.up * 1.8f); // 계단 끝에서 바닥으로
        if (ledge || IsStair(next)) rb.position += new Vector2(Mathf.Sign(move) * .15f, 1.03f);
    }

    static bool IsStair(Vector2 at)
    {
        foreach (var c in Physics2D.OverlapPointAll(at, Hits.GroundMask)) if (c.TryGetComponent<Stair>(out _)) return true;
        return false;
    }

    float Fall(float y, float dt) => grounded && y <= 0 ? -1 : Mathf.Max(y - Gravity * dt, -MaxFall);

    bool OnSolidGround()
    {
        Vector2 foot = rb.position + Vector2.down;
        return Hits.Solid(foot + Vector2.left * .8f) && Hits.Solid(foot + Vector2.right * .8f);
    }

    void FallOut()
    {
        int facing = Facing;
        Place(safeSpot);
        Facing = facing;
        Health.Invulnerable = false;
        Health.Take(Health.Max * .15f, safeSpot, false, false);
        rb.linearVelocity = Vector2.zero;
    }

    IEnumerator DropDown()
    {
        var below = Physics2D.OverlapBox((Vector2)transform.position + Vector2.down * .9f, new Vector2(.6f, .3f), 0, Hits.GroundMask);
        if (below == null || !below.usedByEffector) yield break;
        Physics2D.IgnoreCollision(body, below, true);
        yield return new WaitForSeconds(.35f);
        if (below != null) Physics2D.IgnoreCollision(body, below, false);
    }

    void OnDamaged(float amount, Vector2 from, bool stagger)
    {
        safeLeft = .7f;
        Sound.Play("hurt");
        knockLeft = .15f;
        lungeLeft = 0;
        Health.Invulnerable = true;
        rb.linearVelocity = new Vector2(transform.position.x < from.x ? -7 : 7, 6);
        Art.Burst(transform.position, new Color(.8f, .1f, .15f), 8, 6);
        GameManager.Instance.View.Shake(.3f);
        GameManager.Instance.HitStop(.06f);
    }

    void OnDied() => GameManager.Instance.PlayerDied();
}
