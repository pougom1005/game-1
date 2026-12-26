using System.Collections.Generic;
using UnityEngine;

public enum Panel { None, Skins, Rack, Codex, Elder, Smith, Shop, Enchant, Bag, Pause }

/// 전투 중 화면 표시와 창 열고 닫기. 창의 내용은 TownPanels에 있다.
public class GameHud : MonoBehaviour
{
    class PopupText { public Vector3 At; public string Text; public Color Color; public float Age; public bool Big; }
    class ToastText { public string Text; public Color Color; public float Age; }

    static readonly List<PopupText> popups = new();
    static readonly List<ToastText> toasts = new();
    static string title;
    static float titleAge;

    public static GameHud Instance { get; private set; }
    public Panel Current { get; private set; }
    public bool IsOpen => Current != Panel.None;

    TownPanels panels;

    void Awake()
    {
        Instance = this;
        popups.Clear();
        toasts.Clear();
        title = null;
        panels = new TownPanels();
    }

    public static void Popup(Vector3 at, string text, Color color, bool big = false) =>
        popups.Add(new PopupText { At = at + (Vector3)Random.insideUnitCircle * .3f, Text = text, Color = color, Big = big });

    public static void Toast(string text, Color color)
    {
        toasts.Add(new ToastText { Text = text, Color = color });
        if (toasts.Count > 8) toasts.RemoveAt(0);
    }

    public static void Title(string text)
    {
        title = text;
        titleAge = 0;
    }

    public void Open(Panel panel)
    {
        Current = panel;
        Sound.Play("open");
        panels.Opened(panel);
    }

    public void Close()
    {
        if (IsOpen) Sound.Play("close");
        Current = Panel.None;
    }

    void Update()
    {
        foreach (var p in popups) p.Age += Time.deltaTime;
        popups.RemoveAll(p => p.Age > .7f);
        foreach (var t in toasts) t.Age += Time.unscaledDeltaTime;
        toasts.RemoveAll(t => t.Age > 3.5f);
        titleAge += Time.deltaTime;
    }

