using UnityEngine;

/// 제자리에서 숨 쉬며 플레이어를 바라본다.
public class Npc : MonoBehaviour
{
    public BodyView View;

    void Update()
    {
        View.Idle();
        View.transform.localScale = new Vector3(GameManager.Instance.Player.transform.position.x < transform.position.x ? -1 : 1, 1, 1);
    }
}
