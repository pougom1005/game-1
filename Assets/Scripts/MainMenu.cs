using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    const string SaveKey = "SavedScene";

    public string firstScene = "1";
    public GameObject menuPanel;
    public GameObject settingsPanel;
    public Button loadButton;
    public Slider volumeSlider;
    public Toggle fullscreenToggle;
    Button newGameButton;
    Button settingsButton;
    Sprite frame;

    void Awake()
    {
        var sky = new GameObject("Blood moon", typeof(RectTransform), typeof(TitleSky));
        var rect = (RectTransform)sky.transform;
        rect.SetParent(transform, false);
        rect.SetAsFirstSibling();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;
        sky.GetComponent<TitleSky>().raycastTarget = false;

        var korean = Font.CreateDynamicFontFromOSFont(
            new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Noto Sans KR", "Arial" }, 40);
        if (korean)
            foreach (var label in GetComponentsInChildren<Text>(true))
                if (label.text != "GAME 1") label.font = korean;

        var title = menuPanel.transform.Find("Title").GetComponent<Text>();
        var serif = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Times New Roman" }, 112);
        if (serif && title.text == "GAME 1") title.font = serif;
        title.fontSize = 112;
        title.fontStyle = FontStyle.Bold;
        title.color = new Color32(255, 224, 162, 255);
        var shadow = title.gameObject.AddComponent<Shadow>();
        shadow.effectDistance = new Vector2(4, -7);
        shadow.effectColor = new Color32(62, 9, 27, 255);
        frame = MakeFrame();
        newGameButton = StyleButton(menuPanel, "NewGameButton", "새 게임");
        StyleButton(menuPanel, "LoadButton", "로드 게임");
        settingsButton = StyleButton(menuPanel, "SettingsButton", "설정");
        StyleButton(menuPanel, "QuitButton", "나가기");
        StyleButton(settingsPanel, "BackButton", "뒤로");
    }

    static Sprite MakeFrame()
    {
        const int w = 94, h = 20;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            int dx = Mathf.Min(x, w - 1 - x), dy = Mathf.Min(y, h - 1 - y);
            int edge = Mathf.Min(dx, dy, dx + dy - 4);
            int jewel = Mathf.Abs(dx - 7) + Mathf.Abs(dy - 9);
            Color32 ink = edge < 0 ? new Color32(0, 0, 0, 0)
                : edge == 0 ? new Color32(10, 6, 17, 255)
                : jewel <= 2 || (edge == 1 && dx < 8) ? new Color32(255, 203, 116, 255)
                : edge == 1 ? new Color32(186, 128, 82, 255)
                : y > 15 ? new Color32(90, 41, 52, 255)
                : new Color32(55, 21, 38, 255);
            tex.SetPixel(x, y, ink);
        }
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, w, h), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
    }

    void OnDestroy()
    {
        if (!frame) return;
        Destroy(frame.texture);
        Destroy(frame);
    }

    Button StyleButton(GameObject panel, string child, string caption)
    {
        var button = panel.transform.Find(child).GetComponent<Button>();
        var label = button.GetComponentInChildren<Text>(true);
        label.text = caption;
        button.image.sprite = frame;
        button.image.type = Image.Type.Simple;
        label.color = new Color32(255, 228, 183, 255);
        label.fontStyle = FontStyle.Bold;
        label.fontSize = 40;
        var colors = button.colors;
        colors.colorMultiplier = 2;
        colors.normalColor = new Color(.28f, .38f, .46f, .5f);
        colors.selectedColor = colors.highlightedColor = new Color(1, .65f, .5f, .5f);
        colors.pressedColor = new Color(.65f, .26f, .25f, .5f);
        colors.disabledColor = new Color(.15f, .21f, .29f, .5f);
        button.colors = colors;
        return button;
    }

    void Start()
    {
        AudioListener.volume = PlayerPrefs.GetFloat("Volume", 1f);
        volumeSlider.SetValueWithoutNotify(AudioListener.volume);
        fullscreenToggle.SetIsOnWithoutNotify(Screen.fullScreen);
        loadButton.interactable = HasSave();
        if (!loadButton.interactable)
            loadButton.GetComponentInChildren<Text>(true).color = new Color32(160, 143, 151, 255);
        settingsPanel.SetActive(false);
        menuPanel.SetActive(true);
        newGameButton.Select();
    }

    // 게임 중 저장할 때 호출: MainMenu.SaveGame();
    public static void SaveGame()
    {
        PlayerPrefs.SetString(SaveKey, SceneManager.GetActiveScene().name);
        PlayerPrefs.Save();
    }

    public void NewGame()
    {
        Adventure.resume = false;
        SceneManager.LoadScene(firstScene);
    }
    static bool HasSave() => Adventure.HasSave || (PlayerPrefs.HasKey(SaveKey) &&
        Application.CanStreamedLevelBeLoaded(PlayerPrefs.GetString(SaveKey)));

    public void LoadGame()
    {
        if (!HasSave()) return;
        Adventure.resume = Adventure.HasSave;
        SceneManager.LoadScene(Adventure.resume ? firstScene : PlayerPrefs.GetString(SaveKey));
    }

    public void OpenSettings()
    {
        menuPanel.SetActive(false);
        settingsPanel.SetActive(true);
        volumeSlider.Select();
    }

    public void CloseSettings()
    {
        settingsPanel.SetActive(false);
        menuPanel.SetActive(true);
        settingsButton.Select();
        PlayerPrefs.Save();
    }
    public void SetVolume(float v) { AudioListener.volume = v; PlayerPrefs.SetFloat("Volume", v); }
    public void SetFullscreen(bool on) => Screen.fullScreen = on;

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
