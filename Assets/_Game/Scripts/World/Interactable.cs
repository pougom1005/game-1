using System;
using System.Collections.Generic;
using UnityEngine;

/// 가까이 가서 F로 쓰는 것: 문, 상자, 제단, 마을 시설.
public class Interactable : MonoBehaviour
{
    static readonly List<Interactable> all = new();
    public Func<string> Prompt;
    public Action Use;
    public float Range = 1.6f;

    public static Interactable Add(GameObject go, Func<string> prompt, Action use, float range = 1.6f)
    {
        var i = go.AddComponent<Interactable>();
        (i.Prompt, i.Use, i.Range) = (prompt, use, range);
        return i;
    }

    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    public static Interactable Near(Vector2 at)
    {
        Interactable best = null;
        float distance = float.MaxValue;
        foreach (var i in all)
        {
            Vector2 d = (Vector2)i.transform.position - at;
            if (Mathf.Abs(d.x) > i.Range || Mathf.Abs(d.y) > 3 || d.magnitude >= distance) continue;
            best = i;
            distance = d.magnitude;
        }
        return best;
    }
}
