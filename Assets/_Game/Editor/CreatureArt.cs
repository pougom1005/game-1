using UnityEngine;

/// 뼈대에 살을 붙여 캐릭터와 몬스터의 13장 동작을 그린다.
public static partial class CreatureArt
{
    static readonly Color Dark = new(.05f, .035f, .09f);

    public class Look
    {
        public string Name, Shape = "human", Features = "";
        public Color Skin, Cloth, Metal, Glow;
        public float Size = 1, Bulk = 1;
        public int W = 40, H = 40;
        public bool Has(string f) => (" " + Features + " ").Contains(" " + f + " ");
    }

    struct Pose { public float Bob, Lean, Phase, ArmA, ArmB, Air, Step, Bend; public bool Running;
        // 공격 동작에서만 쓰는 값. 뜻은 AttackPoses에 있다.
        public bool Acting, Loaded, Mouth;
        public float X, ElbowA, ElbowB, Blade, Smear, Draw, Charge, Rear, Front, Back, Jaw, HeadX, HeadY, Pull, Hit; }

    static Pose PoseOf(int f) => f switch
    {
        0 => new Pose { ArmA = .25f, ArmB = -.15f },
        1 => new Pose { Bob = -1, ArmA = .3f, ArmB = -.2f },
        >= 2 and <= 7 => new Pose { Running = true, Phase = (f - 2) / 6f * Mathf.PI * 2, Lean = .22f, Bob = Mathf.Abs(Mathf.Sin((f - 2) / 6f * Mathf.PI * 2)), ArmA = Mathf.Sin((f - 2) / 6f * Mathf.PI * 2) * -.9f, ArmB = Mathf.Sin((f - 2) / 6f * Mathf.PI * 2) * .9f },
        8 => new Pose { Bend = .2f, Bob = -1, Lean = -.18f, ArmA = 2.5f, ArmB = -.7f },
        9 => new Pose { Step = .35f, Bend = .2f, Bob = -1, Lean = .35f, ArmA = 1.45f, ArmB = -.9f },
        10 => new Pose { Air = 1, Lean = .1f, ArmA = 1.9f, ArmB = -1.2f },
        11 => new Pose { Air = .5f, Lean = 0, ArmA = 2.2f, ArmB = -1.9f },
        // 주인공의 공격 그림. 팔은 HeroRig가 따로 그린다.
        Art.Coil => new Pose { Bob = -2.5f, Lean = -.3f, Step = .1f, Bend = .4f },
        Art.Step => new Pose { Bob = -1, Lean = .1f, Step = .2f, Bend = .3f },
        Art.Follow => new Pose { Bob = -3, Lean = .52f, Step = .55f, Bend = .3f },
        Art.Recover => new Pose { Bob = -1, Lean = .12f, Step = .08f, Bend = .15f },
        Art.ReachUp => new Pose { Bob = 1, Lean = -.06f, Step = .12f },
        Art.Crouch => new Pose { Bob = -3.5f, Lean = .45f, Step = .35f, Bend = .5f },
        Art.AirWindup => new Pose { Air = 1, Lean = -.22f },
        Art.AirStrike => new Pose { Air = .7f, Lean = .4f },
        _ => new Pose { Bob = -2, Lean = -.5f, ArmA = 1.1f, ArmB = 1.4f },
    };

    static Vector2 Down(float angle, float length) => new(Mathf.Sin(angle) * length, -Mathf.Cos(angle) * length);

    public static byte[] Sheet(Look k, int count = Art.FrameCount)
    {
        var c = new PixelCanvas(k.W * count, k.H);
        for (int f = 0; f < count; f++)
        {
            c.Frame(f, k.W);
            Paint(c, k, PoseOf(f), f);
        }
        return c.Png();
    }

    static void Paint(PixelCanvas c, Look k, Pose p, int f)
    {
            switch (k.Shape)
            {
                case "beast": Beast(c, k, p, f); break;
                case "spider": Spider(c, k, p, f); break;
                case "bat": Bat(c, k, p, f); break;
                case "ghost": Ghost(c, k, p, f); break;
                case "eye": Eye(c, k, p, f); break;
                case "crawler": Crawler(c, k, p, f); break;
                default: Human(c, k, p, f); break;
            }
    }

    static void Finish(PixelCanvas c, Look k)
    {
        c.Rim(Color.Lerp(k.Glow, new Color(.62f, .7f, .9f), .55f));
        c.Outline(Dark);
    }

