using System.Collections.Generic;
using UnityEngine;

/// 효과음과 배경 음악. 소리 파일은 Resources/Audio 에 있고, bgm_ 으로 시작하면 음악이다.
public class Sound : MonoBehaviour
{
    const int Voices = 28;
    const float Gap = .045f, Near = 9, Far = 24; // 같은 소리가 겹치지 않는 간격, 작아지기 시작하는 거리, 들리지 않는 거리

    static Sound me;
    static readonly Dictionary<string, AudioClip[]> clips = new();
    readonly Dictionary<string, float> playedAt = new();
    readonly AudioSource[] voices = new AudioSource[Voices];
    readonly AudioSource[] decks = new AudioSource[2]; // 음악을 부드럽게 바꾸려고 두 개를 번갈아 쓴다.
    int nextVoice, deck;
    string song;

    static float effects = -1, music = -1;
    public static float Effects { get => Volume(ref effects, "volume_effects", .8f); set => Store(ref effects, "volume_effects", value); }
    public static float Music { get => Volume(ref music, "volume_music", .6f); set => Store(ref music, "volume_music", value); }

    static float Volume(ref float kept, string key, float normal) => kept >= 0 ? kept : kept = PlayerPrefs.GetFloat(key, normal);
    static void Store(ref float kept, string key, float value) => PlayerPrefs.SetFloat(key, kept = Mathf.Clamp01(value));

    void Awake()
    {
        me = this;
        clips.Clear();
        effects = music = -1;
        for (int i = 0; i < Voices; i++) voices[i] = Source(false);
        for (int i = 0; i < 2; i++) decks[i] = Source(true);
    }

    AudioSource Source(bool loop)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = loop;
        s.spatialBlend = 0; // 거리와 좌우는 직접 계산한다.
        return s;
    }

    // hit, hit_2, hit_3 처럼 번호를 붙인 파일이 있으면 그중 하나를 고른다. 같은 소리가 되풀이되면 어색하기 때문이다.
    static AudioClip Clip(string name)
    {
        if (!clips.TryGetValue(name, out var takes))
        {
            var found = new List<AudioClip>();
            for (var clip = Resources.Load<AudioClip>("Audio/" + name); clip != null; clip = Resources.Load<AudioClip>($"Audio/{name}_{found.Count + 1}")) found.Add(clip);
            clips[name] = takes = found.ToArray();
            if (takes.Length == 0) Debug.LogWarning("소리 파일이 없습니다: " + name);
        }
        return takes.Length == 0 ? null : takes[Random.Range(0, takes.Length)];
    }

    /// at을 주면 멀수록 작아지고 좌우로 치우쳐 들린다. 매번 높이가 조금씩 달라 지루하지 않다.
    public static void Play(string name, Vector2? at = null, float volume = 1, float pitch = 1, float delay = 0)
    {
        if (me == null || name == null) return;
        float pan = 0;
        if (at != null)
        {
            Vector2 to = at.Value - (Vector2)Camera.main.transform.position;
            volume *= Mathf.InverseLerp(Far, Near, to.magnitude);
            pan = Mathf.Clamp(to.x / 16, -.6f, .6f);
        }
        if (volume <= .01f || Effects <= 0) return;
        float now = Time.unscaledTime + delay;
        if (me.playedAt.TryGetValue(name, out float last) && Mathf.Abs(now - last) < Gap) return;
        var clip = Clip(name);
        if (clip == null) return;
        me.playedAt[name] = now;
        var s = me.Free();
        s.Stop();
        (s.clip, s.volume, s.pitch, s.panStereo) = (clip, volume * Effects * Effects, pitch * Random.Range(.94f, 1.06f), pan);
        if (delay > 0) s.PlayDelayed(delay); else s.Play();
    }

    AudioSource Free()
    {
        for (int i = 0; i < Voices; i++)
        {
            nextVoice = (nextVoice + 1) % Voices;
            if (!voices[nextVoice].isPlaying) return voices[nextVoice];
        }
        return voices[nextVoice = (nextVoice + 1) % Voices];
    }

    // ───────── 배경 음악 ─────────

    // 곡마다 녹음된 크기가 달라서 맞춘다. 적지 않은 곡은 그대로 튼다.
    static float Level(string song) => song switch { "forest" => .75f, "ruins" => .5f, "abyss" => .7f, "castle" => .7f, _ => 1 };

    static string Song(GameManager g) => g.Ended || g.World == null ? null : g.Phase switch
    {
        Phase.Home => "home",
        Phase.Town => "town",
        Phase.Boss when g.Boss != null => g.Run.Region == GameData.Regions.Length - 1 ? "final" : "boss",
        _ => g.Run.RegionData.id,
    };

    void Update()
    {
        string want = Song(GameManager.Instance);
        if (want != song)
        {
            song = want;
            deck = 1 - deck;
            decks[deck].Stop();
            decks[deck].volume = 0;
            decks[deck].clip = want == null ? null : Clip("bgm_" + want);
            if (decks[deck].clip != null) decks[deck].Play();
        }
        float full = Music * Music * (GameHud.Instance.IsOpen ? .5f : 1);
        for (int i = 0; i < 2; i++)
        {
            decks[i].volume = Mathf.MoveTowards(decks[i].volume, i == deck ? full * Level(song) : 0, Time.unscaledDeltaTime * .6f);
            if (i != deck && decks[i].volume <= 0 && decks[i].isPlaying) decks[i].Stop();
        }
    }
}
