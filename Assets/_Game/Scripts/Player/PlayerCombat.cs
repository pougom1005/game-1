using System.Collections;
using System.Linq;
using UnityEngine;

/// 무기 종류마다 다른 기본 공격과 고유 스킬.
public class PlayerCombat : MonoBehaviour
{
    const float ComboWindow = .5f;

    public Player Owner;
    public Equipment Weapon => Owner.Run.Weapon;
    public WeaponData Data => Weapon.Weapon;
    public float SkillLeft { get; private set; }
    public bool Swinging => swingLeft > 0;
    public bool Striking { get; private set; }
    public float Pull { get; private set; } // 활시위를 당긴 정도. 0에서 1
    /// 무기와 타격 효과의 색. 룬이 여러 개면 차례로 바뀐다.
    public Color Tint => Weapon.Runes.Count == 0 ? Data.kind == "magic" ? new Color(.6f, .42f, 1) : new Color(.56f, .72f, 1) : GameData.Hex(Weapon.Runes[(int)(Time.time * 1.5f) % Weapon.Runes.Count].data.color);

    int Grade => Weapon.Grade;
    float swingLeft, comboLeft, skillAsked;
    int combo;
    SpriteRenderer gauge;
    HeroRig Rig => Owner.Rig;
    SpriteRenderer Glow => Rig.Glow;

    Vector2 At => transform.position;
    Vector2 Forward => Vector2.right * Owner.Facing;

    /// 손에 든 무기 그림을 바꾼다. 룬이 있으면 날이 룬 색으로 빛난다.
    public void WeaponChanged()
    {
        Rig.Equip(Data);
        Glow.enabled = Weapon.Runes.Count > 0;
        Glow.color = Tint;
        SkillLeft = Mathf.Max(SkillLeft, 0);
        Release();
    }

    void Update()
    {
        if (Owner.Health.IsDead) { Release(); return; }
        if (Time.timeScale == 0) return;
        float dt = Time.deltaTime;
        swingLeft -= dt;
        comboLeft -= dt;
        SkillLeft -= dt;
        skillAsked = GameInput.SkillPressed ? 1 : skillAsked - dt;
        if (swingLeft <= 0) { Striking = false; Rig.Relax(); }
        if (Glow.enabled)
        {
            Glow.color = new Color(Tint.r, Tint.g, Tint.b, .65f + .35f * Mathf.Sin(Time.time * 6));
            if (Random.value < dt * 6) Art.Burst((Vector2)Rig.Grip.position + (Vector2)Rig.Grip.up * Random.Range(.3f, 1.2f), Tint, 1, 1);
        }
        // 공격 중에 누른 스킬은 기억했다가 그 공격이 끝나자마자 쓴다.
        if (skillAsked > 0 && SkillLeft <= 0 && swingLeft <= 0) { skillAsked = 0; Cast(); }
        if (Data.charge > 0) Draw(dt);
        else if (GameInput.AttackHeld && swingLeft <= 0) StartCoroutine(Attack());
    }

    // ───────── 힘 모으기 ─────────

    /// 몸에서 마우스 커서를 향한 방향
    Vector2 Aim
    {
        get
        {
            Vector2 to = GameInput.Pointer(At + Forward) - (At + Vector2.up * .1f);
            return to.magnitude < .3f ? Forward : to.normalized;
        }
    }

    /// 근접 공격 방향. 커서가 있는 쪽을 위, 아래, 왼쪽, 오른쪽 가운데 하나로 고른다.
    Vector2 Side
    {
        get
        {
            var aim = Aim;
            if (Mathf.Abs(aim.y) > Mathf.Abs(aim.x)) return aim.y > 0 ? Vector2.up : Vector2.down;
            return aim.x < 0 ? Vector2.left : Vector2.right;
        }
    }

    /// 바라보는 쪽을 앞으로 한 조준 방향
    Vector2 Ahead => new(Mathf.Abs(Aim.x), Aim.y);

