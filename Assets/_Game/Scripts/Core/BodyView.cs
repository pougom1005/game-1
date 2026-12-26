using UnityEngine;

/// 13장짜리 그림 줄에서 상태에 맞는 장면을 골라 보여 준다.
public class BodyView : MonoBehaviour
{
    public SpriteRenderer Skin { get; private set; }
    public int Frame { get; private set; }
    Sprite[] frames;

    public static BodyView Create(string sheet, Transform parent, float feetY, int order, int count = Art.FrameCount)
    {
        var go = new GameObject("View");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0, feetY, 0);
        var v = go.AddComponent<BodyView>();
        v.Skin = go.AddComponent<SpriteRenderer>();
        v.Skin.sortingOrder = order;
        v.frames = Art.Sheet(sheet, count);
        v.Show(Art.Idle);
        return v;
    }

    public void Show(int frame) => Skin.sprite = frames[Frame = frame];
    public void Idle() => Show(Art.Idle + (Mathf.Repeat(Time.time + transform.position.x, 1) < .5f ? 0 : 1));
    public void Run(float speed) => Show(Art.Run + (int)Mathf.Repeat(Time.time * (4 + speed), 6));
}
