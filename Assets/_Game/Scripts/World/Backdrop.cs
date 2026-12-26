using UnityEngine;

/// 카메라를 따라가며 층마다 다른 속도로 흐르는 배경.
public class Backdrop : MonoBehaviour
{
    float speed, period, y, fixedY;

    public static void Create(World world)
    {
        string id = world.Region.id;
        Add(world, $"bg_{id}_0", 1, -30, 0, 1);
        Add(world, $"bg_{id}_1", .85f, -29, -1.4f, .9f);
        Add(world, $"bg_{id}_2", .6f, -28, -2.6f, .75f);
        Camera.main.backgroundColor = GameData.Hex(world.Region.sky);
    }

    static void Add(World world, string sprite, float follow, int order, float y, float followY)
    {
        var r = Art.Draw(sprite, world.Root, Vector2.zero, order);
        float w = r.sprite.bounds.size.x, h = r.sprite.bounds.size.y;
        r.drawMode = SpriteDrawMode.Tiled;
        r.size = new Vector2(w * 5, h);
        var b = r.gameObject.AddComponent<Backdrop>();
        (b.speed, b.period, b.y, b.fixedY) = (follow, w, y, followY);
    }

    void LateUpdate()
    {
        Vector2 cam = Camera.main.transform.position;
        // 그림 한 장 너비만큼씩 밀어 끝없이 이어지게 한다.
        float x = -Mathf.Repeat(cam.x * (1 - speed), period);
        float lift = (cam.y - 5.4f) * (fixedY - 1);
        transform.position = new Vector3(cam.x + x, cam.y + y + lift, 0);
    }
}
