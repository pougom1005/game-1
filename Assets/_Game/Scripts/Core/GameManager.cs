using UnityEngine;

public enum Phase { Home, Stage, Town, Boss }

/// Run의 흐름: 시작 마을 → (스테이지 5개 → 중간 마을 → 보스) x 지역 수.
public class GameManager : MonoBehaviour
{
    public const int StagesPerRegion = 5;
    public static GameManager Instance { get; private set; }

    public Phase Phase { get; private set; }
    public RunState Run { get; private set; }
    public World World { get; private set; }
    public Player Player { get; private set; }
    public Enemy Boss { get; private set; }
    public CameraFollow View { get; private set; }
    public Interactable Nearby { get; private set; }
    public bool Ended { get; private set; } // 사망 또는 최종 보스 처치
    public bool Won { get; private set; }

    float hitStop;
    bool wasSealed;

    void Awake()
    {
        Instance = this;
        GameData.Load();
        Profile.Load();
        View = Camera.main.GetComponent<CameraFollow>();
        gameObject.AddComponent<Sound>();
    }

    void Start() => GoHome();

    void OnDestroy() => Time.timeScale = 1;

    // ───────── 진행 ─────────

    /// 새 Run을 준비한다. 이전 Run의 물건은 RunState와 함께 사라진다.
    public void GoHome()
    {
        var p = Profile.Current;
        Ended = Won = false;
        Prepare(p.HasSkin(p.lastSkin) ? p.lastSkin : "warrior", p.lastWeapon);
        Phase = Phase.Home;
        Enter(TownBuilder.Home());
    }

    /// 시작 마을에서 고른 스킨과 무기로 캐릭터를 다시 만든다.
    public void Prepare(string skin, string weapon)
    {
        var at = Player != null ? (Vector2)Player.transform.position : Vector2.up;
        if (Player != null) Destroy(Player.gameObject);
        Run = new RunState(skin, GameData.Weapon(weapon) != null ? weapon : "sword");
        Player = Player.Create(Run);
        Player.Place(at);
        Profile.Current.lastSkin = Run.Skin;
        Profile.Current.lastWeapon = Run.Weapon.Base;
    }

    public void Advance()
    {
        switch (Phase)
        {
            case Phase.Home:
                Profile.Current.runs++;
                EnterStage(0, 0);
                break;
            case Phase.Stage when Run.Stage < StagesPerRegion - 1:
                EnterStage(Run.Region, Run.Stage + 1);
                break;
            case Phase.Stage:
                Phase = Phase.Town;
                Run.QuestDone = false;
                Player.Health.Heal(Player.Health.Max);
                Enter(TownBuilder.Middle(Run));
                break;
            case Phase.Town:
                Phase = Phase.Boss;
                Enter(StageBuilder.Boss(Run));
                Boss = World.Enemies[0];
                GameHud.Title(Boss.Data.name);
                Sound.Play("roar", null, .8f, .8f, .5f);
                break;
            case Phase.Boss:
                EnterStage(Run.Region + 1, 0);
                break;
        }
        Profile.Current.Save();
    }

    void EnterStage(int region, int stage)
    {
        Phase = Phase.Stage;
        Run.Region = region;
        Run.Stage = stage;
        Profile.Current.bestRegion = Mathf.Max(Profile.Current.bestRegion, region);
        Enter(StageBuilder.Stage(Run));
        if (stage != 0) return;
        GameHud.Title(Run.RegionData.name);
        Sound.Play("bell");
    }

    void Enter(World world)
    {
        if (World != null)
        {
            World.Root.gameObject.SetActive(false); // 파괴는 프레임 끝에 일어나므로 충돌체를 먼저 끈다.
            Destroy(World.Root.gameObject);
        }
        if (World != null) Sound.Play("portal");
        World = world;
        wasSealed = world.Sealed;
        Boss = null;
        Player.Place(world.Start);
        View.Snap();
    }

    public void EnemyDied(Enemy enemy)
    {
        World.Kills++;
        Profile.Current.Killed(enemy.Data);
        Player.OnKill();
        if (enemy != Boss) return;

        Boss = null;
        HitStop(.3f);
        View.Shake(.7f);
        foreach (var e in World.Enemies) Destroy(e.gameObject);
        World.Enemies.Clear();
        if (Run.Region == GameData.Regions.Length - 1)
        {
            Profile.Current.clears++;
            End(true);
            return;
        }
        World.KillsNeeded = 0;
        World.Portal(World.Width / 2, 0, () => $"다음 지역으로: {GameData.Regions[Run.Region + 1].name}", Advance);
        GameHud.Title(GameData.Regions[Run.Region + 1].name + " 해금");
        Profile.Current.Save();
    }

    public void PlayerDied() => End(false);

    void End(bool won)
    {
        if (Ended) return;
        Ended = true;
        Sound.Play(won ? "victory" : "defeat");
        Won = won;
        Player.Health.Invulnerable = true;
        Profile.Current.Save();
    }

    // ───────── 매 프레임 ─────────

    public void HitStop(float seconds) => hitStop = Mathf.Max(hitStop, seconds);

    void Update()
    {
        var hud = GameHud.Instance;
        hitStop -= Time.unscaledDeltaTime;
        Time.timeScale = hud.IsOpen ? 0 : hitStop > 0 ? .05f : 1;
        if (Ended)
        {
            hud.Close();
            Nearby = null;
            if (GameInput.RestartPressed) GoHome();
            return;
        }
        if (wasSealed && !World.Sealed) Sound.Play("unlock"); // 출구가 열렸다.
        wasSealed = World.Sealed;
        if (GameInput.PausePressed) { if (hud.IsOpen) hud.Close(); else hud.Open(Panel.Pause); return; }
        if (GameInput.BagPressed) { if (hud.IsOpen) hud.Close(); else hud.Open(Panel.Bag); return; }
        if (hud.IsOpen)
        {
            if (GameInput.UsePressed) hud.Close();
            return;
        }
        Nearby = Interactable.Near(Player.transform.position);
        if (Nearby != null && GameInput.UsePressed) Nearby.Use();
    }
}
