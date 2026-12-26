using UnityEngine;

/// 플레이어가 가까이 오면 한 번만 몬스터를 불러낸다.
public class AmbushTrigger : MonoBehaviour
{
    World world;
    (MonsterData monster, float x)[] group;
    float power;

    public static void Create(World w, Vector2 at, (MonsterData, float)[] group, float power)
    {
        var go = new GameObject("Ambush");
        go.transform.SetParent(w.Root, false);
        go.transform.position = at;
        var t = go.AddComponent<AmbushTrigger>();
        (t.world, t.group, t.power) = (w, group, power);
    }

    void Update()
    {
        Vector2 to = GameManager.Instance.Player.transform.position - transform.position;
        if (Mathf.Abs(to.x) > 3 || to.y is < -1 or > 6) return;
        Sound.Play("alarm");
        GameHud.Toast("매복이다!", new Color(1, .5f, .4f));
        GameManager.Instance.View.Shake(.25f);
        foreach (var (monster, x) in group)
            world.Spawn(monster, new Vector2(x, transform.position.y + monster.h / 2 + .3f), true, power);
        Destroy(gameObject);
    }
}
