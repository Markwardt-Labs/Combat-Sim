namespace Markwardt.CombatSim;

/// <summary>Lists the controls in groups by what they are for, with the keys and gamepad controls read from the input map.</summary>
internal sealed partial class ControlsPanel : MenuPage
{
    /// <summary>Builds the page.</summary>
    /// <param name="ui">The look.</param>
    public ControlsPanel(UiKit ui)
    {
        this.ui = ui;
        VBoxContainer left = ui.Stack(22,
            Group("Movement",
                Bound("Move", "Attacks go where you push", ActionKeys.Forward, ActionKeys.Left, ActionKeys.Back, ActionKeys.Right),
                Row("Look", "", ["Mouse"], ["Right stick"]),
                Bound("Dodge, hold to sprint", "Also out of a struck guard", ActionKeys.Dodge),
                Bound("Jump", "Into a wall: wall run. Again: wall jump", ActionKeys.Jump)),
            Group("Attack",
                Bound("Light attack", "Chains into strings", ActionKeys.Light),
                Bound("Heavy attack", "Hold to charge. After lights: launcher or finisher", ActionKeys.Heavy),
                Bound("Grab, throw", "Light to strike, grab again to throw. Breaks grabs too", ActionKeys.Grab),
                Bound("Throwing blade", "", ActionKeys.Blade),
                Bound("Lock on", "Flick the look aside for the next enemy", ActionKeys.Lock)));
        VBoxContainer right = ui.Stack(22,
            Group("Defence",
                Bound("Block, parry", "Stops all in front. Just in time: parry", ActionKeys.Block)),
            Group("Arts",
                Bound("Special move of the weapon", "In the air: a flying strike", ActionKeys.Special),
                Bound("Skills", "Cost mana and need time to come back", ActionKeys.Skill1, ActionKeys.Skill2, ActionKeys.Skill3),
                Bound("Ultimate", "At full fury", ActionKeys.Ultimate),
                Bound("Switch weapon", "Also in the middle of a string", ActionKeys.Swap)),
            Group("Other",
                Bound("Scores", "", ActionKeys.Scores),
                Bound("Chat", "", ActionKeys.Chat),
                Bound("Menu", "", ActionKeys.Menu)));
        left.SizeFlagsHorizontal = right.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        HBoxContainer columns = ui.Bar(56, left, right);
        columns.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(ui.Pad(columns, 4, 4));
        scroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        PanelContainer panel = ui.Panel(scroll);
        AddChild(panel);
    }

    private readonly UiKit ui;
    private readonly BindingNames names = new();
    private readonly ScrollContainer scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };

    /// <inheritdoc />
    public override string Heading => "Controls";

    /// <inheritdoc />
    public override string About => "Keyboard and mouse on the left, gamepad on the right.";

    private VBoxContainer Group(string name, params Control[] rows)
    {
        VBoxContainer group = ui.Stack(0, ui.Heading(name, 18, ui.Lantern), ui.Gap(8), ui.Rule(ui.Line with { A = 0.34f }));

        foreach (Control row in rows)
        {
            group.AddChild(row);
            group.AddChild(ui.Rule(ui.Line with { A = 0.1f }));
        }

        return group;
    }

    private Control Bound(string use, string note, params StringName[] actions)
        => Row(use, note, [.. actions.SelectMany(names.Keys).Distinct()], [.. actions.SelectMany(names.Pads).Distinct()]);

    private Control Row(string use, string note, IReadOnlyList<string> keys, IReadOnlyList<string> pads)
    {
        VBoxContainer words = ui.Stack(0, ui.Label(use, 17));

        if (note.Length > 0)
        {
            words.AddChild(ui.Label(note, 14, ui.Faint));
        }

        words.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        HBoxContainer board = Caps(keys, false);
        HBoxContainer pad = Caps(pads, true);
        board.CustomMinimumSize = new Vector2(170, 0);
        pad.CustomMinimumSize = new Vector2(150, 0);
        return ui.Pad(ui.Bar(14, words, board, pad), 2, 7);
    }

    private HBoxContainer Caps(IReadOnlyList<string> texts, bool isQuiet)
    {
        HBoxContainer caps = ui.Bar(5);
        caps.SizeFlagsVertical = SizeFlags.ShrinkCenter;

        foreach (string text in texts)
        {
            Label cap = ui.Key(text);

            if (isQuiet)
            {
                cap.AddThemeColorOverride("font_color", ui.Dim);
                cap.AddThemeStyleboxOverride("normal", ui.Box(new Color(0, 0, 0, 0.3f), ui.Line with { A = 0.3f }, 8, 2));
            }

            caps.AddChild(cap);
        }

        return caps;
    }
}