    /// 누르고 있는 동안 시위를 당기고, 놓으면 쏜다.
    void Draw(float dt)
    {
        if (swingLeft > 0) return;
        if (!GameInput.AttackHeld)
        {
            if (Pull > 0) StartCoroutine(Attack());
            return;
        }
        Owner.Face(Aim.x < 0 ? -1 : 1);
        if (Pull <= 0) Sound.Play("draw", null, 1, .5f / Mathf.Max(.3f, Data.charge));
        bool wasFull = Pull >= 1;
        Pull = Mathf.Min(1, Pull + dt * (1 + Owner.Stats["aspd"]) / Data.charge);
        bool full = Pull >= 1;
        Rig.Point(Ahead + (Pull >= 1 ? Random.insideUnitCircle * .03f : Vector2.zero), Pull, 0); // 다 당기면 팽팽하게 떨린다.
        if (full && !wasFull)
        {
            Sound.Play("ready");
            Art.Flash("fx_circle", At + Forward * .5f, Vector2.one * 2.2f, Tint, .25f, .4f);
            Art.Burst(At + Forward * .6f, Tint, 10, 4);
        }
        if (gauge == null) gauge = Art.Draw("fx_pixel", transform, Vector2.zero, 21);
        gauge.enabled = Pull > .12f; // 짧게 쏠 때는 보이지 않는다.
        gauge.transform.localPosition = new Vector3(0, 1.25f, 0);
        var unit = gauge.sprite.bounds.size;
        gauge.transform.localScale = new Vector3(1.2f * Pull / unit.x, .12f / unit.y, 1);
        gauge.color = full && Mathf.Repeat(Time.time, .2f) < .1f ? Color.white : full ? new Color(1, .8f, .3f) : new Color(.75f, .75f, .8f);
    }

    void Release()
    {
        Pull = 0;
        if (gauge != null) gauge.enabled = false;
    }

    // ───────── 피해 ─────────

    // 능력치 창도 이 값을 그대로 보여 준다.
    public float AttackPower => Weapon.Power * (1 + Owner.Stats["atk"]);
    public float CritChance => Mathf.Min(1, .05f + Owner.Stats["crit"]);
    public float CritDamage => 1.5f + Owner.Stats["critdmg"];

    /// 무기 종류와 새긴 룬의 속성 보너스를 합친 배율
    public float DamageDealt
    {
        get
        {
            float element = 1;
            foreach (var (rune, _) in Weapon.Runes) if (rune.element != "") element += Owner.Stats[rune.element];
            return (1 + Owner.Stats[Data.kind]) * element;
        }
    }

    public float Leech => Owner.Stats["leech"];

    /// 적이 등을 돌린 쪽에 서 있는지
    bool Behind(Enemy enemy) => (At.x - enemy.transform.position.x) * enemy.Facing < 0;

    /// 무기 피해를 계산해 입힌다. proc이 참이면 룬 효과도 일어난다.
    public bool Deal(Health target, float multiplier, bool proc = true, bool sureCrit = false)
    {
        if (target == null) return false;
        float damage = AttackPower * DamageDealt * multiplier;
        bool crit = sureCrit || Random.value < CritChance;
        if (crit) damage *= CritDamage;
        target.TryGetComponent(out Enemy enemy);
        bool back = enemy != null && Owner.SkinData.passive == "shadowstep" && Behind(enemy);
        if (back) damage *= 3;
        if (!target.Take(damage * Random.Range(.92f, 1.08f), At, crit)) return false;
        if (target.Team == Team.Object) return true;
        Sound.Play(crit || back ? "crit" : "hit", target.transform.position, crit || back ? .9f : .8f, multiplier >= 1.6f ? .85f : 1);

        Fx.Hit(target.transform.position, (Vector2)target.transform.position - At, Tint, crit || back || multiplier >= 1.6f);
        float leech = Leech;
        if (leech > 0) Owner.Health.Heal(damage * leech, false);
        if (proc && enemy != null) RuneEffects.OnHit(this, enemy, damage);
        return true;
    }

    // ───────── 기본 공격 ─────────

