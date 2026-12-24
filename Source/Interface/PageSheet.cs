namespace Markwardt.CombatSim;

/// <summary>
/// The frame the pages of a menu are shown in, one at a time: the heading of the page and what it is about, the page itself, and
/// below it the way back and what the keys do.
/// </summary>
internal sealed partial class PageSheet : MarginContainer
{
    /// <summary>Builds the frame, hidden.</summary>
    /// <param name="ui">The look.</param>
    /// <param name="caption">A few words above the heading, such as the name of the game.</param>
    /// <param name="leave">What the way back does.</param>
    public PageSheet(UiKit ui, string caption, Action leave)
    {
        Visible = false;
        heading = ui.Heading("", 46);
        about = ui.Label("", 18, ui.Dim);
        back = ui.Button("Back", leave);
        back.CustomMinimumSize = new Vector2(150, 44);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddThemeConstantOverride("margin_left", 76);
        AddThemeConstantOverride("margin_right", 76);
        AddThemeConstantOverride("margin_top", 40);
        AddThemeConstantOverride("margin_bottom", 30);
        AddChild(ui.Stack(0,
            ui.Caption(caption, ui.Lantern),
            heading,
            ui.Gap(4),
            ui.Rule(ui.Accent, 84),
            ui.Gap(12),
            about,
            ui.Gap(22),
            holder,
            ui.Gap(18),
            ui.Row(back, ui.Gap(), ui.Hints(("Enter", "A", "Choose"), ("Esc", "B", "Back")))));
    }

    private readonly Label heading;
    private readonly Label about;
    private readonly Button back;
    private readonly MarginContainer holder = new() { SizeFlagsVertical = SizeFlags.ExpandFill };

    /// <summary>The page that is shown, or null.</summary>
    public MenuPage? Page { get; private set; }

    /// <summary>Takes a page in, hidden.</summary>
    /// <param name="page">The page.</param>
    public void Add(MenuPage page)
    {
        page.Visible = false;
        holder.AddChild(page);
    }

    /// <summary>Shows a page in place of whatever is shown, and gives it the keyboard.</summary>
    /// <param name="page">A page that was taken in.</param>
    public void Turn(MenuPage page)
    {
        if (Page is not null)
        {
            Page.Visible = false;
        }

        Page = page;
        page.Open();
        page.Visible = true;
        heading.Text = page.Heading.ToUpperInvariant();
        about.Text = page.About;
        Visible = true;
        Modulate = Colors.White with { A = 0 };
        CreateTween().TweenProperty(this, "modulate:a", 1f, 0.16);
        (page.Entry ?? back).GrabFocus();
    }

    /// <summary>Hides the frame and its page.</summary>
    public void Close()
    {
        if (Page is not null)
        {
            Page.Visible = false;
            Page = null;
        }

        Visible = false;
    }
}