    void OnGUI()
    {
        var game = GameManager.Instance;
        if (game == null || game.Player == null || game.World == null) return;
        Ui.Begin();
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(0, 0, Ui.Width, Ui.Height), Art.Texture("ui_vignette"));
        DrawPopups();
        DrawStatus(game);
        if (game.Ended) DrawResult(game);
        else if (IsOpen)
        {
            Ui.Fill(new Rect(0, 0, Ui.Width, Ui.Height), new Color(0, 0, 0, .55f));
            panels.Draw(Current, game);
        }
        else DrawPrompt(game);
        DrawToasts();
    }

    void DrawPopups()
    {
        var cam = Camera.main;
        float scale = Screen.height / Ui.Height;
        foreach (var p in popups)
        {
            Vector3 s = cam.WorldToScreenPoint(p.At + Vector3.up * p.Age * 1.5f);
            var c = p.Color;
            c.a = 1 - p.Age / .7f;
            Ui.Label(new Rect(s.x / scale - 80, (Screen.height - s.y) / scale - 20, 160, 40), p.Text, p.Big ? 30 : 20, c, TextAnchor.MiddleCenter);
        }
    }

    void DrawStatus(GameManager game)
    {
        var player = game.Player;
        var run = game.Run;
        var hp = player.Health;
        Ui.Bar(new Rect(20, 18, 300, 28), hp.Current / hp.Max, new Color(.72f, .13f, .18f));
        Ui.Label(new Rect(20, 18, 300, 28), $"{Mathf.CeilToInt(hp.Current)} / {Mathf.CeilToInt(hp.Max)}", 15, Color.white, TextAnchor.MiddleCenter);
        Ui.Bar(new Rect(20, 48, 220, 20), player.Mana / player.MaxMana, new Color(.2f, .38f, .8f));

        var weapon = player.Combat;
        var box = new Rect(20, 74, 52, 52);
        Ui.Slot(box, weapon.Weapon.Color);
        Ui.Icon(new Rect(26, 80, 40, 40), weapon.Weapon.Icon);
        if (weapon.SkillLeft > 0) Ui.Fill(new Rect(24, 78, 44, 44 * Mathf.Clamp01(weapon.SkillLeft / weapon.Data.cooldown)), new Color(0, 0, 0, .7f));
        Ui.Label(new Rect(80, 76, 260, 24), weapon.Weapon.Name, 15, weapon.Weapon.Color);
        Ui.Label(new Rect(80, 98, 260, 22), $"[K] {weapon.Data.skillName}", 13, weapon.SkillLeft > 0 || player.Mana < weapon.Data.mana ? Ui.Dim : Ui.Ink);
        Ui.Icon(new Rect(22, 132, 26, 26), "icon_potion");
        Ui.Label(new Rect(50, 132, 120, 26), $"[Q] {run.Count("potion")}", 15, Ui.Ink);

        float right = Ui.Width - 20;
        string where = game.Phase switch
        {
            Phase.Home => "시작 마을",
            Phase.Stage => $"{run.RegionData.name}  {run.Stage + 1} / {GameManager.StagesPerRegion}",
            Phase.Town => $"{run.RegionData.name}  중간 마을",
            _ => $"{run.RegionData.name}  보스",
        };
        Ui.Label(new Rect(right - 400, 16, 400, 28), where, 20, Ui.Ink, TextAnchor.MiddleRight);
        Ui.Label(new Rect(right - 200, 44, 174, 24), run.Gold.ToString(), 17, Ui.Gold, TextAnchor.MiddleRight);
        Ui.Icon(new Rect(right - 24, 44, 24, 24), "icon_gold");
        if (game.Phase == Phase.Stage)
            Ui.Label(new Rect(right - 300, 70, 300, 22), game.World.Sealed ? $"출구 봉인 해제까지 {game.World.KillsNeeded - game.World.Kills}마리" : "출구가 열렸습니다",
                14, game.World.Sealed ? Ui.Dim : Ui.Good, TextAnchor.MiddleRight);

        if (game.Phase == Phase.Stage) DrawMap(game, right);

        if (game.Boss != null)
        {
            var b = game.Boss;
            Ui.Label(new Rect(0, 598, Ui.Width, 26), b.Data.name, 19, Ui.Ink, TextAnchor.MiddleCenter);
            Ui.Bar(new Rect(Ui.Width / 2 - 300, 626, 600, 24), b.Health.Current / b.Health.Max, new Color(.6f, .1f, .3f));
        }
        if (title != null && titleAge < 2.6f)
        {
            float a = Mathf.Clamp01(Mathf.Min(titleAge * 3, 2.6f - titleAge));
            Ui.Label(new Rect(0, 190, Ui.Width, 80), title, 46, new Color(.95f, .88f, .75f, a), TextAnchor.MiddleCenter);
        }
        if (game.Phase == Phase.Home && !IsOpen)
            Ui.Label(new Rect(0, 684, Ui.Width, 28), "A/D 이동   Space 점프(공중에서 한 번 더)   S+Space 내려가기   W/S 사다리와 계단   Shift 대시   J/좌클릭 공격   K/우클릭 스킬   Q 물약   F 상호작용   E 가방",
                14, Ui.Ink, TextAnchor.MiddleCenter);
    }

    /// 가 본 방만 드러나는 작은 지도. 밝은 점이 플레이어, 오른쪽 끝 표시가 출구다.
    void DrawMap(GameManager game, float right)
    {
        const float width = 270, tall = 13;
        var w = game.World;
        Vector2 at = game.Player.transform.position;
        var box = new Rect(right - width, 98, width, tall * 5);
        Ui.Fill(new Rect(box.x - 4, box.y - 4, box.width + 8, box.height + 8), new Color(0, 0, 0, .45f));
        float scale = width / w.Width;
        float Row(float y) => box.y + (2 - Mathf.Clamp(Mathf.Floor((y + .5f) / DungeonBuilder.CellHeight), -2, 2)) * tall;
        foreach (var room in w.Rooms)
        {
            if (!room.Seen && room.Area.Contains(at)) room.Seen = true;
            var r = new Rect(box.x + room.Area.x * scale + 1, Row(room.Area.y) + 1, room.Area.width * scale - 2, tall - 2);
            Ui.Fill(r, room.Seen ? new Color(.62f, .52f, .38f) : new Color(.3f, .28f, .32f, .55f));
        }
        Ui.Fill(new Rect(box.xMax - 9, Row(0) + 1, 5, tall - 2), w.Sealed ? Ui.Dim : GameData.Hex(w.Region.accent));
        Ui.Fill(new Rect(box.x + at.x * scale - 3, Row(at.y) + 3, 7, 7), Color.white);
    }

    void DrawPrompt(GameManager game)
    {
        if (game.Nearby == null) return;
        var r = new Rect(Ui.Width / 2 - 260, 540, 520, 40);
        Ui.Slot(r, Color.white);
        Ui.Label(r, "[F] " + game.Nearby.Prompt(), 16, Ui.Gold, TextAnchor.MiddleCenter);
    }

    void DrawToasts()
    {
        for (int i = 0; i < toasts.Count; i++)
        {
            var c = toasts[i].Color;
            c.a = Mathf.Clamp01(3.5f - toasts[i].Age);
            Ui.Label(new Rect(20, 650 - (toasts.Count - i) * 24, 420, 24), toasts[i].Text, 15, c);
        }
    }

    void DrawResult(GameManager game)
    {
        Ui.Fill(new Rect(0, 0, Ui.Width, Ui.Height), new Color(0, 0, 0, .7f));
        var r = new Rect(Ui.Width / 2 - 280, 190, 560, 320);
        Ui.Panel(r);
        Ui.Label(new Rect(r.x, r.y + 30, r.width, 60), game.Won ? "저주가 걷혔습니다" : "쓰러졌습니다", 38, game.Won ? Ui.Gold : Ui.Bad, TextAnchor.MiddleCenter);
        Ui.Label(new Rect(r.x + 40, r.y + 105, r.width - 80, 110),
            $"도달한 곳: {game.Run.RegionData.name} {(game.Phase == Phase.Boss ? "보스" : $"{game.Run.Stage + 1}스테이지")}\n처치한 몬스터: {game.Run.Kills}\n\n이번 도전의 장비와 재료는 사라지고, 스킨과 제작법, 도감은 남습니다.",
            16, Ui.Ink, TextAnchor.UpperCenter);
        if (Ui.Button(new Rect(r.x + 180, r.yMax - 76, 200, 46), "[R] 마을로 귀환")) game.GoHome();
    }
}
