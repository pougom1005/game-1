using System;
using UnityEngine;

/// 주인공의 두 팔과 손에 든 무기. 무기 자세를 먼저 정하고, 팔은 어깨에서 손잡이까지 굽혀 맞춘다.
/// 좌표는 바라보는 쪽이 +x인 칸 단위이고, 무기 각도는 0이 세운 상태, -90이 앞으로 눕힌 상태다.
public class HeroRig : MonoBehaviour
{
    const float Bone = 5f / 16; // 위팔과 아래팔 길이
    const float Reach = Bone * 2 - .01f;
    const float JointY = 8.5f / 12; // 팔 그림에서 관절이 있는 높이

    [Serializable] class Rig { public Vector2[] shoulders; }
    static Vector2[] shoulders; // 몸 그림 13장마다의 어깨 위치. 그림을 만들 때 함께 저장된다.

    class Arm { public SpriteRenderer UpperLine, Upper, LowerLine, Lower; }

    public Transform Grip { get; private set; }
    public SpriteRenderer Glow { get; private set; }
    public bool Climbing;

    BodyView view;
    WeaponData weapon;
    Arm front, back;
    SpriteRenderer blade, arrow;
    readonly SpriteRenderer[] cord = new SpriteRenderer[2];

    enum Mode { Rest, Swing, Aim }
    Mode mode;
    float swing, pull, kick, reload, fromAngle;
    bool backhand, finisher;
    int trailed;
    Vector2 trailTip;
    Color smear;
    Vector2 fromAt;
    Vector2 side = Vector2.right, aim = Vector2.right;

    Vector2 at;   // 어깨에서 무기까지
    float angle;
    bool placed;

    public static HeroRig Create(BodyView view, string skin)
    {
        if (shoulders == null) shoulders = JsonUtility.FromJson<Rig>(Resources.Load<TextAsset>("Data/herorig").text).shoulders;
        var r = view.gameObject.AddComponent<HeroRig>();
        r.view = view;
        r.back = r.MakeArm(skin);
        r.front = r.MakeArm(skin);
        return r;
    }

    Arm MakeArm(string skin)
    {
        SpriteRenderer Part(string name) => Art.Draw($"hero_{skin}_{name}", transform, Vector2.zero, 0, JointY);
        return new Arm { UpperLine = Part("upper_line"), Upper = Part("upper"), LowerLine = Part("lower_line"), Lower = Part("lower") };
    }

    public void Equip(WeaponData data)
    {
        weapon = data;
        if (Grip != null) Destroy(Grip.gameObject);
        Grip = new GameObject("Weapon").transform;
        Grip.SetParent(transform, false);
        if (data.id == "tome") Grip.localScale = Vector3.one * .7f; // 펼친 책이 얼굴을 가리지 않게
        blade = Art.Draw(data.id == "bow" ? "weapon_bow_held" : "weapon_" + data.id, Grip, Vector2.zero, 13, data.grip);
        Glow = Art.Draw("weapon_" + data.id + "_glow", Grip, Vector2.zero, 14, data.grip);
        arrow = null;
        if (data.id == "bow")
        {
            arrow = Art.Draw("fx_arrow", transform, Vector2.zero, 14);
            arrow.transform.SetParent(Grip, false);
            var unit = arrow.sprite.bounds.size;
            arrow.transform.localScale = new Vector3(1.1f / unit.x, .3f / unit.y, 1);
            for (int i = 0; i < 2; i++)
            {
                cord[i] = Art.Draw("fx_pixel", Grip, Vector2.zero, 12);
                cord[i].color = new Color(.8f, .78f, .7f);
            }
        }
        placed = false;
        Relax();
    }

    // ───────── 자세 고르기 ─────────

    public void Relax() => mode = Mode.Rest;

    static Vector2 Polar(float degrees, float length) => new(Mathf.Cos(degrees * Mathf.Deg2Rad) * length, Mathf.Sin(degrees * Mathf.Deg2Rad) * length);
    static Vector2 Turn(Vector2 v, float degrees) => Quaternion.Euler(0, 0, degrees) * v;
    static float AngleOf(Vector2 v) => Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;