    IEnumerator Attack()
    {
        combo = comboLeft > 0 ? (combo + 1) % Data.combo : 0;
        bool last = combo == Data.combo - 1;
        float time = Data.interval / (1 + Owner.Stats["aspd"]) * (last && Data.combo > 1 ? 1.35f : 1);
        swingLeft = time;
        comboLeft = time + ComboWindow;
        // 덜 당긴 화살은 최대 두 배까지만 강해지고, 끝까지 당겨야 제 위력이 난다.
        bool full = Data.charge > 0 && Pull >= 1;
        float bonus = full ? Data.chargePower : 1 + Pull;
        Release();
        Owner.Face(Aim.x < 0 ? -1 : 1);
        var side = Side;
        // 위아래로 칠 때는 앞으로 파고들지 않는다.
        if (Data.kind == "melee" && side.y == 0 && Data.motion is ("slash" or "stab")) Owner.Lunge(4, .05f);

        var weapon = Weapon;
        float windup = time * (Data.motion == "heavy" ? .42f : .18f);
        // 날이 몸 앞을 지날 때 피해가 들어가도록 휘두름은 판정보다 조금 먼저 시작한다.
        float lead = Data.motion == "shoot" ? 0 : Mathf.Min(windup * .5f, .05f);
        float strike = Mathf.Min((time - windup) * .7f, Data.motion == "heavy" ? .22f : .16f);
        StartCoroutine(Motion(windup - lead, strike, time, side, last && Data.combo > 2));
        yield return new WaitForSeconds(windup);
        if (Owner.Health.IsDead || Weapon != weapon) yield break;

        switch (Data.kind)
        {
            case "melee":
                Sound.Play(Data.motion switch { "heavy" => "swing_heavy", "slash" => "swing", _ => "stab" }, null, 1, last ? .85f : 1 + combo * .05f);
                Melee(last, side, bonus);
                break;
            default: Shoot(bonus, full); break;
        }
    }

    /// 준비, 휘두름, 거둠을 한 흐름으로 잇는다. 피해 판정과는 따로 움직인다.
    IEnumerator Motion(float windup, float strike, float total, Vector2 side, bool last)
    {
        int mine = ++motion;
        var weapon = Weapon;
        bool shoot = Data.motion == "shoot";
        if (!shoot) Rig.Begin(side, combo % 2 == 1, last, Tint);
        for (float t = 0; t < total; t += Time.deltaTime)
        {
            if (mine != motion || Weapon != weapon || Owner.Health.IsDead || swingLeft <= 0) yield break;
            float s = t < windup ? t / windup - 1 : t < windup + strike ? (t - windup) / strike : 1 + (t - windup - strike) / (total - windup - strike);
            if (s >= 0) Striking = true;
            if (shoot) Rig.Point(Ahead, 0, Mathf.Sin(Mathf.Clamp01(s) * Mathf.PI) * .16f, Data.id == "crossbow" ? Mathf.Clamp01((s - 1) * 1.1f) : 0);
            else Rig.Swing(s, Ahead);
            yield return null;
        }
    }
    int motion;

    void Melee(bool last, Vector2 side, float bonus)
    {
        bool vertical = side.y != 0;
        float grow = last ? 1.25f : 1;
        var size = new Vector2(Data.reach, Data.height) * grow;
        Vector2 center = At + (vertical ? side * (.6f + size.x / 2) : side * (.2f + size.x / 2) + Vector2.up * .1f);
        bool line = Data.motion is "stab" or "thrust";
        // 베는 무기의 궤적은 날을 따라 HeroRig가 그린다.
        if (line)
        {
            var fx = Art.Flash("fx_stab", center, new Vector2(size.x, size.y * .6f), Tint, .1f, 1.1f, side.y * 90);
            if (side.x < 0) fx.GetComponent<SpriteRenderer>().flipX = true;
        }

        float multiplier = (last ? 1.6f : 1) * bonus;
        bool any = false;
        foreach (var h in Hits.InBox(center, vertical ? new Vector2(size.y, size.x) : size, Team.Player))
            any |= Deal(h, multiplier);
        RuneEffects.OnSwing(this, center, side, last);
        // 영웅 등급부터 검의 마지막 일격이 작은 검기를 남긴다.
        if (last && Data.id == "sword" && Grade >= 3)
            Projectile.Fire("fx_wave", At + side, side * 15, new Vector2(1, 1.4f), Tint, Team.Player, h => Deal(h, .6f, false)).Life = .5f;
        if (last && Data.id == "greatsword") GameManager.Instance.View.Shake(.2f);
        if (!any) return;
        GameManager.Instance.HitStop(last || Data.motion == "heavy" ? .07f : .03f);
        GameManager.Instance.View.Shake(last ? .16f : .06f);
    }

