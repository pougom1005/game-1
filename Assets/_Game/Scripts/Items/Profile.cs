using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

/// Run이 끝나도 남는 기록: 스킨, 제작법, 도감.
[Serializable]
public class Profile
{
    [Serializable] public class KillCount { public string id; public int count; }

    public List<string> skins = new() { "warrior" };
    public List<string> recipes = new();
    public List<string> items = new();
    public List<KillCount> monsters = new();
    public int kills, bosses, runecrafts, runs, clears, bestRegion;
    public string lastSkin = "warrior", lastWeapon = "sword";

    public static Profile Current { get; private set; } = new();
    static string FilePath => Path.Combine(Application.persistentDataPath, "profile.json");

    public static void Load()
    {
        Current = new Profile();
        if (!File.Exists(FilePath)) return;
        try { Current = JsonUtility.FromJson<Profile>(File.ReadAllText(FilePath)) ?? new Profile(); }
        catch (Exception e)
        {
            // 읽지 못한 기록을 덮어쓰지 않도록 따로 남겨 둔다.
            File.Copy(FilePath, FilePath + ".broken", true);
            Debug.LogWarning("기록 파일을 읽지 못해 새로 시작합니다: " + e.Message);
        }
    }

    public void Save()
    {
        string temp = FilePath + ".tmp";
        File.WriteAllText(temp, JsonUtility.ToJson(this, true));
        File.Copy(temp, FilePath, true);
        File.Delete(temp);
    }

    public bool HasSkin(string id) => skins.Contains(id);
    public int KillsOf(string id) => monsters.Find(m => m.id == id)?.count ?? 0;

    public void Killed(MonsterData m)
    {
        kills++;
        if (m.IsBoss) bosses++;
        var entry = monsters.Find(x => x.id == m.id);
        if (entry == null) monsters.Add(entry = new KillCount { id = m.id });
        entry.count++;
        CheckSkins();
    }

    public void RuneCrafted()
    {
        runecrafts++;
        CheckSkins();
    }

    /// 재료를 처음 얻으면 그 재료를 쓰는 제작법도 기록된다.
    public void FindItem(string id)
    {
        if (items.Contains(id)) return;
        items.Add(id);
        int before = recipes.Count;
        foreach (var r in GameData.Recipes)
            if (!recipes.Contains(r.Id) && r.Costs.Any(c => c.id == id)) recipes.Add(r.Id);
        if (recipes.Count > before) GameHud.Toast($"새 제작법 {recipes.Count - before}개를 발견했습니다", new Color(1, .85f, .5f));
    }

    public int Progress(SkinData s) => s.unlock switch { "bosses" => bosses, "kills" => kills, "runecrafts" => runecrafts, _ => 0 };

    void CheckSkins()
    {
        foreach (var s in GameData.Skins)
        {
            if (HasSkin(s.id) || Progress(s) < s.unlockValue) continue;
            skins.Add(s.id);
            GameHud.Toast($"스킨 해금: {s.name}", new Color(1, .8f, .3f));
            Save();
        }
    }
}
