using UnityEngine;

/// 몬스터가 없는 안전지대. 시작 마을과 지역마다 있는 중간 마을.
public static class TownBuilder
{
    /// Run을 시작하기 전 스킨과 무기를 고르는 곳
    public static World Home()
    {
        var w = new World("시작 마을", GameData.Regions[0]);
        w.Ground(40, 0);
        w.Prop("house", 5, 0, -5);
        Station(w, "skin_altar", 11, "영혼의 거울: 스킨 선택", Panel.Skins);
        Station(w, "weapon_rack", 17, "무기 거치대: 기본 무기 선택", Panel.Rack);
        Station(w, "library", 24, "기록 보관소: 도감", Panel.Codex);
        Npc(w, "npc_elder", 29, "길잡이와 대화", Panel.Elder);
        w.Portal(35, 0, () => "새로운 도전 시작", GameManager.Instance.Advance);
        Lights(w);
        w.Finish();
        return w;
    }

    public static World Middle(RunState run)
    {
        var w = new World(run.RegionData.name + " 마을", run.RegionData);
        w.Ground(50, 0);
        Station(w, "forge", 9, "대장간: 제작, 룬 조합, 강화", Panel.Smith);
        Npc(w, "npc_smith", 11.5f, "대장간: 제작, 룬 조합, 강화", Panel.Smith);
        Station(w, "stall", 18, "상점: 구매, 판매, 마석", Panel.Shop);
        Npc(w, "npc_merchant", 20.5f, "상점: 구매, 판매, 마석", Panel.Shop);
        Station(w, "enchanter", 27, "인챈트 제단: 마석 분해, 장비 인챈트", Panel.Enchant);
        Npc(w, "npc_witch", 29.5f, "인챈트 제단: 마석 분해, 장비 인챈트", Panel.Enchant);
        Station(w, "house", 36, "창고: 장비와 재료 정리", Panel.Bag);
        Npc(w, "npc_elder", 40.5f, "촌장과 대화", Panel.Elder);
        w.Portal(46, 0, () => $"보스에게 도전: {GameData.Monster(run.RegionData.boss).name}", GameManager.Instance.Advance);
        Lights(w);
        w.Finish();
        return w;
    }

    static void Station(World w, string sprite, float x, string prompt, Panel panel) =>
        Interactable.Add(w.Prop(sprite, x, 0, -4).gameObject, () => prompt, () => GameHud.Instance.Open(panel), 2);

    static void Npc(World w, string sheet, float x, string prompt, Panel panel)
    {
        var go = new GameObject(sheet);
        go.transform.SetParent(w.Root, false);
        go.transform.position = new Vector3(x, 0, 0);
        go.AddComponent<Npc>().View = BodyView.Create(sheet, go.transform, 0, 2);
        Interactable.Add(go, () => prompt, () => GameHud.Instance.Open(panel), 1.3f);
    }

    static void Lights(World w)
    {
        for (float x = 7; x < w.Width - 2; x += 7) w.Prop("lamp", x, 0, -3);
    }
}