    bool Running => view.Frame >= Art.Run && view.Frame < Art.Windup;
    float Stride => Running ? Mathf.Sin((view.Frame - Art.Run) / 6f * Mathf.PI * 2) : 0;

    (Vector2 at, float angle) RestPose()
    {
        float breath = Mathf.Sin(Time.time * 2.2f);
        bool air = view.Frame is Art.Jump or Art.Fall;
        if (Climbing) return (new Vector2(-.28f, -.3f), 18); // 등에 멘다.
        if (view.Frame == Art.Hurt) return (new Vector2(.2f, -.5f), -105);
        var sway = new Vector2(Stride * .07f, Mathf.Abs(Stride) * .04f);
        var lift = air ? new Vector2(.04f, .14f) : Vector2.zero;
        return weapon.id switch
        {
            "sword" => Running ? (new Vector2(-.12f, -.42f) + sway, 108 + Stride * 8) : (new Vector2(.3f, -.4f) + lift, -52 + breath * 2),
            "greatsword" => (new Vector2(.3f, -.3f) + sway * .6f + lift * .5f, 38 + breath * 1.5f + Stride * 4), // 어깨에 걸친다.
            "dagger" => Running ? (new Vector2(-.1f, -.4f) + sway, 100 + Stride * 10) : (new Vector2(.4f, -.26f) + lift, -72 + breath * 3),
            "spear" => (new Vector2(.06f, -.4f) + sway + lift * .6f, (Running ? -76 : -60) + breath * 1.5f),
            "bow" => (new Vector2(.14f, -.42f) + sway + lift, (Running ? -38 : -22) + breath * 1.5f),
            "crossbow" => (new Vector2(.3f, -.34f) + sway + lift, (Running ? 24 : -24) + breath * 1.5f),
            "staff" => Running ? (new Vector2(.26f, -.3f) + sway, -38 + Stride * 4) : (new Vector2(.42f, -.17f) + lift, -4 + breath),
            _ => (new Vector2(.4f, -.24f) + sway + lift * .5f + Vector2.up * breath * .015f, 0),
        };
    }

    // ───────── 공격 동작 ─────────
    // s는 공격의 흐름이다. -1에서 0까지 힘을 모으고, 0에서 1까지 휘두르고, 1에서 2까지 거둔다.

    /// 새 공격을 시작한다. 무기는 지금 있는 자리에서부터 움직인다.
    public void Begin(Vector2 toward, bool back, bool last, Color color)
    {
        mode = Mode.Swing;
        (side, backhand, finisher, smear) = (new Vector2(Mathf.Abs(toward.x), toward.y), back, last, color);
        (fromAt, fromAngle, swing, trailed) = (at, angle, -1, 0);
    }

    public void Swing(float s, Vector2 aimed)
    {
        mode = Mode.Swing;
        aim = aimed;
        swing = s;
        if (weapon.motion is "slash" or "heavy") Smear(Mathf.Clamp01(s));
    }

    /// 활과 석궁으로 겨누기. pulled는 시위를 당긴 정도, recoil은 반동, reloading은 석궁을 다시 메기는 정도
    public void Point(Vector2 toward, float pulled, float recoil, float reloading = 0)
    {
        mode = Mode.Aim;
        (aim, pull, kick, reload) = (toward, pulled, recoil, reloading);
    }

    /// 공격하는 동안 보여 줄 몸 그림
    public int Body(bool grounded)
    {
        if (mode == Mode.Aim) return grounded ? Art.Windup : Art.AirWindup;
        if (weapon.motion == "book") return grounded ? Art.Recover : Art.Jump;
        if (swing < 0) return !grounded ? Art.AirWindup : swing > -.5f && weapon.motion != "cast" ? Art.Coil : Art.Windup;
        if (!grounded) return Art.AirStrike;
        if (swing > 1.45f) return Art.Recover;
        if (swing < .12f) return Art.Step;
        if (weapon.motion == "cast") return Art.Attack;
        if (side.y != 0) return side.y > 0 ? Art.ReachUp : Art.Crouch;
        return swing > .45f && (finisher || weapon.motion is "heavy" or "thrust") ? Art.Follow : Art.Attack;
    }

    static float Soft(float t) => t * t * (3 - 2 * t);

