using System;
using System.Linq;
using UnityEngine;

/// 공격 동작 아홉 장의 자세. 준비 0~3, 타격 4~6, 거두기 7~8
public static partial class CreatureArt
{
    static float tilt; // 방금 그린 무기 각도
    static Vector2 hand, tip, shoulder; // 방금 그린 앞손, 무기 끝, 앞어깨

    public static byte[] AttackSheet(Look k, Act act)
    {
        int padX = Mathf.CeilToInt(k.W * (k.Has("greatsword") || k.Has("scythe") ? .5f : .36f)), padY = Mathf.CeilToInt(k.H * .3f); // 크게 휘두를 자리
        int w = k.W + padX * 2;
        var c = new PixelCanvas(w * Moves.FrameCount, k.H + padY);
        for (int i = 0; i < Moves.FrameCount; i++)
        {
            c.Frame(i, w, padX);
            var p = k.Shape == "human" ? HumanPose(act, i) : CreaturePose(k.Shape, act, i);
            p.Acting = true;
            Paint(c, k, p, 100 + i);
        }
        return c.Png();
    }

    // 몸 이동, 높이, 기울기, 보폭, 무릎, 앞팔, 앞팔꿈치, 무기 각도, 뒷팔, 뒷팔꿈치. 각도는 아래가 0, 앞이 π/2, 위가 π
    static Pose H(float x, float bob, float lean, float step, float bend, float armA, float elbowA, float blade, float armB, float elbowB) =>
        new() { X = x, Bob = bob, Lean = lean, Step = step, Bend = bend, ArmA = armA, ElbowA = elbowA, Blade = blade, ArmB = armB, ElbowB = elbowB };

