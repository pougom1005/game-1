using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using static Tape.Wave;

/// 게임의 모든 효과음과 배경 음악을 코드로 만들어 Resources/Audio 에 저장한다.
/// 같은 이름의 WAV로 바꿔 넣으면 게임에서 바로 그 소리가 난다.
public static class SoundGenerator
{
    const string Folder = "Assets/_Game/Resources/Audio";

    [MenuItem("Game/소리 다시 만들기 (기존 소리 덮어씀)")]
    static void Menu()
    {
        if (EditorUtility.DisplayDialog("소리", "Resources/Audio 의 소리를 모두 다시 만듭니다. 직접 바꾼 소리도 덮어씁니다.", "만들기", "취소")) Generate();
    }

    public static void Generate()
    {
        Directory.CreateDirectory(Folder);
        Combat();
        Moving();
        Monsters();
        Things();
        Music();
        AssetDatabase.Refresh();
    }

    static void Make(string name, float seconds, Action<Tape> draw, float peak = .8f)
    {
        var t = new Tape(seconds, 44100, false, name.Length * 131 + name[0] * 7 + name[^1]);
        draw(t);
        t.Save($"{Folder}/{name}.wav", 0, peak);
    }

    // ───────── 무기와 마법 ─────────

    static void Combat()
    {
        Make("swing", .24f, t => t.Noise(0, .2f, 900, 3200, 1, 1.6f, .05f, 1.6f).Noise(.02f, .16f, 3800, 1600, .4f, 2, .03f, 2), .5f);
        Make("swing_heavy", .42f, t => t.Noise(0, .38f, 260, 1100, 1, 1.5f, .13f, 1.5f).Noise(.08f, .26f, 1500, 500, .5f, 2, .05f, 1.4f).Tone(.06f, .3f, 95, 55, .35f, 1.5f, Sine, .06f), .65f);
        Make("stab", .16f, t => t.Noise(0, .13f, 2400, 5600, 1, 2.2f, .015f, 2.2f).Tone(0, .1f, 2600, 1500, .12f, 3), .45f);
        Make("draw", .5f, t => { for (int i = 0; i < 14; i++) t.Noise(i * .032f, .03f, 700 + i * 45, 500 + i * 45, .3f + i * .04f, 2, .002f, 5); t.Tone(0, .48f, 90, 150, .25f, .6f, Triangle, .1f); }, .35f);
        Make("ready", .4f, t => t.Bell(0, .38f, 1320, .6f, true).Bell(.03f, .3f, 1980, .3f), .4f);
        Make("bow", .34f, t => t.Pluck(0, .3f, 130, .9f, .3f).Noise(0, .2f, 3400, 1200, .7f, 2.5f, .004f, 1.4f).Tone(0, .06f, 420, 120, .5f), .6f);
        Make("crossbow", .4f, t => t.Noise(0, .05f, 1800, 700, 1, 2, .001f, 1).Tone(0, .14f, 240, 70, .9f, 2, Triangle).Noise(.03f, .24f, 4200, 1500, .5f, 2, .01f, 1.5f).Tone(.05f, .08f, 900, 600, .2f, 3, Square), .7f);
        Make("magic", .5f, t => t.Tone(0, .34f, 330, 880, .5f, 1.6f, Sine, .02f, .02f, 22).Tone(.02f, .4f, 660, 1480, .28f, 2, Triangle, .02f, .03f, 17).Noise(0, .3f, 1400, 5200, .35f, 2, .03f, 3).Reverb(.6f, .5f), .5f);
        Make("magic_page", .36f, t => t.Noise(0, .07f, 3000, 5200, .6f, 1.5f, .02f, 1).Tone(.04f, .24f, 740, 1175, .5f, 2, Sine, .01f, .02f, 25).Tone(.06f, .22f, 1480, 1760, .2f, 2).Reverb(.5f, .35f), .42f);
        Make("hit", .22f, t => t.Noise(0, .07f, 2600, 500, 1, 2, .001f, .8f).Tone(0, .16f, 190, 60, 1, 2).Noise(.01f, .14f, 900, 300, .7f, 2.5f, .002f, .7f), .65f);
        Make("crit", .5f, t => t.Noise(0, .1f, 4200, 600, 1.1f, 2, .001f, .8f).Tone(0, .26f, 220, 42, 1.3f, 1.8f).Bell(.005f, .42f, 1150, .35f, true).Noise(.02f, .24f, 800, 200, .8f, 2, .002f, .7f).Drive(1.4f), .8f);
        Make("wood", .2f, t => t.Noise(0, .06f, 1500, 600, .9f, 2, .001f, 1.2f).Tone(0, .11f, 260, 150, .8f, 2.4f, Triangle).Noise(.05f, .1f, 2400, 1400, .25f, 2, .002f, 2), .55f);
        Make("shatter", .7f, t => { t.Noise(0, .12f, 3000, 700, 1, 2, .001f, .8f).Tone(0, .16f, 150, 60, .9f); for (int i = 0; i < 16; i++) t.Bell(t.Next(.01f, .4f), t.Next(.08f, .2f), t.Next(1500, 4200), t.Next(.05f, .16f), true); }, .6f);
        Make("break", .8f, t => { t.Noise(0, .3f, 1100, 180, 1.1f, 1.8f, .002f, .7f).Tone(0, .3f, 120, 38, 1); for (int i = 0; i < 12; i++) t.Noise(t.Next(.08f, .55f), .05f, t.Next(500, 1800), t.Next(200, 600), t.Next(.2f, .5f), 2, .002f, 1.4f); }, .75f);
        Make("explode", 1.1f, t => t.Noise(0, 1, 1600, 70, 1.4f, 2.2f, .002f, .7f, false).Tone(0, .6f, 130, 28, 1.3f, 1.7f).Noise(0, .12f, 3800, 900, .7f, 2, .001f, .8f).Drive(1.6f).Reverb(.35f, .9f), .85f);
        Make("quake", 1.2f, t => { t.Tone(0, .8f, 85, 25, 1.6f, 1.5f).Noise(0, .9f, 700, 60, 1.2f, 1.8f, .002f, .7f, false); for (int i = 0; i < 14; i++) t.Noise(t.Next(.1f, .8f), .06f, t.Next(400, 1500), 260, t.Next(.12f, .35f), 2, .002f, 1.4f); t.Drive(1.5f).Reverb(.3f, .8f); }, .9f);
        Make("zap", .32f, t => { for (int i = 0; i < 9; i++) t.Noise(i * .024f + t.Next(0, .01f), .03f, t.Next(3000, 6500), t.Next(1500, 3000), t.Next(.4f, 1), 2, .001f, 1.6f); t.Tone(0, .2f, 1900, 110, .4f, 2, Saw); }, .5f);
        Make("fire", .8f, t => { t.Noise(0, .7f, 500, 1500, 1, 1.4f, .08f, .8f).Noise(0, .6f, 240, 110, .8f, 1.5f, .05f, .8f, false); for (int i = 0; i < 16; i++) t.Noise(t.Next(.05f, .7f), .015f, t.Next(1800, 4500), 1400, t.Next(.2f, .7f), 2, .001f, 2); }, .55f);
        Make("ice", .5f, t => { for (int i = 0; i < 7; i++) t.Bell(i * .035f, .3f, 1700 + i * 230 + t.Next(-80, 80), .3f, true); t.Noise(0, .25f, 5200, 3000, .4f, 2, .01f, 1.5f); }, .45f);
        Make("freeze", .7f, t => { for (int i = 0; i < 12; i++) t.Bell(t.Next(0, .2f), .4f, t.Next(1400, 3800), .25f, true); t.Noise(0, .35f, 2200, 5800, .8f, 1.5f, .05f, 1.2f).Tone(0, .2f, 300, 90, .5f); }, .55f);
        Make("dark", .7f, t => t.Tone(0, .6f, 190, 70, .8f, 1.4f, Saw, .08f, .05f, 9).Tone(0, .6f, 285, 98, .4f, 1.4f, Triangle, .08f, .04f, 7).Noise(0, .6f, 300, 900, .6f, 1.5f, .15f, 2).Reverb(.7f, .8f), .5f);
        Make("skill", .7f, t => t.Noise(0, .45f, 500, 4200, .8f, 1.4f, .16f, 1.4f).Tone(0, .5f, 147, 294, .6f, 1.4f, Triangle, .08f).Tone(.05f, .5f, 440, 587, .3f, 1.8f).Reverb(.6f, .7f), .55f);
        Make("wave", .55f, t => t.Noise(0, .45f, 700, 3600, 1, 1.6f, .04f, 1.3f).Tone(0, .4f, 520, 180, .4f, 1.6f, Saw).Bell(.02f, .4f, 880, .2f, true).Reverb(.4f, .5f), .65f);
        Make("vanish", .5f, t => t.Noise(0, .34f, 4200, 380, 1, 1.4f, .02f, 1.6f).Tone(0, .3f, 620, 90, .5f, 1.6f, Triangle).Noise(.18f, .24f, 500, 3600, .5f, 2, .12f, 1.5f).Reverb(.5f, .5f), .55f);
        Make("meteor", .75f, t => t.Tone(0, .6f, 1500, 210, .5f, .8f, Sine, .05f, .02f, 28).Noise(0, .62f, 3800, 600, .9f, .9f, .1f, 1.3f), .45f);
        Make("circle", 1.2f, t => { float[] notes = { 294, 440, 587, 880 }; for (int i = 0; i < 4; i++) t.Tone(i * .08f, .9f, notes[i], notes[i], .4f, 1.6f, Sine, .05f, .006f, 5); t.Noise(0, .7f, 900, 4600, .3f, 1.5f, .2f, 2).Reverb(.8f, 1); }, .5f);
        Make("deny", .24f, t => t.Tone(0, .1f, 180, 165, .7f, 1.5f, Square).Tone(.1f, .12f, 135, 120, .7f, 1.5f, Square), .3f);
    }