    (Vector2 at, float angle) SwingPose(float s)
    {
        if (weapon.motion == "book") return (new Vector2(.4f, -.2f + .05f * Mathf.Sin(Mathf.Clamp01(s) * Mathf.PI)), Mathf.Sin(Mathf.Clamp01(s) * Mathf.PI) * 8);
        if (s < 0)
        {
            var (hand, tilt) = Stroke(0);
            float t = Soft(Mathf.Clamp01((s + 1) / .75f)); // 끝에서 잠깐 멈춰 힘이 실린다.
            return (Vector2.Lerp(fromAt, hand, t), Mathf.LerpAngle(fromAngle, tilt, t));
        }
        if (s <= 1) return Stroke(s);
        // 끝에서 조금 더 흘러간 뒤 쉬는 자세 쪽으로 돌아온다.
        var end = Stroke(1);
        var rest = RestPose();
        float drift = Mathf.Sin(Mathf.Min(1, (s - 1) * 2.5f) * Mathf.PI / 2), back = Soft(Mathf.Clamp01((s - 1.35f) / .65f)) * .6f;
        end.angle += drift * (weapon.motion is "slash" or "heavy" ? (backhand ? 9 : -9) : 0);
        return (Vector2.Lerp(end.at, rest.at, back), Mathf.LerpAngle(end.angle, rest.angle, back));
    }

    // 휘두르는 순간의 자세. t는 0에서 1
    (Vector2 at, float angle) Stroke(float t)
    {
        float turn = side.y * 90;
        float fast = 1 - (1 - t) * (1 - t) * (1 - t); // 처음에 확 나가고 끝에서 멈춘다.
        Vector2 hand;
        float tilt;
        switch (weapon.motion)
        {
            case "slash":
                if (finisher) (hand, tilt) = (Polar(Mathf.Lerp(140, -58, fast), .55f), Mathf.Lerp(88, -158, fast)); // 크게 내려친다.
                else if (backhand) (hand, tilt) = (Polar(Mathf.Lerp(-75, 72, fast), .54f), Mathf.Lerp(-165, 38, fast));
                else (hand, tilt) = (Polar(Mathf.Lerp(120, -45, fast), .54f), Mathf.Lerp(62, -142, fast));
                break;
            case "heavy":
                float drop = 1 - Mathf.Pow(1 - t, 2.4f);
                (hand, tilt) = backhand
                    ? (Polar(Mathf.Lerp(-62, 88, drop), .5f), Mathf.Lerp(-150, 42, drop)) // 끌어 올리며 벤다.
                    : (Polar(Mathf.Lerp(112, -42, drop), .5f), Mathf.Lerp(84, -132, drop));
                break;
            case "stab":
                float reach = Thrust(t);
                (hand, tilt) = (Vector2.Lerp(new Vector2(-.16f, backhand ? -.05f : -.26f), new Vector2(finisher ? .62f : .56f, backhand ? .1f : -.1f), reach), Mathf.Lerp(backhand ? -100 : -72, backhand ? -86 : -92, reach));
                break;
            case "thrust":
                (hand, tilt) = (Vector2.Lerp(new Vector2(-.34f, -.26f), new Vector2(finisher ? .58f : .5f, -.1f), Thrust(t)), Mathf.Lerp(-84, -90, Thrust(t)));
                break;
            default: // 지팡이는 뒤로 당겼다가 겨눈 쪽으로 내민다.
                return (Vector2.Lerp(new Vector2(-.02f, -.08f), aim * .52f, fast), Mathf.Lerp(26, (AngleOf(aim) - 90) * .8f, fast));
        }
        return (Turn(hand, turn), tilt + turn);
    }

    // 빠르게 내지르고 조금 거둔다.
    static float Thrust(float t) => t < .4f ? Mathf.Sin(t / .4f * Mathf.PI / 2) : Mathf.Lerp(1, .6f, Soft((t - .4f) / .6f));