    static Pose HumanPose(Act act, int i)
    {
        Pose p;
        switch (act)
        {
            case Act.Slash: // 어깨 뒤로 젖혔다가 앞으로 내려 벤다.
                p = i switch
                {
                    0 => H(-.5f, -.5f, -.08f, .1f, .1f, 1.3f, .5f, 3, -.3f, .4f),
                    1 => H(-1, -1, -.18f, .15f, .2f, 2.1f, .6f, 3.9f, 0, .5f),
                    2 => H(-1.6f, -1.5f, -.28f, .2f, .3f, 2.6f, .7f, 4.5f, .5f, .5f),
                    3 => H(-2, -2, -.34f, .25f, .35f, 2.8f, .7f, 4.8f, .8f, .5f),
                    4 => H(2, -1, .3f, .5f, .25f, 1.6f, .2f, 1.75f, -.9f, .4f),
                    5 => H(3, -2, .46f, .6f, .3f, .95f, .2f, .95f, -1.2f, .4f),
                    6 => H(3, -2, .42f, .6f, .3f, .7f, .3f, .65f, -1.1f, .4f),
                    7 => H(1.5f, -1, .22f, .35f, .2f, .5f, .4f, 1.2f, -.6f, .4f),
                    _ => H(.5f, -.5f, .06f, .15f, .1f, .35f, .45f, 1.9f, -.3f, .4f),
                };
                p.Smear = i == 4 ? 4.4f : i == 5 ? 2.6f : 0;
                return p;
            case Act.Upper: // 아래로 끌었다가 올려 벤다.
                p = i switch
                {
                    0 => H(0, -1, .1f, .3f, .2f, .3f, .3f, 1, -.6f, .4f),
                    1 => H(-.5f, -2, .2f, .35f, .3f, -.2f, .2f, .1f, -.2f, .5f),
                    2 => H(-1, -2.6f, .28f, .4f, .4f, -.7f, .2f, -.5f, .4f, .6f),
                    3 => H(-1, -3, .32f, .4f, .4f, -.9f, .2f, -.8f, .7f, .6f),
                    4 => H(2, -1, .12f, .5f, .2f, 1.1f, .2f, 1.4f, -.5f, .4f),
                    5 => H(2.5f, 0, -.1f, .5f, .1f, 2.1f, .2f, 2.6f, -.9f, .3f),
                    6 => H(2.5f, 0, -.14f, .45f, .1f, 2.4f, .3f, 3.2f, -1, .3f),
                    7 => H(1.5f, -.5f, -.05f, .3f, .1f, 1.8f, .4f, 3, -.6f, .4f),
                    _ => H(.5f, -.5f, 0, .15f, .1f, .9f, .45f, 2.6f, -.3f, .4f),
                };
                p.Smear = i == 4 ? -.6f : i == 5 ? .8f : 0;
                return p;
            case Act.Smash: // 두 손으로 높이 들어 바닥까지 내리친다.
                p = i switch
                {
                    0 => H(-.5f, 0, -.05f, .1f, 0, 1.8f, .4f, 2.9f, 1.6f, .4f),
                    1 => H(-1, .5f, -.15f, .15f, 0, 2.5f, .4f, 3.5f, 2.3f, .4f),
                    2 => H(-1.4f, 1, -.22f, .2f, 0, 2.9f, .3f, 3.9f, 2.8f, .3f),
                    3 => H(-1.6f, 1.2f, -.28f, .2f, 0, 3, .3f, 4.2f, 2.9f, .3f),
                    4 => H(3, -3, .5f, .6f, .4f, 1.1f, .1f, 1.2f, 1.2f, .1f),
                    5 => H(3.4f, -4, .62f, .7f, .5f, .8f, .1f, .95f, .95f, .1f),
                    6 => H(3.4f, -3.8f, .6f, .7f, .5f, .8f, .1f, .92f, .9f, .1f),
                    7 => H(2, -2, .32f, .4f, .3f, .7f, .4f, 1.3f, .5f, .4f),
                    _ => H(.7f, -1, .1f, .2f, .15f, .4f, .45f, 1.9f, 0, .4f),
                };
                p.Smear = i == 4 ? 3.8f : i == 5 ? 1.9f : 0;
                return p;
            case Act.Shoot: // 활을 들고 시위를 당겼다가 놓는다.
                p = i switch
                {
                    0 => H(0, 0, .05f, .15f, .1f, .7f, .3f, 0, .5f, .5f),
                    1 => H(0, -.5f, 0, .25f, .1f, 1.2f, .2f, 0, .9f, .5f),
                    2 => H(-.5f, -.8f, -.08f, .35f, .15f, 1.35f, .15f, 0, -.3f, 2.4f),
                    3 => H(-1, -1, -.14f, .4f, .2f, 1.4f, .15f, 0, -.9f, 3.1f),
                    4 => H(.5f, -1, .02f, .4f, .2f, 1.42f, .15f, 0, -1.4f, 1.8f),
                    5 => H(0, -.8f, -.06f, .35f, .15f, 1.55f, .1f, 0, -1.5f, 1),
                    6 => H(0, -.5f, -.03f, .3f, .1f, 1.4f, .15f, 0, -1.2f, .8f),
                    7 => H(0, -.3f, 0, .2f, .1f, 1, .3f, 0, -.7f, .5f),
                    _ => H(0, 0, 0, .1f, 0, .6f, .4f, 0, -.3f, .4f),
                };
                p.Draw = i == 2 ? .55f : i == 3 ? 1 : 0;
                p.Loaded = i is >= 1 and <= 3;
                return p;
            case Act.Throw: // 뒤로 크게 돌려 머리 위로 던진다.
                p = i switch
                {
                    0 => H(0, -.5f, .05f, .15f, .1f, .5f, .5f, 1.6f, .4f, .4f),
                    1 => H(-.8f, -1.5f, -.05f, .25f, .25f, -.6f, .2f, 0, 1, .4f),
                    2 => H(-1.4f, -1.5f, -.25f, .35f, .3f, 3.4f, .5f, 4, 1.5f, .2f),
                    3 => H(-1.8f, -1.8f, -.36f, .4f, .35f, 3.8f, .4f, 4.4f, 1.7f, .1f),
                    4 => H(1.8f, -.5f, .25f, .5f, .2f, 2, .1f, 2, -.4f, .5f),
                    5 => H(2.6f, -1.5f, .42f, .6f, .3f, 1.2f, .1f, 1.3f, -1, .4f),
                    6 => H(2.4f, -1.5f, .38f, .55f, .3f, .7f, .2f, .9f, -1, .4f),
                    7 => H(1.2f, -1, .2f, .3f, .2f, .5f, .4f, 1.3f, -.5f, .4f),
                    _ => H(.4f, -.5f, .05f, .15f, .1f, .35f, .45f, 1.8f, -.2f, .4f),
                };
                p.Loaded = i is <= 3 or 8;
                return p;
            case Act.Cast: // 힘을 끌어올려 앞으로 터뜨린다.
                p = i switch
                {
                    0 => H(0, -.5f, .04f, .1f, .1f, 1.3f, .4f, 3, .6f, .6f),
                    1 => H(-.4f, 0, -.05f, .1f, 0, 1.8f, .4f, 3.1f, 1.2f, .6f),
                    2 => H(-.8f, .5f, -.14f, .15f, 0, 2.3f, .3f, 3.2f, 1.8f, .5f),
                    3 => H(-1, .8f, -.2f, .15f, 0, 2.6f, .2f, 3.3f, 2.3f, .4f),
                    4 => H(2, -1.5f, .32f, .45f, .3f, 1.5f, .1f, 1.9f, 1.3f, .1f),
                    5 => H(2, -1.8f, .3f, .45f, .3f, 1.6f, .1f, 2, 1.4f, .1f),
                    6 => H(2, -1.5f, .26f, .45f, .3f, 1.65f, .1f, 2.1f, 1.5f, .1f),
                    7 => H(1, -1, .12f, .3f, .2f, 1, .3f, 2.4f, .7f, .3f),
                    _ => H(.3f, -.5f, .04f, .15f, .1f, .6f, .4f, 2.5f, .1f, .4f),
                };
                p.Charge = new[] { .1f, .4f, .7f, 1, 1.5f, 1.1f, 1.25f, .3f, 0 }[i];
                return p;
            case Act.Charge: // 몸을 뒤로 뺐다가 앞으로 처박고 달린다.
                if (i is >= 4 and <= 6)
                {
                    float phase = (i - 4) / 3f * Mathf.PI * 2;
                    p = H(2, -1.5f + Mathf.Abs(Mathf.Sin(phase)), .68f, 0, 0, 1.2f, .4f, 1.75f, 1, .7f);
                    (p.Running, p.Phase) = (true, phase);
                    return p;
                }
                return i switch
                {
                    0 => H(-.5f, -1, -.05f, .2f, .2f, .3f, .5f, 1.8f, -.4f, .5f),
                    1 => H(-1.4f, -1.8f, -.16f, .35f, .35f, -.1f, .7f, 1.7f, -.8f, .6f),
                    2 => H(-2.2f, -2.6f, -.05f, .45f, .45f, -.5f, .9f, 1.6f, -1.1f, .7f),
                    3 => H(-2.6f, -3.2f, .2f, .5f, .5f, -.7f, 1, 1.6f, -1.2f, .8f),
                    7 => H(1.5f, -2, -.2f, .5f, .3f, .7f, .5f, 1.9f, .4f, .5f),
                    _ => H(.5f, -1, -.05f, .2f, .15f, .35f, .45f, 2.1f, -.2f, .4f),
                };
            case Act.Leap: // 웅크렸다 뛰어올라 떨어지며 내리찍는다. 4 솟구침, 5 낙하, 6 착지
                p = i switch
                {
                    0 => H(0, -1, .1f, .15f, .2f, .1f, .4f, 1.6f, -.3f, .4f),
                    1 => H(0, -2.2f, .2f, .25f, .4f, -.3f, .4f, 1, -.7f, .4f),
                    2 => H(0, -3.4f, .3f, .3f, .6f, -.7f, .4f, .4f, -1, .4f),
                    3 => H(0, -4.2f, .38f, .35f, .7f, -1, .4f, .1f, -1.2f, .4f),
                    4 => H(0, 1, -.16f, 0, 0, 2.6f, .3f, 3.7f, 2.3f, .3f),
                    5 => H(0, 1, .12f, 0, 0, 3, .3f, 4.1f, 2.8f, .3f),
                    _ => HumanPose(Act.Smash, i == 6 ? 5 : i),
                };
                if (i is 4 or 5) p.Air = i == 4 ? 1 : .6f;
                if (i == 6) (p.X, p.Smear) = (1, 3.4f);
                return p;
            case Act.Dive: // 공중에서 몸을 젖혔다가 손톱을 앞세워 내리꽂는다.
                p = i switch
                {
                    0 => H(0, 0, -.1f, 0, 0, 1.4f, .5f, 0, 1.1f, .5f),
                    1 => H(-.8f, .5f, -.22f, 0, 0, 2, .6f, 0, 1.7f, .6f),
                    2 => H(-1.4f, 1, -.32f, 0, 0, 2.5f, .7f, 0, 2.2f, .7f),
                    3 => H(-1.8f, 1.4f, -.38f, 0, 0, 2.8f, .7f, 0, 2.5f, .7f),
                    4 or 5 or 6 => H(1.5f, 0, .95f, 0, 0, 1.75f + i % 2 * .15f, .1f, 0, 2.05f - i % 2 * .15f, .1f),
                    7 => H(.8f, 0, .4f, 0, 0, 1, .4f, 0, .6f, .4f),
                    _ => H(0, 0, .15f, 0, 0, .5f, .4f, 0, 0, .4f),
                };
                p.Air = 1;
                return p;
            case Act.Breath: // 숨을 들이켰다가 앞으로 내뿜는다.
                p = i switch
                {
                    0 => H(-.4f, 0, -.08f, .15f, 0, .1f, .5f, 1.6f, -.3f, .4f),
                    1 => H(-1, .4f, -.2f, .2f, 0, -.3f, .5f, 1.2f, -.7f, .4f),
                    2 => H(-1.6f, .8f, -.3f, .25f, .1f, -.7f, .5f, .8f, -1, .4f),
                    3 => H(-2, 1, -.38f, .3f, .1f, -.9f, .5f, .6f, -1.2f, .4f),
                    4 or 5 or 6 => H(2, -2 + i % 2 * .6f, .45f, .55f, .35f, -.9f, .4f, .7f, -1.3f, .4f),
                    7 => H(1, -1, .2f, .3f, .2f, -.3f, .4f, 1.2f, -.7f, .4f),
                    _ => H(.3f, -.5f, .05f, .15f, .1f, .1f, .45f, 1.8f, -.3f, .4f),
                };
                p.Mouth = true;
                p.Charge = new[] { .1f, .4f, .7f, 1, 1.3f, .9f, 1.15f, .3f, 0 }[i];
                return p;
            default: // 웅크렸다가 두 팔을 벌리고 포효한다.
                return i switch
                {
                    0 => H(0, -1, .12f, .15f, .2f, .8f, .8f, 2, .6f, .8f),
                    1 => H(0, -2, .24f, .2f, .35f, 1, 1.1f, 2.2f, .8f, 1.1f),
                    2 or 3 => H(0, -3, .34f, .25f, .5f, 1.1f, 1.3f, 2.4f, .9f, 1.3f),
                    4 => H(0, .6f, -.25f, .4f, 0, 2, .3f, 2.8f, -2, -.3f),
                    5 => H(0, 1, -.32f, .4f, 0, 2.2f, .3f, 3, -2.2f, -.3f),
                    6 => H(.5f, .8f, -.3f, .4f, 0, 2.1f, .3f, 2.9f, -2.1f, -.3f),
                    7 => H(0, 0, -.12f, .25f, 0, 1.2f, .4f, 2.5f, -1.2f, 0),
                    _ => H(0, -.5f, 0, .15f, 0, .6f, .45f, 2.3f, -.5f, .3f),
                };
        }
    }