    // ───────── 플레이어의 몸 ─────────

    static void Moving()
    {
        Make("step", .12f, t => t.Noise(0, .05f, 700, 260, 1, 2, .002f, .8f).Tone(0, .07f, 120, 60, .7f).Noise(.02f, .07f, 2400, 1500, .16f, 2, .01f, 1), .3f);
        Make("ladder", .12f, t => t.Tone(0, .07f, 330, 240, .8f, 2.4f, Triangle).Noise(0, .05f, 1200, 700, .6f, 2, .001f, 1.6f), .28f);
        Make("jump", .2f, t => t.Noise(0, .16f, 600, 1700, 1, 1.8f, .03f, 1.2f).Tone(0, .13f, 170, 270, .4f, 2, Triangle, .01f), .35f);
        Make("airjump", .3f, t => t.Noise(0, .24f, 1000, 4000, .9f, 1.8f, .02f, 1.4f).Tone(0, .24f, 440, 880, .35f, 2, Sine, .01f), .4f);
        Make("land", .22f, t => t.Tone(0, .13f, 130, 45, 1, 2).Noise(0, .12f, 900, 200, .8f, 2, .002f, .8f), .45f);
        Make("dash", .3f, t => t.Noise(0, .26f, 2600, 480, 1, 1.5f, .015f, 1.2f).Noise(0, .14f, 5200, 2600, .3f, 2, .01f, 1), .5f);
        Make("hurt", .4f, t => t.Noise(0, .1f, 1800, 350, 1, 2, .001f, .8f).Tone(0, .28f, 230, 85, .9f, 1.6f, Saw).Tone(0, .22f, 110, 40, 1, 1.8f).Drive(1.3f), .7f);
        Make("heart", .5f, t => t.Tone(0, .16f, 72, 38, 1, 2, Sine, .008f).Tone(.2f, .18f, 62, 34, .8f, 2, Sine, .008f), .7f);
        Make("potion", .8f, t => { for (int i = 0; i < 4; i++) t.Tone(i * .09f, .08f, 260 + i * 40, 480 + i * 60, .6f, 1.6f, Sine, .01f); float[] up = { 523, 659, 784, 1047 }; for (int i = 0; i < 4; i++) t.Tone(.34f + i * .05f, .3f, up[i], up[i], .3f, 2); t.Reverb(.4f, .5f); }, .5f);
    }

