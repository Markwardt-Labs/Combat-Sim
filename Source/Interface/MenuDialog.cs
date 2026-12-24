namespace Markwardt.CombatSim;

/// <summary>
/// A notice or a question in the middle of the screen. While it is open nothing behind it can be reached, and whoever owns it
/// closes it when the player backs out.
/// </summary>
internal sealed partial class MenuDialog : Control
{
    /// <summary>Makes the dialog, closed.</summary>
    /// <param name="ui">The look.</param>
    public MenuDialog(UiKit ui)
    {
        Visible = false;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        heading = ui.Heading("", 26);
        words = ui.Paragraph("", 18, ui.Ink with { A = 0.86f });
        yes = ui.Primary("", Confirm);
        no = ui.Button("", Close);
        yes.CustomMinimumSize = new Vector2(190, 48);
        no.CustomMinimumSize = new Vector2(150, 48);
        HBoxContainer buttons = ui.Row(ui.Gap(), no, yes);
        PanelContainer panel = ui.Panel(ui.Stack(16, heading, ui.Rule(ui.Accent, 72), words, ui.Gap(6), buttons));
        panel.CustomMinimumSize = new Vector2(580, 0);
        panel.AddThemeStyleboxOverride("panel", ui.Box(new Color(0.03f, 0.042f, 0.048f, 0.97f), ui.Line with { A = 0.42f }, 34, 28));
        CenterContainer center = new();
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        center.AddChild(panel);
        ColorRect dim = new() { Color = ui.Night with { A = 0.72f }, MouseFilter = MouseFilterEnum.Ignore };
        dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(dim);
        AddChild(center);
    }

    private readonly Label heading;
    private readonly Label words;
    private readonly Button yes;
    private readonly Button no;
    private Action? confirmed;
    private Control? before;

    /// <summary>Whether it is open.</summary>
    public bool IsOpen => Visible;

    /// <summary>Tells the player something.</summary>
    /// <param name="title">What it is about.</param>
    /// <param name="text">The message.</param>
    public void Tell(string title, string text)
        => Present(title, text, "Understood", null, null);

    /// <summary>Asks the player to confirm something.</summary>
    /// <param name="title">What it is about.</param>
    /// <param name="text">What follows from it.</param>
    /// <param name="accept">The word for going ahead.</param>
    /// <param name="refuse">The word for backing out.</param>
    /// <param name="action">What to do when the player goes ahead.</param>
    public void Ask(string title, string text, string accept, string refuse, Action action)
        => Present(title, text, accept, refuse, action);

    /// <summary>Closes the dialog without doing anything, and gives the keyboard back to what had it.</summary>
    public void Close()
    {
        if (!Visible)
        {
            return;
        }

        Visible = false;
        confirmed = null;

        if (before is not null && IsInstanceValid(before) && before.IsVisibleInTree())
        {
            before.GrabFocus();
        }

        before = null;
    }

    private void Present(string title, string text, string accept, string? refuse, Action? action)
    {
        before = Visible ? before : GetViewport().GuiGetFocusOwner();
        heading.Text = title.ToUpperInvariant();
        words.Text = text;
        yes.Text = accept.ToUpperInvariant();
        no.Text = (refuse ?? "").ToUpperInvariant();
        no.Visible = refuse is not null;
        confirmed = action;
        Visible = true;

        // The keyboard stays within the dialog: its buttons only lead to each other.
        foreach (Button button in (Button[])[yes, no])
        {
            Button other = button == yes && no.Visible ? no : yes;
            button.FocusNeighborLeft = button.FocusNeighborRight = button.FocusNext = button.FocusPrevious = button.GetPathTo(other);
            button.FocusNeighborTop = button.FocusNeighborBottom = button.GetPathTo(button);
        }

        // Backing out is what a careless press should do.
        (refuse is null ? yes : no).GrabFocus();
    }

    private void Confirm()
    {
        Action? action = confirmed;
        Close();
        action?.Invoke();
    }
}