    void Shoot(float bonus, bool full)
    {
        Vector2 aim = Aim, from = At + Vector2.up * .1f + aim * .7f;
        Owner.Face(aim.x < 0 ? -1 : 1);
        if (Data.motion != "book") Fx.Muzzle(from, aim, Tint, full ? 2.2f : 1.1f);
        Sound.Play(Data.motion switch { "cast" => "magic", "book" => "magic_page", _ => Data.id == "crossbow" ? "crossbow" : "bow" }, null, 1, full ? .82f : 1);
        switch (Data.motion)
        {
            case "shoot":
                Arrow(from, aim, bonus, Data.id == "crossbow", full);
                if (!full) break;
                Owner.Lunge(-5, .06f);
                GameManager.Instance.View.Shake(.2f);
                break;
            case "cast":
                var orb = Projectile.Fire("fx_orb", from, aim * 11, Vector2.one * .6f, Tint, Team.Player, h => Deal(h, bonus));
                orb.Homing = 160 + Grade * 25;
                orb.Life = Data.reach / 11;
                break;
            case "book":
                Bolt(At + new Vector2(-Owner.Facing * .5f, 1.6f), bonus, aim);
                break;
        }
        RuneEffects.OnSwing(this, from, aim, true);
    }

    void Arrow(Vector2 from, Vector2 direction, float multiplier, bool bolt, bool full = false)
    {
        float speed = bolt ? 26 : full ? 32 : 20;
        var p = Projectile.Fire(bolt ? "fx_bolt" : "fx_arrow", from, direction * speed, bolt ? new Vector2(1.4f, .4f) : full ? new Vector2(1.9f, .55f) : new Vector2(1.1f, .3f),
            Tint, Team.Player, h => Deal(h, multiplier));
        p.Life = Data.reach / speed;
        if (bolt || full) p.Pierce = 1 + Grade / 2;
        if (Owner.SkinData.passive == "piercer" && Random.value < .35f) p.Pierce += 2;
    }

    void Bolt(Vector2 from, float multiplier, Vector2? aim = null)
    {
        var target = Nearest(from, Data.reach);
        Vector2 direction = aim != null ? aim.Value : target != null ? ((Vector2)target.transform.position - from).normalized : Forward;
        Art.Flash("fx_circle", from, Vector2.one * 1.3f, Tint, .2f);
        var p = Projectile.Fire("fx_orb", from, direction * 14, Vector2.one * .45f, Tint, Team.Player, h => Deal(h, multiplier));
        p.Homing = 220;
        p.Life = 1;
        p.Ghost = true;
    }

    public static Enemy Nearest(Vector2 from, float range, Enemy except = null) =>
        GameManager.Instance.World.Enemies.Where(e => e != except && Vector2.Distance(e.transform.position, from) < range)
            .OrderBy(e => ((Vector2)e.transform.position - from).sqrMagnitude).FirstOrDefault();

    // ───────── 고유 스킬 ─────────