    // ───────── 몬스터 ─────────

    static void Monsters()
    {
        Make("growl", .36f, t => t.Tone(0, .32f, 105, 82, .8f, 1.2f, Saw, .05f, .12f, 31).Noise(0, .3f, 420, 260, .7f, 1.3f, .05f, 2).Drive(1.3f), .32f);
        Make("warn", .55f, t => t.Tone(0, .5f, 78, 62, 1, 1, Saw, .08f, .1f, 27).Noise(0, .5f, 300, 520, .8f, 1.1f, .1f, 2).Tone(.02f, .4f, 620, 590, .16f, 1.4f, Sine, .1f).Drive(1.6f), .55f);
        Make("roar", 1.6f, t => t.Tone(0, 1.4f, 125, 52, 1, 1, Saw, .14f, .14f, 23).Tone(0, 1.4f, 188, 77, .6f, 1, Saw, .16f, .11f, 29).Noise(0, 1.4f, 900, 280, 1.2f, 1.1f, .14f, 1.1f).Drive(1.9f).Reverb(.6f, 1.3f), .9f);
        Make("die", .7f, t => t.Noise(0, .5f, 1500, 200, .9f, 1.7f, .004f, .9f).Tone(0, .45f, 260, 55, .8f, 1.5f, Saw, .005f, .06f, 17).Tone(.08f, .5f, 880, 420, .16f, 1.6f, Sine, .1f, .02f, 7).Reverb(.5f, .6f), .55f);
        Make("boss_die", 3.2f, t => { t.Noise(0, 2.4f, 2200, 60, 1.3f, 1.6f, .004f, .7f, false).Tone(0, 1.6f, 140, 24, 1.4f, 1.4f).Tone(.1f, 2, 220, 40, .7f, 1.3f, Saw, .1f, .09f, 13); t.Drive(1.5f).Bell(.5f, 2.6f, 147, .5f).Reverb(.7f, 2); }, .95f);
        Make("throw", .3f, t => t.Noise(0, .26f, 500, 1500, 1, 1.5f, .07f, 1.4f).Tone(0, .16f, 200, 130, .4f, 2, Triangle, .02f), .45f);
        Make("cast", .6f, t => t.Tone(0, .5f, 520, 230, .5f, 1.4f, Triangle, .02f, .04f, 14).Tone(0, .5f, 347, 155, .5f, 1.4f, Sine, .02f, .05f, 11).Noise(0, .35f, 2600, 700, .5f, 1.8f, .01f, 2).Reverb(.6f, .7f), .45f);
        Make("charge", .6f, t => { for (int i = 0; i < 7; i++) t.Tone(i * .075f, .07f, 110, 50, .9f).Noise(i * .075f, .05f, 800, 260, .6f, 2, .002f, .9f); t.Noise(0, .55f, 300, 900, .6f, 1, .12f, 1.2f); }, .55f);
        Make("leap", .34f, t => t.Noise(0, .3f, 420, 1700, .9f, 1.5f, .06f, 1.3f).Tone(0, .24f, 150, 240, .5f, 1.6f, Saw, .03f, .08f, 26), .42f);
        Make("breath", 1.4f, t => { t.Noise(0, 1.3f, 380, 900, 1.2f, .9f, .12f, .8f).Noise(0, 1.3f, 160, 90, 1, .9f, .1f, .8f, false); for (int i = 0; i < 26; i++) t.Noise(t.Next(.05f, 1.2f), .02f, t.Next(1500, 4000), 1200, t.Next(.15f, .5f), 2, .001f, 2); }, .7f);
        Make("pillar", .6f, t => t.Noise(0, .45f, 500, 3000, 1, 1.7f, .01f, 1).Tone(0, .35f, 70, 190, .9f, 1.7f, Triangle).Tone(.02f, .35f, 392, 784, .2f, 2).Reverb(.4f, .5f), .55f);
    }

