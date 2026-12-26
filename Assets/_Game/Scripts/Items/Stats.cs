using System.Collections.Generic;

/// 스킨과 장비에서 모은 능력치 합계.
public class Stats
{
    readonly Dictionary<string, float> values = new();
    public float this[string stat] => stat != null && values.TryGetValue(stat, out var v) ? v : 0;

    public void Add(string stat, float value) => values[stat] = this[stat] + value;

    public static Stats Of(RunState run)
    {
        var s = new Stats();
        foreach (var v in GameData.Skin(run.Skin).stats) s.Add(v.stat, v.value);
        foreach (var e in run.Worn.Values)
            foreach (var v in e.Stats()) s.Add(v.stat, v.value);
        return s;
    }
}