    // 몸 이동, 높이, 앞몸 들기, 앞다리, 뒷다리, 턱, 머리 앞뒤, 머리 위아래
    static Pose B(float x, float bob, float rear, float front, float back, float jaw, float headX, float headY) =>
        new() { X = x, Bob = bob, Rear = rear, Front = front, Back = back, Jaw = jaw, HeadX = headX, HeadY = headY };

    static Pose CreaturePose(string shape, Act act, int i)
    {
        float pull = new[] { .25f, .55f, .85f, 1, 0, 0, 0, 0, 0 }[i], hit = new[] { 0, 0, 0, 0, .8f, 1, .9f, .5f, .15f }[i]; // 당긴 정도와 내지른 정도
        if (shape != "beast")
        {
            float x = shape switch { "eye" => pull * .8f - hit * 2, "crawler" => -2.5f * pull + 3.5f * hit, _ => -3 * pull + 4.5f * hit };
            return new Pose { X = x, Pull = pull, Hit = hit, Bob = shape == "spider" ? pull * 2.5f - hit : 0, Charge = act == Act.Dive || act == Act.Slash ? 0 : i is 5 ? 1.2f : pull + hit };
        }
        switch (act)
        {
            case Act.Charge:
                if (i is >= 4 and <= 6)
                {
                    float phase = (i - 4) / 3f * Mathf.PI * 2;
                    return new Pose { Running = true, Phase = phase, X = 2, Bob = Mathf.Sin(phase) * 1.2f, Rear = Mathf.Cos(phase) * 1.6f - 1, Jaw = 1.6f, HeadX = 2, HeadY = -3 };
                }
                return B(-3 * pull + hit * 2, -1.2f * pull, -2.5f * pull, i % 2 == 0 ? .9f : -.3f, .3f * pull, .4f + pull, -1 * pull, -3.5f * pull);
            case Act.Breath:
                var breath = i is >= 4 and <= 6 ? B(2, -.5f, -1 + i % 2 * .5f, .5f, -.4f, 3.4f, 4, -1.5f + i % 2) : B(-2 * pull + hit * 2, 0, 1.5f * pull, .2f, .1f, .4f + 1.4f * pull, -4 * pull + 3 * hit, 3.5f * pull);
                (breath.Mouth, breath.Charge) = (true, new[] { .1f, .4f, .8f, 1.1f, 1.3f, .9f, 1.15f, .3f, 0 }[i]);
                return breath;
            case Act.Leap:
                return i switch
                {
                    0 => B(-.5f, -.5f, -1, .3f, .1f, .6f, 0, -.5f),
                    1 => B(-1.5f, -1, -2.4f, .5f, .2f, .9f, -.5f, -1),
                    2 => B(-2.5f, -1.6f, -3.4f, .75f, .3f, 1.3f, -1, -1),
                    3 => B(-3, -2, -3.8f, .85f, .35f, 1.7f, -1.2f, -.5f),
                    4 => B(1.5f, 2, 4.5f, 1.25f, -1.2f, 2.2f, 1, 1),
                    5 => B(2.5f, 3, 0, 1.05f, -1.45f, 3.1f, 1.8f, -1),
                    6 => B(2, -1, -2.6f, .65f, -.4f, .2f, 1.8f, -2),
                    7 => B(1, -.8f, -1.4f, .4f, -.2f, .4f, .8f, -1),
                    _ => B(.3f, -.3f, -.4f, .2f, 0, .4f, .2f, -.3f),
                };
            default: // 머리를 숙였다가 치켜들고 울부짖는다.
                var roar = B(-1.5f * pull, -.8f * pull, -2 * pull + 2.2f * hit, .3f, 0, .4f + .6f * pull + 3 * hit, -1 * pull - 1.5f * hit + (i == 6 ? .6f : 0), -3 * pull + 4.5f * hit);
                if (act == Act.Cast) (roar.Mouth, roar.Charge) = (true, pull * .8f + hit);
                return roar;
        }
    }

