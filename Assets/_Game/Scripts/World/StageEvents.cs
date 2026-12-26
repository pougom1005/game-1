using UnityEngine;

/// 스테이지마다 하나씩 만나는 특수 사건.
public static class StageEvents
{
    public static void Place(World w, float x, float floor)
    {
        switch (Random.Range(0, 3))
        {
            case 0: Altar(w, x, floor); break;
            case 1: Spring(w, x, floor); break;
            default: Coffin(w, x, floor); break;
        }
    }

    // 체력을 바치고 룬을 얻는다.
    static void Altar(World w, float x, float floor)
    {
        var view = w.Prop("altar", x, floor);
        Interactable use = null;
        use = Interactable.Add(view.gameObject, () => "피의 제단: 현재 체력의 30%를 바치고 룬을 얻는다", () =>
        {
            var hp = GameManager.Instance.Player.Health;
            hp.Current = Mathf.Max(1, hp.Current * .7f);
            Sound.Play("altar");
            Art.Burst(view.transform.position + Vector3.up, new Color(.9f, .1f, .2f), 20, 6);
            Loot.Drop(Drops.Rune(1), 1, (Vector2)view.transform.position + Vector2.up);
            view.color = Color.gray;
            Object.Destroy(use);
        });
    }

    static void Spring(World w, float x, float floor)
    {
        var view = w.Prop("spring", x, floor);
        Interactable use = null;
        use = Interactable.Add(view.gameObject, () => "치유의 샘: 최대 체력의 35% 회복", () =>
        {
            var hp = GameManager.Instance.Player.Health;
            hp.Heal(hp.Max * .35f);
            Sound.Play("heal");
            Art.Burst(view.transform.position + Vector3.up, new Color(.4f, 1, .8f), 20, 5);
            view.color = Color.gray;
            Object.Destroy(use);
        });
    }

    // 정예를 깨우는 대신 큰 보상을 받는다.
    static void Coffin(World w, float x, float floor)
    {
        var view = w.Prop("coffin", x, floor);
        Interactable use = null;
        use = Interactable.Add(view.gameObject, () => "봉인된 관: 정예를 깨우고 보물을 얻는다", () =>
        {
            var elite = GameData.Monster(w.Region.elite);
            Sound.Play("chest");
            Sound.Play("roar", null, .6f, 1.2f, .25f);
            w.Spawn(elite, new Vector2(x + 2.5f, floor + elite.h / 2 + .2f), true);
            Drops.FromChest((Vector2)view.transform.position + Vector2.up, true);
            view.color = Color.gray;
            Object.Destroy(use);
        });
    }
}