    void Cast()
    {
        if (!Owner.SpendMana(Data.mana)) { Sound.Play("deny"); GameHud.Popup(At + Vector2.up, "마나 부족", new Color(.5f, .7f, 1)); return; }
        SkillLeft = Data.cooldown;
        Sound.Play(Data.skill switch { "multishot" => "bow", "heavybolt" => "crossbow", "charge" => "dash", "circle" => "circle", _ => "skill" }, null, 1, Data.skill is "heavybolt" or "charge" ? .7f : 1);
        Release();
        swingLeft = .3f;
        Vector2 aim = Aim;
        Art.Flash("fx_circle", At, Vector2.one * 2.6f, Tint, .35f, 1.5f, Random.Range(0, 360));
        Fx.Wisps(At + Vector2.down * .5f, Tint, 8, .7f);
        Fx.Blink(At, 6, Tint, .35f);
        Owner.Face(aim.x < 0 ? -1 : 1);
        var side = Data.skill == "wave" ? Side : Forward;
        if (Data.skill == "slam") { combo = 0; swingLeft = .55f; StartCoroutine(Motion(.18f, .16f, swingLeft, side, false)); }
        else StartCoroutine(Motion(.03f, .15f, swingLeft, side, true));
        switch (Data.skill)
        {
            case "wave": StartCoroutine(Waves()); break;
            case "slam": StartCoroutine(Slam()); break;
            case "ambush": StartCoroutine(Ambush()); break;
            case "charge": StartCoroutine(Charge()); break;
            case "multishot":
                int arrows = 5 + Grade;
                for (int i = 0; i < arrows; i++)
                    Arrow(At + aim * .6f, Quaternion.Euler(0, 0, (i - (arrows - 1) / 2f) * 7) * aim, 1, false);
                break;
            case "heavybolt":
                var bolt = Projectile.Fire("fx_bolt", At + aim, aim * 30, new Vector2(3, .9f), Tint, Team.Player, h => Hit(h, 3.2f));
                bolt.Pierce = 99;
                bolt.Life = 1.2f;
                Owner.Lunge(-8, .1f);
                GameManager.Instance.View.Shake(.35f);
                break;
            case "meteor": StartCoroutine(Meteors()); break;
            case "circle": StartCoroutine(Circle()); break;
        }
    }

    // 영웅 등급부터 석궁 스킬이 꿰뚫은 자리마다 폭발한다.
    void Hit(Health h, float multiplier)
    {
        Deal(h, multiplier);
        if (Grade < 3) return;
        Vector2 at = h.transform.position;
        Art.Flash("fx_blast", at, Vector2.one * 3, Tint, .25f);
        foreach (var other in Hits.InCircle(at, 1.5f, Team.Player)) if (other != h) Deal(other, multiplier * .4f, false);
    }

    IEnumerator Waves()
    {
        var side = Side;
        for (int i = 0; i <= Grade / 2; i++)
        {
            Sound.Play("wave");
            var wave = Projectile.Fire("fx_wave", At + side, side * 17, new Vector2(1.4f, 2.4f), Tint, Team.Player, h => Deal(h, 1.9f));
            wave.Pierce = 99;
            wave.Life = .9f;
            yield return new WaitForSeconds(.14f);
        }
    }

    IEnumerator Slam()
    {
        Owner.Protect(.35f);
        yield return new WaitForSeconds(.22f);
        float radius = 2.6f + Grade * .25f;
        float floor = Hits.FloorBelow(At);
        var at = new Vector2(At.x + Owner.Facing * 1.2f, floor + .4f);
        GameManager.Instance.View.Shake(.5f);
        Fx.Quake(at, radius, Tint);
        foreach (var h in Hits.InBox(at + Vector2.up * .6f, new Vector2(radius * 2, 2.4f), Team.Player)) Deal(h, 2.2f);
        for (int side = -1; side <= 1; side += 2)
        {
            var p = Projectile.Fire("fx_wave", at + Vector2.right * side, Vector2.right * side * 12, new Vector2(1, 1.8f), Tint, Team.Player, h => Deal(h, 1.1f));
            p.Pierce = 99;
            p.Ghost = true;
            p.Life = .5f + Grade * .08f;
        }
    }

