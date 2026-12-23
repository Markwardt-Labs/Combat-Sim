namespace Markwardt.CombatSim;

/// <summary>The look of all menus, and shortcuts for building them.</summary>
internal sealed class UiKit
{
    /// <summary>The color of highlights.</summary>
    public Color Accent { get; } = new(0.86f, 0.24f, 0.2f);

    /// <summary>Makes the theme.</summary>
    /// <returns>The theme.</returns>
    public Theme MakeTheme()
    {
        Theme theme = new() { DefaultFontSize = 18 };
        Color ink = new(0.06f, 0.06f, 0.08f, 0.88f);

        foreach (string type in (string[])["Button", "OptionButton", "CheckButton"])
        {
            theme.SetStylebox("normal", type, Box(new Color(0.16f, 0.16f, 0.2f, 0.95f)));
            theme.SetStylebox("hover", type, Box(new Color(0.26f, 0.24f, 0.28f)));
            theme.SetStylebox("pressed", type, Box(Accent.Darkened(0.2f)));
            theme.SetStylebox("disabled", type, Box(new Color(0.12f, 0.12f, 0.14f, 0.7f)));
            theme.SetStylebox("focus", type, Box(Colors.Transparent, Accent));
        }

        theme.SetStylebox("normal", "LineEdit", Box(new Color(0.03f, 0.03f, 0.05f, 0.9f), new Color(0.3f, 0.3f, 0.36f)));
        theme.SetStylebox("focus", "LineEdit", Box(Colors.Transparent, Accent));
        theme.SetStylebox("panel", "PanelContainer", Box(ink, new Color(0.3f, 0.26f, 0.26f), 16));
        return theme;
    }

    /// <summary>Makes a line of text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="size">The size.</param>
    /// <param name="color">The color, or null for the usual one.</param>
    /// <returns>The label.</returns>
    public Label Label(string text, int size = 18, Color? color = null)
    {
        Label label = new() { Text = text };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color ?? new Color(0.9f, 0.88f, 0.85f));
        return label;
    }

    /// <summary>Makes a button.</summary>
    /// <param name="text">Its text.</param>
    /// <param name="action">What it does.</param>
    /// <returns>The button.</returns>
    public Button Button(string text, Action action)
    {
        Button button = new() { Text = text, CustomMinimumSize = new Vector2(0, 38) };
        button.Pressed += action;
        return button;
    }

    /// <summary>Makes a stack of controls.</summary>
    /// <param name="children">The controls from top to bottom.</param>
    /// <returns>The stack.</returns>
    public VBoxContainer Column(params Control[] children)
        => Fill(new VBoxContainer(), children);

    /// <summary>Makes a row of controls.</summary>
    /// <param name="children">The controls from left to right.</param>
    /// <returns>The row.</returns>
    public HBoxContainer Row(params Control[] children)
        => Fill(new HBoxContainer(), children);

    /// <summary>Puts a control on a panel.</summary>
    /// <param name="content">The control.</param>
    /// <returns>The panel.</returns>
    public PanelContainer Panel(Control content)
        => Fill(new PanelContainer(), content);

    /// <summary>Puts a name before a control.</summary>
    /// <param name="name">The name.</param>
    /// <param name="control">The control.</param>
    /// <returns>The row.</returns>
    public HBoxContainer Named(string name, Control control)
    {
        Label label = Label(name, 16, new Color(0.7f, 0.68f, 0.66f));
        label.CustomMinimumSize = new Vector2(110, 0);
        control.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        return Row(label, control);
    }

    private T Fill<T>(T container, params Control[] children)
        where T : Container
    {
        container.AddThemeConstantOverride("separation", 8);

        foreach (Control child in children)
        {
            container.AddChild(child);
        }

        return container;
    }

    private StyleBoxFlat Box(Color fill, Color? border = null, int margin = 9)
    {
        StyleBoxFlat box = new() { BgColor = fill, DrawCenter = fill.A > 0 };
        box.SetCornerRadiusAll(4);
        box.SetContentMarginAll(margin);

        if (border is { } color)
        {
            box.BorderColor = color;
            box.SetBorderWidthAll(2);
        }

        return box;
    }
}
