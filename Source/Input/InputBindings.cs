namespace Markwardt.CombatSim;

/// <summary>Registers the default keys, mouse buttons and gamepad controls.</summary>
internal sealed class InputBindings
{
    private readonly float deadZone = 0.25f;

    /// <summary>Adds every action to the engine's input map.</summary>
    public void Register()
    {
        Add(ActionKeys.Forward, OnKey(Key.W), OnAxis(JoyAxis.LeftY, -1));
        Add(ActionKeys.Back, OnKey(Key.S), OnAxis(JoyAxis.LeftY, 1));
        Add(ActionKeys.Left, OnKey(Key.A), OnAxis(JoyAxis.LeftX, -1));
        Add(ActionKeys.Right, OnKey(Key.D), OnAxis(JoyAxis.LeftX, 1));
        Add(ActionKeys.LookUp, OnAxis(JoyAxis.RightY, -1));
        Add(ActionKeys.LookDown, OnAxis(JoyAxis.RightY, 1));
        Add(ActionKeys.LookLeft, OnAxis(JoyAxis.RightX, -1));
        Add(ActionKeys.LookRight, OnAxis(JoyAxis.RightX, 1));
        Add(ActionKeys.Light, OnMouse(MouseButton.Left), OnButton(JoyButton.X));
        Add(ActionKeys.Heavy, OnKey(Key.E), OnMouse(MouseButton.Xbutton1), OnButton(JoyButton.Y));
        Add(ActionKeys.Block, OnMouse(MouseButton.Right), OnAxis(JoyAxis.TriggerLeft, 1));
        Add(ActionKeys.Dodge, OnKey(Key.Shift), OnButton(JoyButton.RightShoulder));
        Add(ActionKeys.Jump, OnKey(Key.Space), OnButton(JoyButton.A));
        Add(ActionKeys.Grab, OnKey(Key.F), OnAxis(JoyAxis.TriggerRight, 1));
        Add(ActionKeys.Blade, OnKey(Key.G), OnMouse(MouseButton.Xbutton2), OnButton(JoyButton.B));
        Add(ActionKeys.Special, OnKey(Key.R), OnButton(JoyButton.LeftShoulder));
        Add(ActionKeys.Skill1, OnKey(Key.Key1), OnButton(JoyButton.DpadLeft));
        Add(ActionKeys.Skill2, OnKey(Key.Key2), OnButton(JoyButton.DpadUp));
        Add(ActionKeys.Skill3, OnKey(Key.Key3), OnButton(JoyButton.DpadRight));
        Add(ActionKeys.Ultimate, OnKey(Key.Key4), OnKey(Key.X), OnButton(JoyButton.LeftStick));
        Add(ActionKeys.Swap, OnKey(Key.Q), OnMouse(MouseButton.WheelUp), OnMouse(MouseButton.WheelDown), OnButton(JoyButton.DpadDown));
        Add(ActionKeys.Lock, OnMouse(MouseButton.Middle), OnKey(Key.T), OnButton(JoyButton.RightStick));
        Add(ActionKeys.Scores, OnKey(Key.Tab), OnButton(JoyButton.Back));
        Add(ActionKeys.Chat, OnKey(Key.Enter));
        Add(ActionKeys.Menu, OnKey(Key.Escape), OnButton(JoyButton.Start));
    }

    private void Add(StringName action, params InputEvent[] events)
    {
        if (InputMap.HasAction(action))
        {
            return;
        }

        InputMap.AddAction(action, deadZone);

        foreach (InputEvent trigger in events)
        {
            InputMap.ActionAddEvent(action, trigger);
        }
    }

    private InputEvent OnKey(Key key)
        => new InputEventKey { PhysicalKeycode = key, Device = -1 };

    private InputEvent OnMouse(MouseButton button)
        => new InputEventMouseButton { ButtonIndex = button, Device = -1 };

    private InputEvent OnButton(JoyButton button)
        => new InputEventJoypadButton { ButtonIndex = button, Device = -1 };

    private InputEvent OnAxis(JoyAxis axis, float direction)
        => new InputEventJoypadMotion { Axis = axis, AxisValue = direction, Device = -1 };
}