    /// 날 끝이 지나간 길에 초승달 모양 잔상을 남긴다. 장면 사이가 비지 않도록 촘촘히 나눠 찍는다.
    void Smear(float t)
    {
        const int steps = 64;
        float blade = this.blade.sprite.bounds.size.y * (1 - weapon.grip) * (finisher ? 1.15f : 1);
        Vector2 near = Near;
        int passed = (int)((1 - Mathf.Pow(1 - t, 2.7f)) * steps);
        for (; trailed < passed; trailed++)
        {
            float u = (trailed + 1f) / steps;
            var (hand, tilt) = Stroke(1 - Mathf.Pow(1 - u, 1 / 2.7f)); // 각도가 고르게 나뉘도록 시간을 되돌려 찍는다.
            hand = Vector2.ClampMagnitude(hand, Reach);
            float width = Mathf.Sin(Mathf.Pow(u, .8f) * Mathf.PI) * .28f + .03f; // 가운데가 두껍고 양 끝이 뾰족하다.
            Vector2 up = Turn(Vector2.up, tilt), middle = near + hand + up * blade * (1 - width / 2), tip = near + hand + up * blade;
            float step = trailed == 0 ? .08f : Vector2.Distance(tip, trailTip); // 이웃한 조각과 반씩 겹쳐 이음매가 보이지 않는다.
            trailTip = tip;
            float facing = Mathf.Sign(transform.lossyScale.x);
            var color = Color.Lerp(smear, Color.white, .35f);
            color.a = .12f + .5f * u;
            Art.Flash("fx_smear", transform.TransformPoint(middle), new Vector2(Mathf.Clamp(step * 2.1f, .1f, .8f), blade * width), color, .07f + .1f * u, 1, tilt * facing);
        }
    }

    (Vector2 at, float angle) AimPose()
    {
        float reach = weapon.id == "bow" ? Reach - .25f : .36f;
        var from = weapon.id == "bow" ? Vector2.zero : new Vector2(0, -.06f);
        var hold = from + aim * (reach - kick);
        float tilt = AngleOf(aim) + kick * 60;
        if (reload <= 0) return (hold, tilt);
        float t = Soft(Mathf.Clamp01(Mathf.Sin(reload * Mathf.PI) * 1.6f)); // 내려서 시위를 당기고 다시 든다.
        return (Vector2.Lerp(hold, new Vector2(.3f, -.3f), t), Mathf.LerpAngle(tilt, -38, t));
    }

    // ───────── 그리기 ─────────

    Vector2 Near => shoulders[view.Frame] + new Vector2(.6f, 0) / 16; // 앞쪽 어깨

    void LateUpdate()
    {
        if (weapon == null) return;
        Vector2 near = Near, far = shoulders[view.Frame] - new Vector2(.6f, 0) / 16;
        var (goal, tilt) = mode switch { Mode.Swing => SwingPose(swing), Mode.Aim => AimPose(), _ => RestPose() };

        // 공격은 정해진 길을 그대로 따라가고, 나머지는 부드럽게 옮겨 간다.
        float blend = !placed || mode == Mode.Swing ? 1 : 1 - Mathf.Exp(-(mode == Mode.Rest ? 13 : 40) * Time.deltaTime);
        at = Vector2.Lerp(at, goal, blend);
        angle = Mathf.LerpAngle(angle, tilt, blend);
        placed = true;

        bool bow = weapon.id == "bow", crossbow = weapon.id == "crossbow", tome = weapon.id == "tome";
        if (!bow && !crossbow && !tome && !Climbing) at = Vector2.ClampMagnitude(at, Reach);
        Vector2 grip = near + at;
        Vector2 Along(float x, float y) => grip + Turn(new Vector2(x, y), angle); // 무기 위의 한 점
        Grip.localPosition = grip;
        Grip.localRotation = Quaternion.Euler(0, 0, angle);

        // 손이 갈 곳. null이면 자연스럽게 늘어뜨린다.
        Vector2? main = grip, other = null;
        if (Climbing)
        {
            float step = Mathf.Sin(transform.position.y * 5) * .14f;
            main = near + new Vector2(.24f, .34f + step);
            other = far + new Vector2(.28f, .34f - step);
        }
        else if (bow)
        {
            other = Along(.25f, 0);
            main = mode == Mode.Aim ? Along(-.25f - (pull > 0 ? pull : .5f) * .3f, 0) : null; // 쏜 뒤에도 잠시 손을 당긴 자리에 둔다.
        }
        else if (crossbow)
        {
            main = mode == Mode.Aim && reload is > 0 and < 1 ? Along(Mathf.Lerp(.32f, -.3f, Mathf.Clamp01(reload * 1.8f - .3f)), .08f) : Along(-.31f, -.08f); // 시위를 걸어 뒤로 당긴다.
            other = Along(.2f, .1f);
        }
        else if (tome)
        {
            other = Along(0, -.2f);
            main = mode == Mode.Swing ? near + aim * Mathf.Lerp(.35f, Reach, Mathf.Sin(Mathf.Clamp01(swing) * Mathf.PI)) : near + new Vector2(.3f, -.42f + Mathf.Sin(Time.time * 2.2f) * .02f);
        }
        else if (weapon.motion is "heavy" or "thrust") other = Slide(far, weapon.motion == "heavy" ? .22f : .42f);

        Place(front, near, main ?? near + Hang(-Stride), 15, true);
        bool holding = other != null;
        Place(back, far, other ?? far + Hang(Stride), holding ? 11 : 8, false);

        int layer = Climbing ? 5 : 13;
        blade.sortingOrder = layer;
        Glow.sortingOrder = layer + 1;
        blade.color = view.Skin.color;
        if (bow) DrawCord(main != null && mode == Mode.Aim ? pull : 0, layer);
    }

