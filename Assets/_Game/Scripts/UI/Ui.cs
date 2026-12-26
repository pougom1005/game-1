using UnityEngine;

/// 다크 판타지 풍 창과 버튼을 그리는 도구. 세로 720 기준 좌표를 쓴다.
public static class Ui
{
    public const float Height = 720;
    public static readonly Color Ink = new(.88f, .85f, .78f), Dim = new(.72f, .68f, .66f), Gold = new(1, .82f, .42f), Bad = new(1, .45f, .4f), Good = new(.55f, 1, .65f);

    static GUIStyle text, frame, button, slot;
    static Font font;

    public static float Width { get; private set; }

    public static void Begin()
    {
        float scale = Screen.height / Height;
        Width = Screen.width / scale;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        if (frame != null && frame.normal.background != null) return;
        font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 16);
        text = new GUIStyle { font = font, wordWrap = true, richText = false };
        frame = Nine("ui_panel", 12);
        button = Nine("ui_button", 6);
        slot = Nine("ui_slot", 4);
    }

    static GUIStyle Nine(string art, int border)
    {
        var s = new GUIStyle { border = new RectOffset(border, border, border, border) };
        s.normal.background = Art.Texture(art);
        return s;
    }

    static void Box(Rect r, GUIStyle style, Color tint)
    {
        if (Event.current.type != EventType.Repaint) return;
        // 도트가 두 배로 보이는 9조각 테두리. GUI.matrix를 바꾸면 스크롤 목록 안에서 위치가 어긋난다.
        var art = style.normal.background;
        int edge = style.border.left;
        float side = Mathf.Min(edge * 2, r.width / 2, r.height / 2);
        float[] xs = { r.x, r.x + side, r.xMax - side, r.xMax }, ys = { r.y, r.y + side, r.yMax - side, r.yMax };
        float[] us = { 0, (float)edge / art.width, 1 - (float)edge / art.width, 1 }, vs = { 1, 1 - (float)edge / art.height, (float)edge / art.height, 0 };
        GUI.color = tint;
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 3; j++)
                GUI.DrawTextureWithTexCoords(Rect.MinMaxRect(xs[i], ys[j], xs[i + 1], ys[j + 1]), art, Rect.MinMaxRect(us[i], vs[j + 1], us[i + 1], vs[j]));
        GUI.color = Color.white;
    }

    public static void Panel(Rect r) => Box(r, frame, Color.white);
    public static void Slot(Rect r, Color tint) => Box(r, slot, tint);

    public static void Fill(Rect r, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    public static void Label(Rect r, string s, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft)
    {
        text.fontSize = size;
        text.alignment = anchor;
        text.normal.textColor = new Color(0, 0, 0, color.a * .8f);
        GUI.Label(new Rect(r.x + 1, r.y + 1, r.width, r.height), s, text);
        text.normal.textColor = color;
        GUI.Label(r, s, text);
    }

    public static float TextHeight(string s, int size, float width)
    {
        text.fontSize = size;
        return text.CalcHeight(new GUIContent(s), width);
    }

    public static void Icon(Rect r, string art, Color? tint = null)
    {
        GUI.color = tint ?? Color.white;
        GUI.DrawTexture(r, Art.Texture(art), ScaleMode.ScaleToFit);
        GUI.color = Color.white;
    }

    public static void Bar(Rect r, float value, Color color)
    {
        Slot(r, Color.white);
        var inner = new Rect(r.x + 4, r.y + 4, (r.width - 8) * Mathf.Clamp01(value), r.height - 8);
        Fill(inner, color);
        Fill(new Rect(inner.x, inner.y, inner.width, inner.height * .35f), new Color(1, 1, 1, .18f));
    }

    public static bool Button(Rect r, string s, bool enabled = true, bool selected = false, int size = 16)
    {
        bool hover = enabled && r.Contains(Event.current.mousePosition);
        Box(r, button, !enabled ? new Color(.45f, .45f, .45f) : selected ? new Color(1, .8f, .5f) : hover ? new Color(1.25f, 1.15f, 1) : Color.white);
        Label(r, s, size, !enabled ? Dim : selected || hover ? Gold : Ink, TextAnchor.MiddleCenter);
        return enabled && Clicked(r);
    }

    /// 누르거나 끌어서 0부터 1까지 고르는 막대
    public static float Slider(Rect r, string name, float value)
    {
        Label(new Rect(r.x, r.y, 110, r.height), name, 16, Ink);
        var bar = new Rect(r.x + 120, r.y, r.width - 180, r.height);
        Bar(bar, value, new Color(.75f, .55f, .25f));
        Label(new Rect(bar.xMax + 10, r.y, 50, r.height), $"{Mathf.RoundToInt(value * 100)}%", 15, Ink);
        var e = Event.current;
        if (e.type is not (EventType.MouseDown or EventType.MouseDrag) || e.button != 0 || !bar.Contains(e.mousePosition)) return value;
        e.Use();
        value = Mathf.InverseLerp(bar.x + 6, bar.xMax - 6, e.mousePosition.x);
        return Mathf.Round(value * 20) / 20;
    }

    public static bool Clicked(Rect r)
    {
        if (Event.current.type != EventType.MouseDown || Event.current.button != 0 || !r.Contains(Event.current.mousePosition)) return false;
        Event.current.Use();
        Sound.Play("click");
        return true;
    }

    /// 눌러서 고르는 목록 한 줄. 줄 전체가 클릭을 가져가므로 위에 버튼을 올릴 때는 Line을 쓴다.
    public static bool Row(Rect r, string icon, string title, string sub, Color color, bool selected)
    {
        Line(r, icon, title, sub, color, selected);
        return Clicked(r);
    }

    /// 아이콘과 두 줄 글이 있는 목록 한 줄을 그리기만 한다.
    public static void Line(Rect r, string icon, string title, string sub, Color color, bool selected = false)
    {
        bool hover = r.Contains(Event.current.mousePosition);
        Slot(r, selected ? new Color(1.3f, 1.05f, .7f) : hover ? new Color(1.2f, 1.2f, 1.2f) : Color.white);
        Icon(new Rect(r.x + 8, r.y + 6, r.height - 12, r.height - 12), icon);
        float x = r.x + r.height + 6, w = r.xMax - x - 8;
        if (string.IsNullOrEmpty(sub)) Label(new Rect(x, r.y, w, r.height), title, 16, color);
        else
        {
            Label(new Rect(x, r.y + 4, w, r.height * .5f - 2), title, 16, color);
            Label(new Rect(x, r.y + r.height * .5f, w, r.height * .5f - 4), sub, 13, Dim);
        }
    }
}