    // ───────── 공격에만 있는 그림 ─────────

    static void Extras(PixelCanvas c, Look k, Pose p, Vector2 mouth)
    {
        if (!p.Acting) return;
        if (p.Smear != 0) Smear(c, k, p);
        if (p.Charge <= 0) return;
        bool staff = k.Has("staff") || k.Has("scythe");
        Orb(c, p.Mouth ? mouth : staff ? tip : hand + (hand - shoulder).normalized * 3 * k.Size, (1 + 2 * p.Charge) * Mathf.Sqrt(k.Size), k.Glow);
    }

    /// 모이는 기운. 가운데는 희고 둘레로 빛이 번진다.
    static void Orb(PixelCanvas c, Vector2 at, float r, Color color)
    {
        for (int y = Mathf.FloorToInt(at.y - r * 2.2f); y <= at.y + r * 2.2f; y++)
            for (int x = Mathf.FloorToInt(at.x - r * 2.2f); x <= at.x + r * 2.2f; x++)
            {
                float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), at) / r;
                if (d < .55f) c.Set(x, y, Color.Lerp(color, Color.white, .85f));
                else if (d < 1) c.Set(x, y, Color.Lerp(color, Color.white, .3f));
                else if (d < 2.2f && (d < 1.5f || (x + y) % 2 == 0)) Over(c, x, y, color, d < 1.5f ? .5f : .3f);
            }
    }

    /// 무기가 지나간 길에 남는 초승달. 끝으로 갈수록 가늘고 흐리다.
    static void Smear(PixelCanvas c, Look k, Pose p)
    {
        bool armed = tip != hand;
        var middle = armed ? hand : shoulder;
        float radius = armed ? Vector2.Distance(tip, hand) : Vector2.Distance(hand, shoulder) + 2.5f * k.Size;
        float to = armed ? tilt : p.ArmA + p.ElbowA * .5f, from = to + (p.Smear - (armed ? tilt : p.Blade)) * (armed ? 1 : .6f);
        for (int y = Mathf.FloorToInt(middle.y - radius); y <= middle.y + radius; y++)
            for (int x = Mathf.FloorToInt(middle.x - radius); x <= middle.x + radius; x++)
            {
                var v = new Vector2(x + .5f, y + .5f) - middle;
                float d = v.magnitude / radius, angle = Mathf.Atan2(v.x, -v.y), low = Mathf.Min(from, to);
                angle = low + Mathf.Repeat(angle - low, Mathf.PI * 2);
                float t = Mathf.InverseLerp(from, to, angle);
                if (d > 1 || angle > Mathf.Max(from, to) || d < 1 - .55f * t) continue;
                float a = Mathf.Ceil(t * (d > .9f ? 1.1f : .7f) * 4) / 4 * .8f;
                Over(c, x, y, Color.Lerp(k.Glow, Color.white, d > .88f ? .75f : .35f), Mathf.Clamp01(a));
            }
    }

    static void Over(PixelCanvas c, int x, int y, Color color, float alpha)
    {
        var old = c.Get(x, y);
        c.Set(x, y, old.a > .9f ? Color.Lerp(old, new Color(color.r, color.g, color.b, 1), alpha * .5f) : new Color(color.r, color.g, color.b, Mathf.Max(old.a, alpha)));
    }
}