    static void Human(PixelCanvas c, Look k, Pose p, int f)
    {
        float s = k.Size, b = k.Bulk;
        bool bone = k.Has("bone"), robe = k.Has("robe");
        float leg = 10 * s, torso = 8.5f * s, limb = (bone ? 1.1f : 1.9f) * s * b;
        var hip = new Vector2(k.W / 2f - 1 + p.X * s, leg + p.Bob * s * .7f + 1);
        Vector2 up = new(Mathf.Sin(p.Lean), Mathf.Cos(p.Lean));
        Vector2 chest = hip + up * torso, head = chest + up * 4.2f * s + Vector2.right * s;
        Color back = k.Cloth * .7f; back.a = 1;
        Color legs = bone ? k.Skin : k.Has("plate") ? k.Metal : k.Cloth * .8f; legs.a = 1;

        if (k.Has("wings"))
        {
            float flap = Mathf.Sin(f * 1.7f) * 3 * s;
            for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 Tip(float x, float y) => chest + new Vector2(x * s, y * s + (y > 3 ? flap + side * 2 : flap * .5f));
                    c.Poly(Color.Lerp(k.Cloth, k.Glow, .12f) * .8f + Color.black, chest + Vector2.left * 2 * s, Tip(-6, 12), Tip(-15, 15), Tip(-13.5f, 9), Tip(-17, 5), Tip(-12.5f, 2.5f), Tip(-13.5f, -3), Tip(-8, -2), Tip(-6, -6), hip + Vector2.left * 2 * s);
                    foreach (var tip in new[] { Tip(-15, 15), Tip(-17, 5), Tip(-13.5f, -3) }) c.Limb(Tip(-6, 12), tip, .9f * s, .4f * s, k.Metal * .8f + Color.black);
                    c.Limb(chest + Vector2.left * 2 * s, Tip(-6, 12), 1.3f * s, .9f * s, k.Metal * .8f + Color.black);
                }
        }
        if (k.Has("cape"))
        {
            float sway = p.Running ? -5 - Mathf.Sin(p.Phase * 2) * 1.5f : f == 1 ? -.7f : f is Art.Follow or Art.AirStrike ? -4 : f is Art.Step or Art.Crouch ? -2.5f : 0;
            float hem = 2 + (p.Running ? 4 : 0), back0 = hip.x - 6.5f * s + sway, front0 = hip.x - 1 * s + sway * .5f;
            Color cape = Color.Lerp(k.Glow, new Color(.06f, .03f, .08f), .42f);
            cape.a = 1;
            Vector2 Hem(float t, float up) => new(Mathf.Lerp(front0, back0, t), hem + up * s);
            c.Poly(cape, chest + new Vector2(1, 1) * s, chest + new Vector2(-3 * s, .5f), Hem(1, 1), Hem(.85f, -1), Hem(.66f, 2.6f), Hem(.5f, -.6f), Hem(.32f, 2.2f), Hem(.14f, -.8f), Hem(0, 1));
            c.Limb(chest + new Vector2(-1.5f, 0) * s, Hem(.6f, 4), .5f * s, .4f * s, cape * .6f + new Color(0, 0, 0, 1));
        }
        if (!k.Has("armless")) Arm(c, k, chest, p, limb, back, false, s);

        for (int side = 1; side >= -1; side -= 2)
        {
            float a, bend;
            if (p.Running) { float ph = p.Phase + (side > 0 ? Mathf.PI : 0); a = Mathf.Sin(ph) * .85f; bend = Mathf.Max(0, Mathf.Cos(ph)) * 1.1f + .1f; }
            else if (p.Air > 0) { a = side > 0 ? .7f : -.35f; bend = side > 0 ? 1.1f : .5f; }
            else { a = -side * (.2f + p.Step); bend = .05f + p.Bend; }
            var root = hip + Vector2.right * side * -.9f * s * b;
            var knee = root + Down(a, leg * .5f);
            var foot = knee + Down(a - bend, leg * .5f);
            foot.y = Mathf.Max(foot.y, 1.4f);
            var col = side > 0 ? legs * .75f + new Color(0, 0, 0, 1) : legs;
            col.a = 1;
            c.Limb(root, knee, limb * 1.15f, limb, col);
            c.Limb(knee, foot, limb, limb * .85f, k.Has("plate") ? k.Metal : col);
            c.Limb(foot, foot + Vector2.right * 1.8f * s, 1.3f * s, 1.1f * s, k.Metal * (side > 0 ? .55f : .7f) + new Color(0, 0, 0, 1));
        }

