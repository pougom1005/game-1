using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    const float LookAhead = 3, Raise = 3.2f; // 진행 방향과 위쪽을 더 보여 준다.
    Camera cam;
    Vector2 position;
    float shake, ahead;

    void Awake()
    {
        cam = GetComponent<Camera>();
        Fx.SetupCamera(cam);
    }

    public void Shake(float amount) => shake = Mathf.Max(shake, amount);

    public void Snap()
    {
        FitPixels();
        ahead = 0;
        position = Goal();
        Apply();
    }

    // 도트 하나가 항상 화면 픽셀의 정수배가 되도록 화면 크기를 맞춘다.
    void FitPixels()
    {
        int zoom = Mathf.Max(1, Mathf.RoundToInt(cam.pixelHeight / 270f));
        cam.orthographicSize = cam.pixelHeight / (2f * Art.PixelsPerUnit * zoom);
    }

    void LateUpdate()
    {
        var game = GameManager.Instance;
        if (game == null || game.Player == null || game.World == null) return;
        FitPixels();
        float dt = Time.deltaTime;
        ahead = Mathf.MoveTowards(ahead, game.Player.Facing * LookAhead, 7 * dt);
        var goal = Goal();
        position.x = Mathf.Lerp(position.x, goal.x, 1 - Mathf.Exp(-8 * dt));
        position.y = Mathf.Lerp(position.y, goal.y, 1 - Mathf.Exp(-5 * dt)); // 점프할 때 화면이 덜 흔들리게 한다.
        shake = Mathf.MoveTowards(shake, 0, Time.unscaledDeltaTime * 1.5f);
        Apply();
    }

    Vector2 Goal()
    {
        var game = GameManager.Instance;
        Vector2 p = game.Player.transform.position;
        float half = cam.orthographicSize * cam.aspect;
        float right = game.World.Width - half;
        float x = right <= half ? game.World.Width / 2 : Mathf.Clamp(p.x + ahead, half, right);
        float tall = cam.orthographicSize;
        return new Vector2(x, Mathf.Clamp(p.y + Raise, game.World.Lowest + tall, game.World.Highest - tall));
    }

    void Apply()
    {
        Vector2 offset = Time.timeScale > 0 ? Random.insideUnitCircle * shake : Vector2.zero;
        transform.position = new Vector3(position.x + offset.x, position.y + offset.y, -10);
    }
}