    /// 두 번째 손은 닿는 곳까지 손잡이를 따라 미끄러진다.
    Vector2 Slide(Vector2 shoulder, float distance)
    {
        Vector2 grip = Grip.localPosition, up = Turn(Vector2.up, angle);
        for (float d = distance; d > .1f; d -= .04f) if (Vector2.Distance(shoulder, grip + up * d) < Reach) return grip + up * d;
        return grip + up * .1f;
    }

    // 빈손. 달릴 때는 다리와 엇갈려 흔들고, 뜨면 벌린다.
    Vector2 Hang(float stride)
    {
        if (view.Frame is Art.Jump or Art.Fall) return Polar(view.Frame == Art.Jump ? -140 : -165, .5f);
        return Running ? Polar(-90 + stride * 55, .5f) : Polar(-84 + Mathf.Sin(Time.time * 2.2f) * 2, .58f);
    }

    void Place(Arm arm, Vector2 shoulder, Vector2 hand, int order, bool isFront)
    {
        Vector2 to = hand - shoulder;
        float length = Mathf.Clamp(to.magnitude, .05f, Reach), way = AngleOf(to);
        // 팔꿈치는 늘 뒤쪽 아래로 굽는다.
        float bend = Mathf.Acos(length / 2 / Bone) * Mathf.Rad2Deg;
        Vector2 elbow = shoulder + Polar(way - bend, Bone);
        Set(arm.UpperLine, arm.Upper, shoulder, way - bend, isFront ? order : 8);
        Set(arm.LowerLine, arm.Lower, elbow, way + bend, order);

        void Set(SpriteRenderer line, SpriteRenderer fill, Vector2 joint, float direction, int layer)
        {
            line.transform.localPosition = fill.transform.localPosition = joint;
            line.transform.localRotation = fill.transform.localRotation = Quaternion.Euler(0, 0, direction + 90); // 그림은 아래로 뻗은 팔
            line.sortingOrder = layer;
            fill.sortingOrder = layer + 1;
            var c = view.Skin.color;
            line.color = c;
            fill.color = isFront ? c : new Color(c.r * .72f, c.g * .72f, c.b * .78f, c.a);
        }
    }

    // 활 끝에서 손까지 이어지는 시위와 메긴 화살
    void DrawCord(float drawn, int layer)
    {
        var hand = new Vector2(-.24f - drawn * .3f, 0);
        for (int i = 0; i < 2; i++)
        {
            Vector2 tip = new(-.24f, i == 0 ? .9f : -.9f), way = hand - tip;
            var t = cord[i].transform;
            t.localPosition = (hand + tip) / 2;
            t.localRotation = Quaternion.Euler(0, 0, AngleOf(way));
            var unit = cord[i].sprite.bounds.size;
            t.localScale = new Vector3(way.magnitude / unit.x, 1f / 16 / unit.y, 1);
            cord[i].sortingOrder = layer - 1;
        }
        arrow.enabled = drawn > 0;
        arrow.transform.localPosition = hand + Vector2.right * .55f;
    }
}