        if (bone)
        {
            c.Limb(hip, chest, 1.2f * s, 1.2f * s, k.Skin);
            for (int i = 0; i < 3; i++) c.Limb(chest + new Vector2(-2.4f * s, -1.5f * s - i * 2 * s), chest + new Vector2(2.6f * s, -1.2f * s - i * 2 * s), .75f * s, .75f * s, k.Skin);
            c.Limb(hip + Vector2.left * 1.7f * s, hip + Vector2.right * 1.7f * s, 1.2f * s, 1.2f * s, k.Cloth);
        }
        else
        {
            c.Limb(hip, chest, 2.9f * s * b, 3.7f * s * b, k.Has("plate") ? k.Metal : k.Cloth);
            if (k.Has("plate")) c.Limb(chest + new Vector2(.5f, -2) * s, hip + new Vector2(1, 2) * s, .8f * s, .6f * s, k.Glow);
            if (k.Has("cracks")) for (int i = 0; i < 4; i++) c.Limb(hip + new Vector2(-2 + i * 1.5f, 1 + i % 2 * 3) * s * b, hip + new Vector2(-1 + i * 1.2f, 4 + i % 2 * 3) * s * b, .6f, .6f, k.Glow);
            c.Limb(hip + Vector2.left * 2.4f * s * b, hip + Vector2.right * 2.4f * s * b, 1.1f * s, 1.1f * s, k.Metal * .6f + new Color(0, 0, 0, 1));
        }
        if (robe)
        {
            float sway = p.Running ? Mathf.Sin(p.Phase) * 1.5f : 0;
            c.Poly(k.Cloth, chest + Vector2.left * 3 * s * b, chest + Vector2.right * 3 * s * b, new Vector2(hip.x + 5 * s * b + sway, 1), new Vector2(hip.x - 5.5f * s * b + sway, 1));
            c.Limb(chest + Vector2.down * s, new Vector2(hip.x + .5f + sway, 2), .7f * s, .9f * s, k.Glow);
        }
        Head(c, k, head, s, f);
        if (k.Has("branches"))
            for (int i = -2; i <= 2; i++)
            {
                var tip = head + new Vector2(i * 4.5f * s, (9 - Mathf.Abs(i) * 1.5f) * s + (f == 1 ? 1 : 0));
                c.Limb(head + new Vector2(i * 1.2f, 2) * s, tip, 1.2f * s, .6f * s, k.Skin);
                for (int j = -1; j <= 1; j++)
                {
                    var twig = tip + new Vector2(i * .9f + j * 2.1f, 3.4f - Mathf.Abs(j)) * s;
                    c.Limb(tip, twig, .7f * s, .3f * s, k.Skin * .85f + Color.black);
                    if ((i + j) % 2 == 0) c.Ball(twig.x, twig.y, .8f * s, .8f * s, k.Glow);
                }
            }
        if (!k.Has("armless")) Arm(c, k, chest, p, limb, k.Has("plate") ? k.Metal : bone ? k.Skin : k.Cloth, true, s);
        Finish(c, k);
        Eyes(c, k, head, s, f);
        Extras(c, k, p, head + new Vector2(5, -1.5f) * s);
    }

    /// 주인공 몸 그림의 장면마다 어깨가 있는 자리. 발 가운데가 원점이고 칸 단위
    public static Vector2[] Shoulders()
    {
        var list = new Vector2[Art.HeroFrameCount];
        for (int f = 0; f < list.Length; f++)
        {
            var p = PoseOf(f);
            list[f] = (new Vector2(-1, 11 + p.Bob * .7f) + new Vector2(Mathf.Sin(p.Lean), Mathf.Cos(p.Lean)) * 8.5f + Vector2.down * .8f) / Art.PixelsPerUnit;
        }
        return list;
    }

    /// 아래로 뻗은 팔 한 마디. 관절은 (4.5, 8.5), 다음 관절이나 손은 5픽셀 아래
    public static void ArmPart(PixelCanvas c, Look k, bool lower)
    {
        var color = k.Has("plate") ? k.Metal : k.Cloth;
        Vector2 joint = new(4.5f, 8.5f), end = new(4.5f, 3.5f);
        c.Limb(joint, end, lower ? 1.8f : 2, lower ? 1.6f : 1.8f, color);
        if (lower) c.Ball(end.x, end.y, 1.7f, 1.7f, k.Skin);
        else if (k.Has("plate")) c.Ball(joint.x, joint.y + .4f, 2.6f, 2.2f, k.Metal);
    }

    static void Arm(PixelCanvas c, Look k, Vector2 chest, Pose p, float limb, Color color, bool front, float s)
    {
        float b = k.Bulk, angle = front ? p.ArmA : p.ArmB, fore = angle + (p.Acting ? front ? p.ElbowA : p.ElbowB : .45f);
        var shoulder = chest + new Vector2(front ? .6f : -.6f, -.8f) * s * b;
        var elbow = shoulder + Down(angle, 4.6f * s);
        var hand = elbow + Down(fore, 4.4f * s);
        color.a = 1;
        c.Limb(shoulder, elbow, limb * 1.1f, limb, color);
        c.Limb(elbow, hand, limb, limb * .9f, k.Has("bone") ? k.Skin : color);
        c.Ball(hand.x, hand.y, 1.5f * s * Mathf.Sqrt(b), 1.5f * s * Mathf.Sqrt(b), k.Skin);
        if (!front) return;
        (CreatureArt.hand, tip, CreatureArt.shoulder) = (hand, hand, shoulder);
        if (k.Has("plate")) c.Ball(shoulder.x, shoulder.y + .5f * s, 2.6f * s, 2.2f * s, k.Metal);
        float length = k.Has("sword") ? 13 : k.Has("greatsword") ? 19 : k.Has("pick") ? 10 : k.Has("staff") ? 10.5f : k.Has("scythe") ? 14 : 0;
        tilt = p.Acting ? p.Blade : fore + Mathf.PI / 2;
        if (p.Acting && length > 0) // 날 끝이 땅에 파묻히지 않게 눕힌다.
        {
            float flat = Mathf.Acos(Mathf.Clamp((hand.y - 2) / (length * s), -1, 1));
            if (Mathf.Abs(tilt) < flat) tilt = tilt < 0 ? -flat : flat;
        }
        Vector2 along = Down(tilt, 1); // 손에 든 물건의 방향
        Color wood = new(.45f, .3f, .2f);
        void Edge(float from, float length, float width)
        {
            var n = new Vector2(-along.y, along.x);
            Vector2 At(float a, float b) => hand + along * a * s + n * b * s;
            Color steel = Color.Lerp(k.Metal, new Color(.7f, .74f, .82f), .45f);
            c.Limb(At(-3, 0), At(from, 0), .8f * s, .8f * s, wood);
            c.Poly(steel, At(from, -width), At(from, width), At(length * .8f, width * .85f), At(length, 0), At(length * .8f, -width * .85f));
            c.Limb(At(from + 1, 0), At(length * .72f, 0), .35f * s, .3f * s, k.Glow);
            c.Limb(At(from, -width * 2), At(from, width * 2), .8f * s, .8f * s, k.Metal * .8f + Color.black);
        }
        tip = hand + along * length * s;
        if (k.Has("sword")) Edge(1.4f, 13, 1.15f);
        if (k.Has("greatsword")) Edge(2, 19, 2);
        if (k.Has("pick")) { var top = hand + along * 9 * s; c.Limb(hand - along * 2 * s, top, .8f * s, .8f * s, wood); var n = new Vector2(-along.y, along.x); c.Limb(top + n * 4 * s - along * 1.5f * s, top, .6f * s, 1.1f * s, k.Metal); c.Limb(top, top - n * 4 * s - along * 1.5f * s, 1.1f * s, .6f * s, k.Metal); }
        if (k.Has("staff")) { c.Limb(hand - along * 4 * s, hand + along * 9 * s, .8f * s, .8f * s, wood); var t = hand + along * 10.5f * s; c.Ball(t.x, t.y, 2.2f * s, 2.2f * s, k.Glow); }
        if (k.Has("scythe")) { var t = hand + along * 13 * s; var n = new Vector2(-along.y, along.x); c.Limb(hand - along * 6 * s, t, .8f * s, .8f * s, wood); c.Limb(t, t - n * 5 * s - along * 1 * s, 1.2f * s, 1 * s, k.Metal); c.Limb(t - n * 5 * s - along * s, t - n * 9 * s - along * 5 * s, 1 * s, .5f * s, k.Metal); }
        if (k.Has("bow"))
        {
            for (int i = -4; i < 4; i++) c.Limb(hand + new Vector2(3 - i * i * .16f, i * 1.7f) * s, hand + new Vector2(3 - (i + 1) * (i + 1) * .16f, (i + 1) * 1.7f) * s, .8f * s, .8f * s, wood);
            if (p.Acting) // 시위와 메긴 화살
            {
                Vector2 nock = hand + new Vector2(.4f - 7 * p.Draw, 0) * s;
                Color cord = new(.8f, .78f, .7f);
                for (int i = -1; i <= 1; i += 2) c.Limb(hand + new Vector2(.4f, i * 6.8f) * s, nock, .55f, .55f, cord);
                if (p.Loaded) { c.Limb(nock, nock + Vector2.right * 10 * s, .6f, .6f, wood * 1.4f + Color.black); c.Limb(nock + Vector2.right * 9.5f * s, nock + Vector2.right * 12 * s, 1.2f * s, .4f * s, k.Glow); }
            }
        }
        if (p.Acting ? p.Loaded && !k.Has("bow") : k.Has("bomb")) c.Ball(hand.x + 2 * s, hand.y + 1 * s, 2.6f * s, 2.6f * s, k.Metal * .5f + new Color(0, 0, 0, 1));
    }

    static void Head(PixelCanvas c, Look k, Vector2 h, float s, int f)
    {
        float r = (k.Has("small") ? 2.6f : 3.6f) * s;
        c.Ball(h.x, h.y, r, r * 1.05f, k.Skin);
        if (k.Has("bone") || k.Has("skull")) c.Limb(h + new Vector2(.5f, -2.8f) * s, h + new Vector2(2, -2.8f) * s, 1.2f * s, 1.1f * s, k.Skin * .9f + new Color(0, 0, 0, 1));
        if (k.Has("hair")) { c.Ball(h.x - 1.2f * s, h.y + 1.6f * s, 3.7f * s, 2.8f * s, k.Metal); c.Limb(h + new Vector2(-3, 1) * s, h + new Vector2(-3.6f, -3) * s, 1.5f * s, .9f * s, k.Metal); }
        if (k.Has("beard")) c.Ball(h.x + 1 * s, h.y - 3 * s, 2.6f * s, 2.8f * s, new Color(.75f, .74f, .72f));
        if (k.Has("helm"))
        {
            c.Ball(h.x, h.y + .6f * s, 4 * s, 4 * s, k.Metal);
            c.Limb(h + new Vector2(0, -.2f) * s, h + new Vector2(3.4f, -.2f) * s, .8f * s, .8f * s, Dark);
            c.Limb(h + new Vector2(-1, 4) * s, h + new Vector2(-5, 3 + (f % 2)) * s, 1.2f * s, .7f * s, k.Glow);
        }
        if (k.Has("hood"))
        {
            c.Ball(h.x - .7f * s, h.y + .7f * s, 4.3f * s, 4.3f * s, k.Cloth);
            c.Limb(h + new Vector2(-2, 3.4f) * s, h + new Vector2(-5.5f, 3.6f) * s, 1.8f * s, .6f * s, k.Cloth);
            c.Ball(h.x + 1.4f * s, h.y - .3f * s, 2.4f * s, 2.7f * s, k.Has("faceless") ? Dark : k.Skin * .8f + new Color(0, 0, 0, 1));
        }
        if (k.Has("hat"))
        {
            c.Limb(h + new Vector2(-5.5f, 2) * s, h + new Vector2(5.5f, 2) * s, 1.1f * s, 1 * s, k.Cloth);
            c.Poly(k.Cloth, h + new Vector2(-3.5f, 2) * s, h + new Vector2(3.5f, 2) * s, h + new Vector2(.5f, 7) * s, h + new Vector2(-3.5f, 10.5f) * s, h + new Vector2(-2.4f, 6.5f) * s);
            c.Limb(h + new Vector2(-3, 3.2f) * s, h + new Vector2(3, 3.2f) * s, .7f * s, .7f * s, k.Glow);
        }
        if (k.Has("feather")) { c.Limb(h + new Vector2(-4.5f, 2) * s, h + new Vector2(4.8f, 2.2f) * s, 1.1f * s, .8f * s, k.Cloth); c.Ball(h.x - .5f * s, h.y + 3 * s, 3 * s, 1.9f * s, k.Cloth); c.Limb(h + new Vector2(-2, 3) * s, h + new Vector2(-6, 7) * s, .9f * s, .5f * s, k.Glow); }
        if (k.Has("mask")) c.Limb(h + new Vector2(-1, -1.8f) * s, h + new Vector2(3, -1.6f) * s, 1.5f * s, 1.3f * s, k.Glow);
        if (k.Has("horns")) for (int i = -1; i <= 1; i += 2) { var a = h + new Vector2(i * 2.2f, 2.6f) * s; var m = a + new Vector2(i * 2.4f, 1.5f) * s; c.Limb(a, m, 1.2f * s, .9f * s, k.Metal * 1.1f); c.Limb(m, m + new Vector2(i * .2f, 3.4f) * s, .9f * s, .4f * s, k.Metal * 1.1f); }
        if (k.Has("crown")) for (int i = -1; i <= 1; i++) c.Limb(h + new Vector2(i * 2.2f, 3) * s, h + new Vector2(i * 2.8f, 6.4f - Mathf.Abs(i)) * s, .9f * s, .4f * s, new Color(.9f, .7f, .3f));
    }

    static void Eyes(PixelCanvas c, Look k, Vector2 h, float s, int f)
    {
        if (f == 12) return;
        bool glow = k.Has("glow");
        int size = Mathf.Max(1, Mathf.RoundToInt(s));
        int x = Mathf.RoundToInt(h.x + .8f * s), y = Mathf.RoundToInt(h.y - (k.Has("helm") ? .6f : .2f) * s);
        var col = glow ? Color.Lerp(k.Glow, Color.white, .35f) : Dark;
        c.Flat(x, y, size, size, col);
        c.Flat(x + 2 * size, y, size, size, col);
    }

    static void Beast(PixelCanvas c, Look k, Pose p, int f)
    {
        float s = k.Size;
        float lift = f == 10 || f == 9 ? 3 * s : 0, crouch = f == 8 || f == 12 ? 2 * s : 0;
        var hip = new Vector2(k.W * .32f + p.X * s, 9 * s + p.Bob * (p.Acting ? s : 1) + lift - crouch);
        var sh = new Vector2(k.W * .62f + p.X * s, 10 * s + (p.Acting ? (p.Bob + p.Rear) * s : p.Bob) + lift * 1.3f - crouch);
        for (int layer = 0; layer < 2; layer++)
            for (int i = 0; i < 2; i++)
            {
                var root = i == 0 ? hip : sh;
                float a = p.Running ? Mathf.Sin(p.Phase + i * 2.2f + layer * Mathf.PI) * .9f : p.Acting ? (i == 0 ? p.Back : p.Front) + (layer == 0 ? .3f : -.05f) : f is 9 or 10 ? (i == 0 ? -1.1f : 1.1f) : (layer == 0 ? .2f : -.1f);
                var knee = root + Down(a, 4.5f * s);
                var foot = knee + Down(a - (i == 0 ? -.5f : .4f), 4.5f * s);
                foot.y = Mathf.Max(1.2f, foot.y);
                var col = layer == 0 ? k.Skin * .6f : k.Skin;
                col.a = 1;
                c.Limb(root, knee, 2.4f * s, 1.5f * s, col);
                c.Limb(knee, foot, 1.5f * s, 1.1f * s, col);
                c.Limb(foot, foot + Vector2.right * 1.4f * s, 1.1f * s, .8f * s, k.Metal);
            }
        if (k.Has("wings"))
        {
            float flap = Mathf.Sin(f * 1.4f) * 4 * s;
            var root = sh + new Vector2(-2, 2) * s;
            c.Poly(k.Cloth, root, root + new Vector2(-6 * s, 14 * s + flap), root + new Vector2(-17 * s, 15 * s + flap), root + new Vector2(-13 * s, 8 * s + flap * .6f), root + new Vector2(-15 * s, 4 * s), root + new Vector2(-8 * s, 3 * s));
            c.Limb(root, root + new Vector2(-6 * s, 14 * s + flap), 1.2f * s, .8f * s, k.Skin);
            c.Limb(root + new Vector2(-6 * s, 14 * s + flap), root + new Vector2(-17 * s, 15 * s + flap), .8f * s, .5f * s, k.Skin);
        }
        c.Limb(hip, sh, 3.4f * s, 4.2f * s, k.Skin);
        var tail = hip + new Vector2(-7, 2 + (p.Running ? 2 : f % 2)) * s;
        c.Limb(hip + Vector2.left * 2 * s, tail, 1.6f * s, .7f * s, k.Skin);
        if (k.Has("wings")) c.Limb(tail, tail + new Vector2(-3, 3) * s, 1 * s, .5f * s, k.Glow);
        for (int i = 0; i < 6; i++) // 등줄기의 갈기나 가시
        {
            var a = Vector2.Lerp(hip, sh, i / 5f) + Vector2.up * 3 * s;
            c.Limb(a, a + new Vector2(-1.5f, k.Has("mane") ? 2.6f + i % 2 : 1.4f) * s, 1.1f * s, .4f * s, k.Has("flame") ? k.Glow : k.Cloth);
        }
        var neck = sh + new Vector2(k.Has("wings") ? 5 : 3, k.Has("wings") ? 6 : 3) * s;
        neck += new Vector2(p.HeadX, p.HeadY) * .5f * s;
        var head = neck + new Vector2(2.5f + p.HeadX * .5f, (f == 8 ? -1 : 1) + p.HeadY * .5f) * s;
        c.Limb(sh, neck, 3.2f * s, 2.5f * s, k.Skin);
        c.Ball(head.x, head.y, 3.3f * s, 2.9f * s, k.Skin);
        float jaw = p.Acting ? p.Jaw : f == 9 ? 2.4f : f == 8 ? 1.2f : .4f;
        c.Limb(head + new Vector2(2, .2f) * s, head + new Vector2(6, 0) * s, 1.7f * s, 1.1f * s, k.Skin);
        c.Limb(head + new Vector2(1.5f, -1.4f) * s, head + new Vector2(5, -1.4f - jaw) * s, 1.1f * s, .7f * s, k.Skin * .8f + new Color(0, 0, 0, 1));
        c.Limb(head + new Vector2(-1, 2) * s, head + new Vector2(-2.6f, 5.6f) * s, 1.3f * s, .4f * s, k.Has("horns") ? k.Metal : k.Skin);
        c.Limb(head + new Vector2(.8f, 2) * s, head + new Vector2(k.Has("horns") ? -1 : .4f, 5.4f) * s, 1.2f * s, .4f * s, k.Has("horns") ? k.Metal : k.Skin);
        Finish(c, k);
        for (int i = 0; i < 2; i++) c.Flat(Mathf.RoundToInt(head.x + (3 + i * 2) * s), Mathf.RoundToInt(head.y - 1.2f * s), 1, Mathf.Max(1, Mathf.RoundToInt(s)), new Color(.95f, .92f, .85f));
        if (f != 12) c.Flat(Mathf.RoundToInt(head.x + s), Mathf.RoundToInt(head.y + .5f * s), Mathf.Max(2, Mathf.RoundToInt(1.6f * s)), Mathf.Max(1, Mathf.RoundToInt(s)), Color.Lerp(k.Glow, Color.white, .3f));
        Extras(c, k, p, head + new Vector2(7, -2) * s);
    }

    static void Spider(PixelCanvas c, Look k, Pose p, int f)
    {
        float s = k.Size, y = 6 * s + (f == 9 ? 3 : f == 8 ? -1 : p.Bob);
        float cx = k.W * .48f + p.X * s;
        for (int layer = 0; layer < 2; layer++)
            for (int i = 0; i < 4; i++)
            {
                float side = i < 2 ? -1 : 1, spread = i % 2 == 0 ? 11 : 7;
                float step = p.Running ? Mathf.Sin(p.Phase + i * 1.6f + layer * Mathf.PI) * 2.5f : 0;
                var root = new Vector2(cx + side * 2 * s, y);
                var knee = root + new Vector2(side * spread * .55f, 6 + (i % 2) * 2) * s;
                var foot = new Vector2(cx + side * spread * s + step, 1.2f + Mathf.Max(0, step) * .5f + (f == 9 && side > 0 ? 6 : 0));
                if (p.Acting && side > 0) // 앞다리를 치켜들었다가 내리찍는다.
                {
                    foot += new Vector2(5 * p.Hit - 3 * p.Pull, 13 * p.Pull) * s;
                    knee += new Vector2(3 * p.Hit, 5 * p.Pull - 1.5f * p.Hit) * s;
                }
                else if (p.Acting) foot.x -= p.X * s; // 뒷다리는 땅을 딛고 있다.
                var col = layer == 0 ? k.Skin * .55f : k.Skin * .85f;
                col.a = 1;
                c.Limb(root, knee, 1.1f * s, .9f * s, col);
                c.Limb(knee, foot, .9f * s, .5f * s, col);
            }
        c.Ball(cx - 5 * s, y + 2 * s, 5.4f * s, 4.4f * s, k.Skin);
        for (int i = 0; i < 3; i++) c.Ball(cx - (7 - i * 2) * s, y + (3.5f - i % 2) * s, 1 * s, 1 * s, k.Glow);
        c.Ball(cx + 2.5f * s, y + .5f * s, 3.4f * s, 3 * s, k.Skin);
        c.Limb(new Vector2(cx + 5 * s, y - 1), new Vector2(cx + 6 * s, y - 3.5f * s), .9f * s, .4f * s, k.Metal);
        Finish(c, k);
        if (f != 12) for (int i = 0; i < 3; i++) c.Flat(Mathf.RoundToInt(cx + (2 + i * 1.5f) * s), Mathf.RoundToInt(y + (1 + i % 2) * s), 1, 1, Color.Lerp(k.Glow, Color.white, .5f));
    }

    static void Bat(PixelCanvas c, Look k, Pose p, int f)
    {
        float s = k.Size, cx = k.W / 2f + p.X * .5f * s, cy = k.H * .45f + p.Pull * 2 * s;
        float flap = p.Acting ? p.Hit > 0 ? -5 * p.Hit + f % 2 * 2 : 8 * p.Pull : f == 9 ? -4 : f == 8 ? 7 : Mathf.Sin(f * Mathf.PI / 3) * 6;
        for (int side = -1; side <= 1; side += 2)
        {
            var r = new Vector2(cx + side * 2 * s, cy + 1);
            var tip = r + new Vector2(side * 12 * s, flap * s);
            var mid = r + new Vector2(side * 6 * s, (flap * .7f + 4) * s);
            c.Poly(k.Cloth, r, mid, tip, tip + new Vector2(-side * 3, -4) * s, r + new Vector2(side * 6 * s, (flap * .3f - 3) * s), r + new Vector2(side * 3, -4) * s);
            c.Limb(r, mid, 1 * s, .8f * s, k.Skin);
            c.Limb(mid, tip, .8f * s, .5f * s, k.Skin);
        }
        c.Ball(cx, cy, 3.3f * s, 3.8f * s, k.Skin);
        for (int side = -1; side <= 1; side += 2) c.Limb(new Vector2(cx + side * 1.6f * s, cy + 2.5f * s), new Vector2(cx + side * 2.8f * s, cy + 6.5f * s), 1.1f * s, .4f * s, k.Skin);
        Finish(c, k);
        c.Flat(Mathf.RoundToInt(cx), Mathf.RoundToInt(cy + 1), 1, 1, k.Glow);
        c.Flat(Mathf.RoundToInt(cx + 2 * s), Mathf.RoundToInt(cy + 1), 1, 1, k.Glow);
        c.Flat(Mathf.RoundToInt(cx + 1), Mathf.RoundToInt(cy - 2), p.Hit > 0 ? 2 : 1, f == 9 || p.Hit > 0 ? 2 : 1, Color.white);
    }

    static void Ghost(PixelCanvas c, Look k, Pose p, int f)
    {
        float s = k.Size, cx = k.W * .55f + p.X * s, top = k.H * .66f + (p.Acting ? p.Pull * 2 : f % 2);
        float trail = p.Acting ? -2 - 10 * p.Hit + 3 * p.Pull : f == 9 ? -9 : p.Running ? -5 : -2;
        for (int i = 9; i >= 0; i--)
        {
            float t = i / 9f;
            var col = k.Cloth;
            col.a = 1;
            c.Ball(cx + trail * t * t + Mathf.Sin(t * 5 + f * 1.05f) * 1.5f * t, top - t * 15 * s, Mathf.Lerp(4.6f, 1, t) * s, Mathf.Lerp(4, 1.6f, t) * s, Color.Lerp(col, k.Glow * .6f + new Color(0, 0, 0, 1), t));
        }
        for (int side = -1; side <= 1; side += 2)
        {
            float a = p.Acting ? .9f + 2.1f * p.Pull + .85f * p.Hit + side * .15f : f == 9 ? 1.6f : f == 8 ? 2.6f : .9f + side * .2f;
            var sh = new Vector2(cx + side * 1.5f * s, top - 4 * s);
            var hand = sh + Down(a, 7 * s);
            c.Limb(sh, hand, 1.6f * s, .9f * s, k.Cloth);
            for (int j = -1; j <= 1; j++) c.Limb(hand, hand + Down(a + j * .5f, 2.6f * s), .7f * s, .4f * s, k.Skin);
        }
        c.Ball(cx + 1.2f * s, top + .2f, 2.9f * s, 3.2f * s, k.Skin);
        Finish(c, k);
        c.Flat(Mathf.RoundToInt(cx + 1), Mathf.RoundToInt(top), 1, 2, k.Glow);
        c.Flat(Mathf.RoundToInt(cx + 3), Mathf.RoundToInt(top), 1, 2, k.Glow);
        c.Flat(Mathf.RoundToInt(cx + 1), Mathf.RoundToInt(top - (p.Hit > 0 ? 4 : 3)), 3, p.Hit > 0 ? 3 : f == 9 ? 2 : 1, Dark);
    }

    static void Eye(PixelCanvas c, Look k, Pose p, int f)
    {
        float s = k.Size, cx = k.W / 2f + p.X * s, cy = k.H * .56f + (p.Acting ? 0 : f % 2);
        float open = p.Acting ? 4.2f - 2.4f * p.Pull + 1.6f * p.Hit : f == 12 ? 1 : f == 8 ? 3 : 5, iris = p.Acting ? 2.6f - .8f * p.Pull + 1.2f * p.Hit : f == 8 ? 2.4f : 3;
        for (int i = 0; i < 7; i++)
        {
            float x = (i - 3) * 2.3f * s;
            var a = new Vector2(cx + x * .7f, cy - 5 * s);
            for (int j = 0; j < 5; j++)
            {
                var b = a + new Vector2(Mathf.Sin(j * 1.1f + i + f * 1.05f) * 1.4f + (i - 3) * (.55f * p.Hit - .35f * p.Pull), -1.9f + .7f * p.Hit) * s;
                c.Limb(a, b, (1.4f - j * .2f) * s, (1.2f - j * .2f) * s, k.Cloth);
                a = b;
            }
        }
        c.Ball(cx, cy, 8 * s, 8 * s, k.Skin);
        if (k.Has("many"))
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2 + .4f;
                var stalk = new Vector2(cx, cy) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (10.5f + Mathf.Sin(f + i)) * s;
                c.Limb(new Vector2(cx, cy) + (stalk - new Vector2(cx, cy)) * .7f, stalk, 1 * s, 1 * s, k.Cloth);
                c.Ball(stalk.x, stalk.y, 1.9f * s, 1.9f * s, new Color(.9f, .85f, .8f));
                c.Ball(stalk.x + .5f * s, stalk.y, .9f * s, .9f * s, k.Glow);
            }
        c.Ball(cx + 1.6f * s, cy, 5.2f * s, open * s, new Color(.92f, .86f, .82f));
        if (f != 12)
        {
            c.Ball(cx + 3 * s, cy, 3 * s, iris * s, k.Glow);
            c.Ball(cx + 3.6f * s, cy, (1.1f - .5f * p.Hit) * s, Mathf.Min(2.3f, iris * .8f) * s, Dark);
        }
        Finish(c, k);
        c.Flat(Mathf.RoundToInt(cx + 1.8f * s), Mathf.RoundToInt(cy + 1.4f * s), Mathf.Max(1, (int)s), Mathf.Max(1, (int)s), Color.white);
        if (p.Acting && p.Charge > .3f) Orb(c, new Vector2(cx + 4.5f * s, cy), (.4f + 1.5f * p.Charge) * Mathf.Sqrt(s), k.Glow);
    }

    static void Crawler(PixelCanvas c, Look k, Pose p, int f)
    {
        float s = k.Size, cx = k.W * .45f + p.X * s;
        for (int i = 0; i < 6; i++)
        {
            float x = cx + (i - 2.5f) * 4 * s, wave = p.Running ? Mathf.Sin(p.Phase + i) * 2 : 0;
            c.Limb(new Vector2(x, 6 * s), new Vector2(x + 2 * s + wave - p.X * .7f * s, 1.4f), 2 * s, .9f * s, k.Cloth);
        }
        c.Ball(cx, 8 * s + p.Bob, 9 * s, 6.5f * s, k.Skin);
        for (int i = 0; i < 3; i++) // 등에서 자란 촉수
        {
            var a = new Vector2(cx + (i - 1) * 4 * s, 12 * s);
            for (int j = 0; j < 5; j++)
            {
                float reach = p.Acting ? -1.7f * p.Pull + 3.1f * p.Hit + Mathf.Sin(j + i * 2 + f) * .3f : f == 9 ? 2.4f : f == 8 ? -1.4f : Mathf.Sin(j + i * 2 + f) * .9f;
                var b = a + new Vector2(reach, p.Acting ? 1.9f - (1.2f + j * .55f) * p.Hit : f == 9 ? .5f : 1.9f) * s;
                c.Limb(a, b, (1.7f - j * .22f) * s, (1.5f - j * .22f) * s, k.Cloth);
                a = b;
            }
        }
        c.Ball(cx + 4 * s, 7 * s, 4 * s, (p.Acting ? 2.4f + 2.2f * p.Hit : f == 9 ? 4 : 2.4f) * s, Dark);
        for (int i = 0; i < 5; i++) c.Limb(new Vector2(cx + (1.4f + i * 1.3f) * s, (f == 9 || p.Hit > .3f ? 10.5f : 9) * s), new Vector2(cx + (1.6f + i * 1.3f) * s, (f == 9 || p.Hit > .3f ? 8.5f : 7.4f) * s), .6f * s, .3f, new Color(.95f, .9f, .8f));
        Finish(c, k);
        for (int i = 0; i < 3; i++) c.Flat(Mathf.RoundToInt(cx + (i * 2 - 3) * s), Mathf.RoundToInt((10 + i % 2) * s), 2, 1, k.Glow);
    }
}
