using System.Collections.Generic;
using UnityEngine;

/// 위아래 키로 오르내리는 사다리.
public class Ladder : MonoBehaviour
{
    static readonly List<Ladder> all = new();
    public float X, Bottom, Top;

    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    /// 발 높이 기준으로 붙잡을 수 있는 사다리
    public static Ladder Near(float x, float feet)
    {
        foreach (var l in all) if (Mathf.Abs(l.X - x) < 1.1f && feet > l.Bottom - .3f && feet < l.Top + .3f) return l;
        return null;
    }
}
