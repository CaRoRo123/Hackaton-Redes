using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Input bridge used by the bundled Starter Assets first/third person controllers.</summary>
public class StarterAssetsInputs : MonoBehaviour
{
    [Header("Character Input Values")]
    public Vector2 move;
    public Vector2 look;
    public bool jump;
    public bool sprint;

    [Header("Movement Settings")]
    public bool analogMovement;
    public bool lookFromTouch;

    [Header("Mouse Cursor Settings")]
    public bool cursorLocked = true;
    public bool cursorInputForLook = true;

    public void OnMove(InputValue value) => move = value.Get<Vector2>();
    public void OnLook(InputValue value)
    {
        if (cursorInputForLook) look = value.Get<Vector2>();
    }
    public void OnJump(InputValue value) => jump = value.isPressed;
    public void OnSprint(InputValue value) => sprint = value.isPressed;

    void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus) SetCursorState(cursorLocked);
    }
    void SetCursorState(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
    }
}