    // ───────── 물건, 마을, 창 ─────────

    static void Things()
    {
        Make("coin", .3f, t => t.Bell(0, .14f, 1865, .5f, true).Bell(.055f, .24f, 2489, .6f, true), .32f);
        Make("pickup", .22f, t => t.Tone(0, .1f, 587, 587, .6f, 2, Triangle).Tone(.06f, .15f, 880, 880, .6f, 2, Triangle), .32f);
        Make("rune", .95f, t => { float[] n = { 440, 659, 880, 1319 }; for (int i = 0; i < 4; i++) t.Bell(i * .075f, .7f, n[i], .4f); t.Noise(0, .5f, 2500, 6000, .15f, 1.5f, .15f, 2).Reverb(.7f, .9f); }, .5f);
        Make("chest", .8f, t => { t.Tone(0, .1f, 170, 90, .8f, 2, Triangle).Noise(0, .06f, 1200, 500, .7f, 2, .001f, 1.2f); for (int i = 0; i < 9; i++) t.Noise(.08f + i * .024f, .025f, 600 + i * 60, 560 + i * 60, .4f, 2, .002f, 5); float[] n = { 659, 880, 1175 }; for (int i = 0; i < 3; i++) t.Bell(.34f + i * .06f, .4f, n[i], .3f); }, .5f);
        Make("portal", 1.4f, t => t.Tone(0, 1.2f, 98, 392, .6f, .9f, Triangle, .3f, .03f, 6).Tone(0, 1.2f, 147, 588, .4f, .9f, Sine, .3f, .04f, 7).Noise(0, 1.2f, 400, 4200, .9f, 1, .5f, 1.6f).Reverb(.7f, 1.2f), .6f);
        Make("unlock", 1.4f, t => t.Tone(0, .12f, 190, 90, .9f, 2, Triangle).Noise(0, .08f, 1500, 500, .8f, 2, .001f, 1).Bell(.1f, 1.2f, 294, .5f).Bell(.22f, 1.1f, 440, .4f).Reverb(.6f, 1), .6f);
        Make("bell", 3, t => t.Bell(0, 2.8f, 147, 1).Tone(0, .1f, 300, 120, .3f).Reverb(.5f, 1.8f), .6f);
        Make("altar", 1.3f, t => t.Tone(0, 1, 110, 55, .8f, 1.2f, Saw, .1f, .06f, 8).Noise(0, .9f, 240, 1400, .7f, 1.3f, .3f, 1.6f).Bell(.15f, 1, 311, .3f).Reverb(.7f, 1.2f), .6f);
        Make("heal", 1.2f, t => { float[] n = { 392, 494, 587, 784, 988 }; for (int i = 0; i < 5; i++) t.Tone(i * .08f, .7f, n[i], n[i], .35f, 1.8f, Sine, .02f, .004f, 5); t.Noise(0, .8f, 1800, 3600, .16f, 1.4f, .3f, 2).Reverb(.7f, 1); }, .5f);
        Make("alarm", 1, t => t.Tone(0, .3f, 220, 208, .8f, 1, Saw, .01f).Tone(0, .3f, 233, 220, .8f, 1, Saw, .01f).Tone(0, .8f, 70, 38, 1, 1.4f).Noise(0, .3f, 1600, 400, .6f, 2, .002f, 1).Drive(1.3f).Reverb(.4f, .8f), .6f);
        Make("click", .07f, t => t.Tone(0, .04f, 900, 600, .7f, 2.5f, Triangle).Noise(0, .02f, 3000, 1800, .4f, 2, .001f, 1), .25f);
        Make("open", .26f, t => t.Noise(0, .2f, 900, 2600, .8f, 1.6f, .05f, 1).Tone(0, .08f, 210, 150, .5f, 2, Triangle), .3f);
        Make("close", .2f, t => t.Noise(0, .15f, 2400, 800, .8f, 1.8f, .02f, 1).Tone(.03f, .08f, 170, 110, .6f, 2, Triangle), .28f);
        Make("equip", .3f, t => t.Bell(0, .22f, 740, .5f, true).Noise(0, .08f, 2600, 1100, .6f, 2, .002f, 1).Tone(.02f, .1f, 190, 100, .6f), .42f);
        Make("forge", 1.1f, t => { for (int i = 0; i < 3; i++) t.Bell(i * .26f, .5f, 620 + i * 35, .5f + i * .15f, true).Noise(i * .26f, .04f, 4200, 1800, .8f, 2, .001f, 1).Tone(i * .26f, .08f, 210, 90, .7f); t.Reverb(.4f, .7f); }, .6f);
        Make("enchant", 1.3f, t => { for (int i = 0; i < 10; i++) t.Bell(i * .055f, .5f, 700 * Mathf.Pow(1.122f, i), .22f); t.Tone(0, .9f, 175, 350, .4f, 1.2f, Triangle, .2f).Reverb(.8f, 1.1f); }, .5f);
        Make("victory", 4, t => { float[] n = { 294, 370, 440, 587, 740 }; for (int i = 0; i < 5; i++) t.Bell(i * .22f, 2.6f, n[i], .45f).Pad(i * .22f, 1.6f, .5f, n[i] / 2, .22f); t.Reverb(.6f, 2); }, .7f);
        Make("defeat", 4, t => { t.Bell(0, 3.4f, 98, .9f); float[] n = { 233, 220, 175, 147 }; for (int i = 0; i < 4; i++) t.Pad(i * .5f, .7f, .5f, n[i], .4f, 1.6f); t.Tone(0, 2, 55, 36, .8f, 1.2f).Reverb(.7f, 2); }, .7f);
    }

