namespace Markwardt.CombatSim;

/// <summary>Says in a few letters which key, mouse button or gamepad control an action is on, as the input map has it.</summary>
internal sealed class BindingNames
{
    /// <summary>Lists what an action is on for the keyboard and mouse.</summary>
    /// <param name="action">The action.</param>
    /// <returns>A short name for each key or button, without repeats.</returns>
    public IReadOnlyList<string> Keys(StringName action)
        => Names(action, false);

    /// <summary>Lists what an action is on for a gamepad.</summary>
    /// <param name="action">The action.</param>
    /// <returns>A short name for each control, without repeats.</returns>
    public IReadOnlyList<string> Pads(StringName action)
        => Names(action, true);

    /// <summary>Names the first control an action is on in as few letters as fit on the picture of a key.</summary>
    /// <param name="action">The action.</param>
    /// <param name="isPad">Whether to name the control of a gamepad rather than a key or mouse button.</param>
    /// <returns>The name, or nothing when the action is on nothing of that kind.</returns>
    public string Short(StringName action, bool isPad)
        => Names(action, isPad).FirstOrDefault("") switch
        {
            "Left click" => "LMB",
            "Right click" => "RMB",
            "Middle click" => "MMB",
            "D-pad up" => "\u2191",
            "D-pad down" => "\u2193",
            "D-pad left" => "\u2190",
            "D-pad right" => "\u2192",
            "Left stick" => "LS",
            "Right stick" => "RS",
            string name => name
        };

    /// <summary>Names one way of giving input.</summary>
    /// <param name="trigger">The key, button or stick.</param>
    /// <returns>A short name, or nothing when it has none.</returns>
    public string Name(InputEvent trigger)
        => trigger switch
        {
            InputEventKey key => NameKey(key),
            InputEventMouseButton button => button.ButtonIndex switch
            {
                MouseButton.Left => "Left click",
                MouseButton.Right => "Right click",
                MouseButton.Middle => "Middle click",
                MouseButton.WheelUp or MouseButton.WheelDown => "Wheel",
                MouseButton.Xbutton1 => "Side 1",
                MouseButton.Xbutton2 => "Side 2",
                _ => ""
            },
            InputEventJoypadButton button => button.ButtonIndex switch
            {
                JoyButton.A => "A",
                JoyButton.B => "B",
                JoyButton.X => "X",
                JoyButton.Y => "Y",
                JoyButton.LeftShoulder => "LB",
                JoyButton.RightShoulder => "RB",
                JoyButton.LeftStick => "L3",
                JoyButton.RightStick => "R3",
                JoyButton.Back => "Back",
                JoyButton.Start => "Start",
                JoyButton.DpadUp => "D-pad up",
                JoyButton.DpadDown => "D-pad down",
                JoyButton.DpadLeft => "D-pad left",
                JoyButton.DpadRight => "D-pad right",
                _ => ""
            },
            InputEventJoypadMotion motion => motion.Axis switch
            {
                JoyAxis.TriggerLeft => "LT",
                JoyAxis.TriggerRight => "RT",
                JoyAxis.LeftX or JoyAxis.LeftY => "Left stick",
                JoyAxis.RightX or JoyAxis.RightY => "Right stick",
                _ => ""
            },
            _ => ""
        };

    private IReadOnlyList<string> Names(StringName action, bool isPad)
        => !InputMap.HasAction(action)
            ? []
            : [.. InputMap.ActionGetEvents(action)
                .Where(trigger => (trigger is InputEventJoypadButton or InputEventJoypadMotion) == isPad)
                .Select(Name)
                .Where(name => name.Length > 0)
                .Distinct()];

    private string NameKey(InputEventKey key)
    {
        Key code = key.PhysicalKeycode != Key.None ? key.PhysicalKeycode : key.Keycode;
        return code switch
        {
            Key.Escape => "Esc",
            Key.Space => "Space",
            Key.Shift => "Shift",
            Key.Ctrl => "Ctrl",
            Key.Alt => "Alt",
            Key.Enter or Key.KpEnter => "Enter",
            Key.Tab => "Tab",
            _ => OS.GetKeycodeString(code)
        };
    }
}
