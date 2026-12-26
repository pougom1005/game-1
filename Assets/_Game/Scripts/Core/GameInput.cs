using UnityEngine;
using UnityEngine.InputSystem;

/// 키 배치는 이 파일에서만 바꾼다.
public static class GameInput
{
    static Keyboard K => Keyboard.current;
    static Mouse M => Mouse.current;

    public static float Move => K == null ? 0 :
        (K.dKey.isPressed || K.rightArrowKey.isPressed ? 1 : 0) - (K.aKey.isPressed || K.leftArrowKey.isPressed ? 1 : 0);
    public static bool Up => K != null && (K.wKey.isPressed || K.upArrowKey.isPressed);
    public static bool Down => K != null && (K.sKey.isPressed || K.downArrowKey.isPressed);
    public static bool JumpPressed => K != null && K.spaceKey.wasPressedThisFrame;
    public static bool JumpHeld => K != null && K.spaceKey.isPressed;
    public static bool DashPressed => K != null && K.leftShiftKey.wasPressedThisFrame;
    public static bool AttackHeld => K != null && K.jKey.isPressed || M != null && M.leftButton.isPressed;
    /// 마우스 커서가 가리키는 게임 속 위치. 마우스가 없으면 fallback
    public static Vector2 Pointer(Vector2 fallback) => M == null ? fallback : (Vector2)Camera.main.ScreenToWorldPoint(M.position.ReadValue());
    public static bool SkillPressed => K != null && K.kKey.wasPressedThisFrame || M != null && M.rightButton.wasPressedThisFrame;
    public static bool PotionPressed => K != null && K.qKey.wasPressedThisFrame;
    public static bool UsePressed => K != null && K.fKey.wasPressedThisFrame;
    public static bool BagPressed => K != null && K.eKey.wasPressedThisFrame;
    public static bool PausePressed => K != null && K.escapeKey.wasPressedThisFrame;
    public static bool RestartPressed => K != null && K.rKey.wasPressedThisFrame;
}