    // ───────── 배경 음악 ─────────

    enum Lead { Bell, Pluck, Voice }

    class Song
    {
        public string Name;
        public int Root = 50, Bars = 8, Seed;            // Root는 미디 음 높이
        public float Tempo = 58, Wind = .12f, WindPitch = 400, Busy = .35f, Drums;
        public int[] Chords = { 0, 5, 3, 4 };            // 음계의 몇 번째 음에서 쌓는 화음인지
        public int[] Scale = { 0, 2, 3, 5, 7, 8, 10 };   // 단음계
        public Lead Lead;
        public Action<Tape> Extra;
    }

    static void Music()
    {
        int[] phrygian = { 0, 1, 3, 5, 7, 8, 10 }, harmonic = { 0, 2, 3, 5, 7, 8, 11 };
        var songs = new[]
        {
            new Song { Name = "home", Root = 50, Tempo = 60, Lead = Lead.Pluck, Busy = .55f, Chords = new[] { 0, 5, 2, 6 }, Wind = .05f, WindPitch = 500, Seed = 11 },
            new Song { Name = "town", Root = 53, Tempo = 66, Lead = Lead.Pluck, Busy = .6f, Chords = new[] { 0, 3, 5, 4 }, Wind = .03f, Seed = 23, Extra = Crackle },
            new Song { Name = "forest", Root = 50, Tempo = 56, Lead = Lead.Bell, Busy = .32f, Wind = .16f, WindPitch = 520, Seed = 31 },
            new Song { Name = "mine", Root = 45, Tempo = 58, Lead = Lead.Pluck, Busy = .28f, Chords = new[] { 0, 0, 5, 3 }, Wind = .1f, WindPitch = 220, Drums = .35f, Seed = 43, Extra = Drips },
            new Song { Name = "grave", Root = 48, Tempo = 52, Lead = Lead.Voice, Busy = .4f, Scale = harmonic, Chords = new[] { 0, 3, 5, 4 }, Wind = .14f, WindPitch = 600, Seed = 57 },
            new Song { Name = "ruins", Root = 52, Tempo = 60, Lead = Lead.Pluck, Busy = .45f, Scale = phrygian, Chords = new[] { 0, 1, 0, 6 }, Wind = .12f, WindPitch = 700, Drums = .4f, Seed = 61 },
            new Song { Name = "abyss", Root = 43, Tempo = 50, Lead = Lead.Bell, Busy = .24f, Scale = phrygian, Chords = new[] { 0, 1, 5, 1 }, Wind = .2f, WindPitch = 260, Seed = 79 },
            new Song { Name = "castle", Root = 46, Tempo = 64, Lead = Lead.Voice, Busy = .42f, Scale = harmonic, Chords = new[] { 0, 5, 3, 4 }, Wind = .08f, WindPitch = 300, Drums = .55f, Seed = 83, Extra = Crackle },
            new Song { Name = "boss", Root = 45, Bars = 16, Tempo = 118, Lead = Lead.Pluck, Busy = .7f, Scale = harmonic, Chords = new[] { 0, 0, 5, 4 }, Wind = .04f, Drums = 1, Seed = 97 },
            new Song { Name = "final", Root = 43, Bars = 16, Tempo = 128, Lead = Lead.Voice, Busy = .65f, Scale = phrygian, Chords = new[] { 0, 1, 5, 6 }, Wind = .04f, Drums = 1.1f, Seed = 103 },
        };
        System.Threading.Tasks.Parallel.ForEach(songs, Compose); // 곡마다 따로 만들 수 있어 한꺼번에 돌린다.
    }

