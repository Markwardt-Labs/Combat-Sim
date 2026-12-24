namespace Markwardt.CombatSim;

/// <summary>
/// Lists what keys do, as stands at the foot of a screen, and names them after whatever the player last had in hand: the keyboard
/// or the gamepad.
/// </summary>
internal sealed partial class HintBar : HBoxContainer
{
    /// <summary>Builds the row.</summary>
    /// <param name="ui">The look.</param>
    /// <param name="hints">For each entry the name of its key, of its control on a gamepad, and what they do.</param>
    public HintBar(UiKit ui, IReadOnlyList<(string Key, string Pad, string Use)> hints)
    {
        foreach ((string key, string pad, string use) in hints)
        {
            Label cap = ui.Key(key);
            caps.Add((cap, key, pad));
            AddChild(cap);
            AddChild(ui.Label(use, 15, ui.Dim));
            AddChild(ui.Gap(0, 14));
        }
    }

    private readonly List<(Label Cap, string Key, string Pad)> caps = [];
    private bool usesPad;

    /// <summary>Whether the row names the controls of a gamepad at the moment.</summary>
    public bool UsesPad
    {
        get => usesPad;
        set
        {
            if (usesPad == value)
            {
                return;
            }

            usesPad = value;

            foreach ((Label cap, string key, string pad) in caps)
            {
                cap.Text = value ? pad : key;
            }
        }
    }

    /// <inheritdoc />
    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventJoypadButton or InputEventJoypadMotion { AxisValue: > 0.5f or < -0.5f })
        {
            UsesPad = true;
        }
        else if (@event is InputEventKey or InputEventMouseButton)
        {
            UsesPad = false;
        }
    }
}
