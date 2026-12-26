using System;
using System.IO;
using UnityEngine;

/// 소리를 숫자로 그려 넣는 테이프. loop면 끝을 넘은 소리가 처음으로 이어져 끊김 없이 반복된다.
public class Tape
{
    public enum Wave { Sine, Triangle, Saw, Square }

    readonly float[] data;
    readonly int rate;
    readonly bool loop;
    readonly System.Random random;

    public Tape(float seconds, int rate, bool loop, int seed)
    {
        data = new float[(int)(seconds * rate)];
        (this.rate, this.loop, random) = (rate, loop, new System.Random(seed));
    }

    public float Length => (float)data.Length / rate;
    public float Next(float min, float max) => min + (float)random.NextDouble() * (max - min);

    void Add(int i, float v)
    {
        if (loop) data[(i % data.Length + data.Length) % data.Length] += v;
        else if (i >= 0 && i < data.Length) data[i] += v;
    }

    static float Shape(Wave wave, double phase)
    {
        float p = (float)(phase - Math.Floor(phase));
        return wave switch
        {
            Wave.Sine => Mathf.Sin(p * Mathf.PI * 2),
            Wave.Triangle => 1 - 4 * Mathf.Abs(p - .5f),
            Wave.Saw => 2 * p - 1,
            _ => p < .5f ? .7f : -.7f,
        };
    }

    // 짧게 커졌다가 curve만큼 가파르게 사라진다.
    static float Envelope(float t, float length, float attack, float curve) =>
        Mathf.Min(1, t / Mathf.Max(attack, .001f)) * Mathf.Pow(Mathf.Max(0, 1 - t / length), curve);

