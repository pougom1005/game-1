using System.Collections.Generic;
using UnityEngine;

/// 효과음과 배경 음악. 소리 파일은 Resources/Audio 에 있고, bgm_ 으로 시작하면 음악이다.
public class Sound : MonoBehaviour
{
    const int Voices = 28;
    const float Gap = .045f, Near = 9, Far = 24; // 같은 소리가 겹치지 않는 간격, 작아지기 시작하는 거리, 들리지 않는 거리

    static Sound me;
    static readonly Dictionary<string, AudioClip> clips = new();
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

    static AudioClip Clip(string name)
    {
        if (!clips.TryGetValue(name, out var clip))
        {
            clips[name] = clip = Resources.Load<AudioClip>("Audio/" + name);
            if (clip == null) Debug.LogWarning("소리 파일이 없습니다: " + name);
        }
        return clip;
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
            decks[i].volume = Mathf.MoveTowards(decks[i].volume, i == deck ? full : 0, Time.unscaledDeltaTime * .6f);
            if (i != deck && decks[i].volume <= 0 && decks[i].isPlaying) decks[i].Stop();
        }
    }
}