    IEnumerator Ambush()
    {
        const float Stab = .08f;
        for (int i = 0; i <= Grade / 2; i++)
        {
            var target = Nearest(At, 9);
            if (target == null) { if (i == 0) Owner.Lunge(20, .12f); yield break; }
            Vector2 enemy = target.transform.position;
            float gap = target.Data.w / 2 + .7f;
            int back = -target.Facing;
            if (Hits.Solid(enemy + Vector2.right * back * gap)) back = -back; // 등 뒤가 벽이면 앞에서 찌른다.
            Vector2 spot = enemy + Vector2.right * back * gap;
            if (Hits.Solid(spot)) spot = enemy;
            Art.Burst(At, new Color(.4f, .3f, .6f), 10, 4);
            Fx.Wisps(At, new Color(.4f, .3f, .6f), 8, .6f);
            Sound.Play("vanish");
            Owner.Hide(Stab + .3f); // 옮겨 간 뒤에도 적이 돌아보지 못하게 한다.
            Owner.Place(spot + Vector2.up * .1f, Stab + .3f); // 찌르기 전에 맞지 않도록 잠깐 보호한다.
            Owner.Face(-back);
            combo++;
            swingLeft = Stab + .12f;
            StartCoroutine(Motion(.02f, .1f, swingLeft, Forward, false));
            yield return new WaitForSeconds(Stab);
            if (Owner.Health.IsDead) yield break;
            if (target != null && !target.Health.IsDead)
            {
                Art.Flash("fx_stab", target.transform.position, new Vector2(2.6f, .9f), Tint, .2f, 1.2f, Random.Range(-30, 30));
                Deal(target.Health, 3, true, true);
                GameManager.Instance.HitStop(.06f);
            }
            // 찌른 순간부터 0.5초 동안 무적이면서 은신
            Owner.Protect(.5f);
            Owner.Hide(.5f);
            yield return new WaitForSeconds(.1f);
        }
    }

    IEnumerator Charge()
    {
        float time = .22f + Grade * .02f;
        Owner.Protect(time + .1f);
        Owner.Lunge(26, time);
        var struck = new System.Collections.Generic.HashSet<Health>();
        for (float t = 0; t < time; t += Time.deltaTime)
        {
            swingLeft = .16f;
            motion++;
            Striking = true;
            Rig.Swing(.4f, Ahead); // 창을 끝까지 내민 채 달린다.
            Art.Flash("fx_stab", At + Forward, new Vector2(3, 1), Tint, .12f);
            foreach (var h in Hits.InBox(At + Forward * .8f, new Vector2(3, 1.6f), Team.Player)) if (struck.Add(h)) Deal(h, 2.3f);
            yield return null;
        }
    }

    IEnumerator Meteors()
    {
        for (int i = 0; i <= 2 + Grade / 2; i++)
        {
            // 커서 근처의 적에게, 없으면 커서 아래 바닥에 떨어진다.
            Vector2 point = At + Vector2.ClampMagnitude(GameInput.Pointer(At + Forward * 5) - At, 12);
            var target = Nearest(point, 3);
            Vector2 goal = target != null ? target.transform.position : new Vector2(point.x, Hits.FloorBelow(point));
            Sound.Play("meteor", goal);
            Vector2 from = goal + new Vector2(-Owner.Facing * 3, 8);
            var p = Projectile.Fire("fx_orb", from, (goal - from).normalized * 20, Vector2.one * 1.2f, Tint, Team.Player, h => Deal(h, 1.7f));
            p.Blast = 1.9f;
            p.Ghost = true;
            p.Life = (goal - from).magnitude / 20;
            yield return new WaitForSeconds(.18f);
        }
    }

    IEnumerator Circle()
    {
        Vector2 at = At + Vector2.up * 1.8f;
        float left = 6 + Grade * .6f, step = .45f - Grade * .04f;
        var world = GameManager.Instance.World;
        var ring = Art.Draw("fx_circle", world.Root, at, 9);
        ring.color = new Color(Tint.r, Tint.g, Tint.b, .5f);
        Fx.Light(ring.transform, Vector2.zero, 4, Tint, .12f);
        float tick = 0;
        while (left > 0 && ring != null)
        {
            left -= Time.deltaTime;
            tick -= Time.deltaTime;
            ring.transform.Rotate(0, 0, 60 * Time.deltaTime);
            ring.transform.localScale = Vector3.one * (1.6f + .1f * Mathf.Sin(Time.time * 5));
            if (tick <= 0 && Nearest(at, Data.reach) != null) { tick = step; Bolt(at, .9f); Sound.Play("magic_page", at, .6f, 1.2f); }
            yield return null;
        }
        if (ring != null) Destroy(ring.gameObject);
    }
}