    /// from에서 to로 미끄러지는 음
    public Tape Tone(float at, float length, float from, float to, float volume, float curve = 2, Wave wave = Wave.Sine, float attack = .003f, float wobble = 0, float wobbleRate = 6)
    {
        int start = (int)(at * rate), count = (int)(length * rate);
        double phase = 0;
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / rate, f = from * Mathf.Pow(to / from, t / length);
            phase += f * (1 + wobble * Mathf.Sin(t * wobbleRate * Mathf.PI * 2)) / rate;
            Add(start + i, Shape(wave, phase) * Envelope(t, length, attack, curve) * volume);
        }
        return this;
    }

    /// 바람, 칼바람, 불, 부서지는 소리. from과 to는 남기는 소리의 높이, narrow가 클수록 휘파람처럼 좁다.
    public Tape Noise(float at, float length, float from, float to, float volume, float curve = 2, float attack = .003f, float narrow = .7f, bool band = true)
    {
        int start = (int)(at * rate), count = (int)(length * rate);
        float low = 0, mid = 0;
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / rate, f = Mathf.Min(from * Mathf.Pow(to / from, t / length), rate * .16f);
            float k = 2 * Mathf.Sin(Mathf.PI * f / rate);
            float high = Next(-1, 1) - low - mid / narrow;
            mid += k * high;
            low += k * mid;
            Add(start + i, (band ? mid : low) * Envelope(t, length, attack, curve) * volume);
        }
        return this;
    }

    /// 종이나 쇠처럼 어긋난 배음이 함께 울린다.
    public Tape Bell(float at, float length, float pitch, float volume, bool metal = false)
    {
        float[] ratio = metal ? new[] { 1, 1.47f, 2.09f, 2.56f, 3.87f, 5.1f } : new[] { .5f, 1, 2, 2.76f, 4.07f, 5.4f };
        for (int i = 0; i < ratio.Length; i++)
            Tone(at, length / (1 + i * .55f), pitch * ratio[i], pitch * ratio[i], volume / (1 + i * .9f), 3);
        return this;
    }

    /// 줄을 뜯는 소리
    public Tape Pluck(float at, float length, float pitch, float volume, float soft = .5f)
    {
        var line = new float[Mathf.Max(2, Mathf.RoundToInt(rate / pitch))];
        for (int i = 0; i < line.Length; i++) line[i] = Next(-1, 1);
        for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i < line.Length; i++) line[i] = Mathf.Lerp(line[i], line[(i + 1) % line.Length], soft);
        int start = (int)(at * rate), count = (int)(length * rate);
        for (int i = 0; i < count; i++)
        {
            int n = i % line.Length;
            float v = line[n];
            line[n] = (v + line[(n + 1) % line.Length]) * .4985f;
            Add(start + i, v * volume * Mathf.Min(1, (float)(count - i) / (rate * .05f)));
        }
        return this;
    }

    /// 여러 배음이 천천히 부풀었다 가라앉는 긴 화음. bright가 클수록 밝다.
    public Tape Pad(float at, float length, float fade, float pitch, float volume, float bright = 1.8f)
    {
        int start = (int)(at * rate), count = (int)((length + fade) * rate);
        for (int voice = -1; voice <= 1; voice += 2)
            for (int h = 1; h <= 6; h++)
            {
                float f = pitch * h * (1 + voice * .0022f);
                if (f > rate * .4f) break;
                double step = f / rate, phase = Next(0, 1);
                float loud = volume / Mathf.Pow(h, bright) * .5f;
                for (int i = 0; i < count; i++)
                {
                    phase += step;
                    float t = (float)i / rate, e = Mathf.Min(1, Mathf.Min(t / fade, (length + fade - t) / fade));
                    Add(start + i, Mathf.Sin((float)(phase - Math.Floor(phase)) * Mathf.PI * 2) * loud * e * e * (3 - 2 * e));
                }
            }
        return this;
    }

    /// 테이프 전체에 깔리는 바람. 세기가 천천히 오르내린다.
    public Tape Wind(float pitch, float volume, int gusts)
    {
        var raw = new float[data.Length];
        for (int i = 0; i < raw.Length; i++) raw[i] = Next(-1, 1);
        float low = 0, mid = 0;
        for (int pass = 0; pass < 2; pass++) // 첫 번째는 이음매를 맞추려고 흘려보낸다.
            for (int i = 0; i < raw.Length; i++)
            {
                float turn = (float)i / raw.Length * Mathf.PI * 2, swell = .5f + .5f * Mathf.Sin(turn * gusts + Mathf.Sin(turn * 2));
                float k = 2 * Mathf.Sin(Mathf.PI * pitch * (.7f + .6f * swell) / rate);
                float high = raw[i] - low - mid * .5f;
                mid += k * high;
                low += k * mid;
                if (pass == 1) data[i] += mid * volume * (.35f + .65f * swell);
            }
        return this;
    }

    /// 넓은 석실의 울림
    public Tape Reverb(float amount, float decay)
    {
        float[] seconds = { .0297f, .0371f, .0411f, .0437f, .0531f, .0613f };
        var wet = new float[data.Length];
        foreach (float s in seconds)
        {
            var line = new float[(int)(s * rate)];
            float keep = Mathf.Pow(.001f, s / decay), dull = 0;
            int n = 0; // 처음으로 돌아가도 울림이 이어지도록 계속 센다.
            for (int pass = loop ? 0 : 1; pass < 2; pass++)
                for (int i = 0; i < data.Length; i++, n = (n + 1) % line.Length)
                {
                    float v = line[n];
                    dull = Mathf.Lerp(v, dull, .35f);
                    line[n] = data[i] + dull * keep;
                    if (pass == 1) wet[i] += v / seconds.Length;
                }
        }
        for (int i = 0; i < data.Length; i++) data[i] += wet[i] * amount;
        return this;
    }

    /// 거칠게 찌그러뜨린다.
    public Tape Drive(float power)
    {
        for (int i = 0; i < data.Length; i++) data[i] = (float)Math.Tanh(data[i] * power);
        return this;
    }

    /// 크기를 맞춘다. loud는 평균 크기이고, 튀는 부분은 부드럽게 누른다.
    void Level(float loud, float peak)
    {
        double sum = 0, mean = 0;
        foreach (float v in data) mean += v;
        mean /= data.Length;
        float top = 0;
        for (int i = 0; i < data.Length; i++) { data[i] -= (float)mean; sum += data[i] * data[i]; top = Mathf.Max(top, Mathf.Abs(data[i])); }
        float gain = loop ? loud / (float)Math.Sqrt(sum / data.Length) : peak / Mathf.Max(top, .0001f);
        for (int i = 0; i < data.Length; i++) data[i] = loop ? peak * (float)Math.Tanh(data[i] * gain / peak) : data[i] * gain;
        if (loop) return;
        int edge = Mathf.Min(data.Length, rate / 100);
        for (int i = 0; i < edge; i++) data[data.Length - 1 - i] *= (float)i / edge; // 끝에서 '틱' 소리가 나지 않게
    }

    public void Save(string path, float loud = .12f, float peak = .85f)
    {
        Level(loud, peak);
        using var w = new BinaryWriter(File.Create(path));
        void Tag(string s) { foreach (char c in s) w.Write((byte)c); }
        Tag("RIFF"); w.Write(36 + data.Length * 2); Tag("WAVE");
        Tag("fmt "); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
        Tag("data"); w.Write(data.Length * 2);
        foreach (float v in data) w.Write((short)(Mathf.Clamp(v, -1, 1) * 32767));
    }
}
