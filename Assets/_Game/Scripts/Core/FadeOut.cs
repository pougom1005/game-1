using UnityEngine;

public class FadeOut : MonoBehaviour
{
    public Vector2 Velocity;
    public float Gravity;
    public bool Along; // 날아가는 쪽으로 눕는다.
    SpriteRenderer view;
    Color color;
    Vector3 size;
    float time, age, grow;

    public FadeOut Begin(SpriteRenderer target, float duration, float endScale)
    {
        view = target;
        color = target.color;
        size = transform.localScale;
        time = duration;
        grow = endScale;
        return this;
    }

    void Update()
    {
        age += Time.deltaTime;
        float t = age / time;
        if (t >= 1) { Destroy(gameObject); return; }
        Velocity.y -= Gravity * Time.deltaTime;
        if (Along) transform.right = Velocity;
        transform.position += (Vector3)(Velocity * Time.deltaTime);
        view.color = new Color(color.r, color.g, color.b, color.a * (1 - t * t));
        transform.localScale = size * Mathf.Lerp(1, grow, t);
    }
}
