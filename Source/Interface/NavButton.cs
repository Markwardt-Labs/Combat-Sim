namespace Markwardt.CombatSim;

/// <summary>An entry of a menu's main list: serif capitals that light up and step aside when the entry is chosen.</summary>
internal sealed partial class NavButton : Button
{
    /// <summary>Makes the entry.</summary>
    /// <param name="ui">The look.</param>
    /// <param name="title">Its name.</param>
    /// <param name="action">What it does.</param>
    /// <param name="size">The size of its letters.</param>
    /// <param name="width">How wide it is.</param>
    public NavButton(UiKit ui, string title, Action action, int size = 27, float width = 430)
    {
        this.ui = ui;
        this.title = title.ToUpperInvariant();
        this.size = size;
        CustomMinimumSize = new Vector2(width, size * 2);
        SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        TooltipText = "";

        foreach (string state in (string[])["normal", "hover", "pressed", "hover_pressed", "disabled", "focus"])
        {
            AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        }

        Pressed += action;
        MouseEntered += TakeFocus;
        FocusEntered += QueueRedraw;
        FocusExited += QueueRedraw;
    }

    private readonly UiKit ui;
    private readonly string title;
    private readonly int size;
    private string note = "";
    private float glow;

    /// <summary>A few quiet words beside the name, such as what is chosen there now.</summary>
    public string Note
    {
        get => note;
        set
        {
            if (note != value)
            {
                note = value;
                QueueRedraw();
            }
        }
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        float goal = HasFocus() ? 1 : 0;

        if (glow != goal)
        {
            glow = Mathf.MoveToward(glow, goal, (float)delta * 7);
            QueueRedraw();
        }
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        float eased = glow * glow * (3 - (2 * glow));
        float baseline = MathF.Round((Size.Y + ui.Display.GetAscent(size) - ui.Display.GetDescent(size)) / 2);
        float start = 4 + (26 * eased);
        Color ink = Disabled ? ui.Faint : ui.Dim.Lerp(Colors.White, eased);
        ui.Paint.Fade(this, new Rect2(0, 5, Size.X, Size.Y - 10), ui.Accent with { A = 0.34f * eased }, ui.Accent with { A = 0 });
        DrawRect(new Rect2(0, 5, 3, Size.Y - 10), ui.AccentBright with { A = eased });
        ui.Paint.Diamond(this, new Vector2(15, Size.Y / 2), 4.5f, ui.Lantern with { A = eased });
        DrawString(ui.Display, new Vector2(start, baseline), title, HorizontalAlignment.Left, -1, size, ink);

        if (note.Length > 0)
        {
            float after = start + ui.Paint.Width(ui.Display, title, size) + 18;
            DrawString(ui.Body, new Vector2(after, baseline - 2), note, HorizontalAlignment.Left, -1, 15, ui.Faint.Lerp(ui.Lantern, eased * 0.8f));
        }
    }

    private void TakeFocus()
    {
        if (!Disabled && IsVisibleInTree())
        {
            GrabFocus();
        }
    }
}
