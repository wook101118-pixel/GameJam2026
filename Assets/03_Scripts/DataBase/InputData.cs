using System;
using UnityEngine;
using UnityEngine.InputSystem;

[CreateAssetMenu(fileName = "InputData", menuName = "DataBase/InputData")]
public class InputData : ScriptableObject, Controls.IUIActions
{
    private Controls                controls;
    private InputAction             toggleModeAction;
    private bool                    shiftOnPress;
    private static bool             IsShiftDown => Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
    public Vector2                  ScreenPoint { get; private set; }
    public bool                     ShiftPressed => shiftOnPress || IsShiftDown;
    public bool                     CtrlPressed => Keyboard.current != null && Keyboard.current.ctrlKey.isPressed;

    public event Action<Vector2>    PointChanged;
    public event Action<Vector2>    LeftButtonDown;
    public event Action<Vector2>    LeftButtonUp;
    public event Action<Vector2>    RightButtonDown;
    public event Action             Cancel;
    public event Action             ToggleMode;

    public void EnableInput()
    {
        if (controls != null) return;

        controls = new Controls();
        controls.UI.SetCallbacks(this);
        controls.UI.Enable();

        toggleModeAction = new InputAction("ToggleMode", InputActionType.Button, "<Keyboard>/tab");
        toggleModeAction.performed += OnToggleMode;
        toggleModeAction.Enable();
    }

    public void DisableInput()
    {
        if (controls == null) return;

        toggleModeAction.performed -= OnToggleMode;
        toggleModeAction.Disable();
        toggleModeAction.Dispose();
        toggleModeAction = null;
        shiftOnPress = false;

        controls.UI.SetCallbacks(null);
        controls.UI.Disable();
        controls.Dispose();
        controls = null;
    }

    private void OnDisable() => DisableInput();

    public void OnPoint(InputAction.CallbackContext context)
    {
        if (!context.performed) return;

        ScreenPoint = context.ReadValue<Vector2>();
        PointChanged?.Invoke(ScreenPoint);
    }

    public void OnClick(InputAction.CallbackContext context)
    {
        if (!context.performed) return;

        if (context.ReadValueAsButton())
        {
            // Keep additive selection if Shift is released before the mouse button.
            shiftOnPress = IsShiftDown;
            LeftButtonDown?.Invoke(ScreenPoint);
        }
        else
        {
            LeftButtonUp?.Invoke(ScreenPoint);
            shiftOnPress = false;
        }
    }

    private void OnToggleMode(InputAction.CallbackContext context) => ToggleMode?.Invoke();

    public void OnRightClick(InputAction.CallbackContext context)
    {
        if (context.performed && context.ReadValueAsButton()) RightButtonDown?.Invoke(ScreenPoint);
    }

    public void OnCancel(InputAction.CallbackContext context)
    {
        if (context.performed) Cancel?.Invoke();
    }

    #region temp
    public void OnMiddleClick(InputAction.CallbackContext context) { }
    public void OnNavigate(InputAction.CallbackContext context) { }
    public void OnScrollWheel(InputAction.CallbackContext context) { }
    public void OnSubmit(InputAction.CallbackContext context) { }
    public void OnTrackedDeviceOrientation(InputAction.CallbackContext context) { }
    public void OnTrackedDevicePosition(InputAction.CallbackContext context) { }
    #endregion
}