    static void Compose(Song s)
    {
        const int rate = 22050;
        float beat = 60 / s.Tempo, bar = beat * 4;
        bool fight = s.Tempo > 100;
        var t = new Tape(bar * s.Bars, rate, true, s.Seed);
        float Pitch(int degree)
        {
            int n = s.Scale.Length, octave = Mathf.FloorToInt((float)degree / n);
            return 440 * Mathf.Pow(2, (s.Root + octave * 12 + s.Scale[degree - octave * n] - 69) / 12f);
        }
        t.Wind(s.WindPitch, s.Wind, 3);
        int step = 7;
        for (int b = 0; b < s.Bars; b++)
        {
            int chord = s.Chords[b % s.Chords.Length];
            float at = b * bar;
            foreach (int note in new[] { 0, 2, 4 }) t.Pad(at, bar, Mathf.Min(1.4f, bar * .5f), Pitch(chord + note), .13f, fight ? 1.4f : 1.9f);
            t.Pad(at, bar, Mathf.Min(.8f, bar * .3f), Pitch(chord - 7), .2f, 2.2f);
            // 저음: 평소에는 길게 한 번, 싸울 때는 여덟 번씩 몰아친다.
            if (fight) for (int i = 0; i < 8; i++) t.Tone(at + i * beat / 2, beat * .45f, Pitch(chord - 7), Pitch(chord - 7), i % 4 == 0 ? .34f : .22f, 1.4f, Tape.Wave.Saw, .006f);
            else t.Tone(at, bar * .9f, Pitch(chord - 14), Pitch(chord - 14), .26f, 1.5f, Sine, .05f);
            // 가락: 화음 언저리를 한두 음씩 오르내린다.
            int slots = fight ? 8 : 4;
            for (int i = 0; i < slots; i++)
            {
                if (t.Next(0, 1) > (i == 0 ? s.Busy + .35f : s.Busy)) continue;
                step = Mathf.Clamp(step + Mathf.RoundToInt(t.Next(-2.4f, 2.4f)), 4, 13);
                int note = i == 0 ? chord + new[] { 7, 9, 11 }[(int)t.Next(0, 2.99f)] : step;
                float when = at + i * bar / slots, high = Pitch(note);
                switch (s.Lead)
                {
                    case Lead.Bell: t.Bell(when, 2.6f, high * 2, .13f); break;
                    case Lead.Pluck: t.Pluck(when, fight ? .5f : 2, high, fight ? .3f : .34f, .6f); break;
                    default:
                        t.Tone(when, bar / slots * 1.8f, high, high, .15f, 1, Sine, .16f, .006f, 5).Tone(when, bar / slots * 1.6f, high * 2, high * 2, .05f, 1.2f, Sine, .2f, .007f, 5);
                        break;
                }
            }
            if (s.Drums <= 0) continue;
            float[] hits = fight ? new[] { 0, 1.5f, 2, 3, 3.5f } : b % 2 == 0 ? new[] { 0f } : new[] { 0, 2.5f };
            foreach (float h in hits)
            {
                float loud = s.Drums * (h == 0 ? .6f : .4f);
                t.Tone(at + h * beat, .38f, 105, 40, loud, 1.8f).Noise(at + h * beat, .07f, 900, 300, loud * .7f, 2, .001f, .8f);
            }
            if (fight) for (int i = 0; i < 8; i++) t.Noise(at + i * beat / 2, .05f, 5000, 3400, i % 2 == 0 ? .05f : .1f, 2, .001f, 1);
        }
        s.Extra?.Invoke(t);
        t.Reverb(fight ? .35f : .7f, fight ? 1.1f : 2.4f).Save($"{Folder}/bgm_{s.Name}.wav", fight ? .13f : .1f, .8f);
    }

    static void Drips(Tape t)
    {
        for (int i = 0; i < 14; i++) { float at = t.Next(0, t.Length), f = t.Next(900, 1700); t.Tone(at, .09f, f, f * 1.6f, .12f, 2); }
    }

    static void Crackle(Tape t)
    {
        for (int i = 0; i < 160; i++) t.Noise(t.Next(0, t.Length), .012f, t.Next(1200, 3000), 1000, t.Next(.03f, .12f), 2, .001f, 2);
    }
}

/// 효과음은 바로 나도록 풀어 두고, 음악은 압축해 둔다.
public class SoundImport : AssetPostprocessor
{
    public override uint GetVersion() => 1;

    void OnPreprocessAudio()
    {
        if (!assetPath.Contains("_Game/Resources/Audio/")) return;
        var a = (AudioImporter)assetImporter;
        bool music = Path.GetFileName(assetPath).StartsWith("bgm_");
        a.forceToMono = false;
        a.loadInBackground = music;
        a.defaultSampleSettings = new AudioImporterSampleSettings
        {
            loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad,
            compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM,
            quality = .6f,
            sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate,
            preloadAudioData = !music,
        };
    }
}
