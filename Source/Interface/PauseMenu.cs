namespace Markwardt.CombatSim;

/// <summary>
/// The menu over a running game: a list of where to go, and a page behind most of its entries. Backing out of a page leads to
/// the list again and backing out of the list to the fight, which does not wait for any of this.
/// </summary>
internal sealed partial class PauseMenu : Control
{
    /// <summary>Builds the menu, closed.</summary>
    /// <param name="ui">The look.</param>
    /// <param name="content">The game content.</param>
    /// <param name="settings">The settings.</param>
    /// <param name="art">What the bodies of fighters are built from.</param>
    /// <param name="note">A line about the game, such as how others can join it.</param>
    public PauseMenu(UiKit ui, IGameContent content, ISettingsStore settings, FighterArt art, string note)
    {
        this.ui = ui;
        Visible = false;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        shade = new MenuShade(ui) { Cover = 0, Depth = 0.45f };
        dialog = new MenuDialog(ui);
        sheet = new PageSheet(ui, "The fight goes on", Back);
        LoadoutPanel loadout = new(ui, content, settings, art, "A new choice counts from your next life.", false);
        loadout.Changed += chosen => LoadoutChosen?.Invoke(chosen);
        AddChild(shade);
        BuildFront(note);
        AddChild(sheet);
        Enter(new NavButton(ui, "Resume", () => ResumeWanted?.Invoke()));
        Add("fighter", "Fighter", loadout);
        Add("settings", "Settings", new SettingsPanel(ui, settings));
        Add("controls", "Controls", new ControlsPanel(ui));
        Enter(new NavButton(ui, "Leave match", AskToLeave));
        entries[0].FocusNeighborTop = entries[0].GetPathTo(entries[^1]);
        entries[^1].FocusNeighborBottom = entries[^1].GetPathTo(entries[0]);
        AddChild(dialog);
    }

    private readonly UiKit ui;
    private readonly MenuShade shade;
    private readonly MenuDialog dialog;
    private readonly PageSheet sheet;
    private readonly MarginContainer front = new();
    private readonly VBoxContainer list = new();
    private readonly Dictionary<string, (MenuPage Page, NavButton Entry)> pages = [];
    private readonly List<NavButton> entries = [];
    private NavButton? origin;

    /// <summary>Asks to go back to the fight.</summary>
    public event Action? ResumeWanted;

    /// <summary>Asks to leave the game.</summary>
    public event Action? LeaveWanted;

    /// <summary>Tells what to fight with in the next life.</summary>
    public event Action<Loadout>? LoadoutChosen;

    /// <summary>The names of the pages, in the order of the list.</summary>
    public IReadOnlyList<string> Pages => [.. pages.Keys];

    /// <summary>Shows the menu at its list.</summary>
    public void Open()
    {
        dialog.Close();
        sheet.Close();
        front.Visible = true;
        Visible = true;
        Modulate = Colors.White with { A = 0 };
        CreateTween().TweenProperty(this, "modulate:a", 1f, 0.14);
        entries[0].GrabFocus();
    }

    /// <summary>Hides the menu and everything open in it.</summary>
    public void Close()
    {
        dialog.Close();
        sheet.Close();
        Visible = false;
        GetViewport()?.GuiReleaseFocus();
    }

    /// <summary>Opens a page.</summary>
    /// <param name="name">One of <see cref="Pages"/>.</param>
    public void Turn(string name)
    {
        if (pages.TryGetValue(name, out (MenuPage Page, NavButton Entry) found))
        {
            origin = found.Entry;
            front.Visible = false;
            sheet.Turn(found.Page);
        }
    }

    /// <summary>Goes back one step: out of a question, out of a page, or out of the menu.</summary>
    public void Back()
    {
        if (dialog.IsOpen)
        {
            dialog.Close();
        }
        else if (sheet.Page is not null)
        {
            sheet.Close();
            front.Visible = true;
            (origin ?? entries[0]).GrabFocus();
        }
        else
        {
            ResumeWanted?.Invoke();
        }
    }

    /// <summary>Asks whether the player means to leave, since the score does not come along.</summary>
    public void AskToLeave()
        => dialog.Ask("Leave the match?", "Your kills and deaths are not kept, and a game you host ends for everyone in it.", "Leave match", "Stay", () => LeaveWanted?.Invoke());

    /// <inheritdoc />
    public override void _Process(double delta)
        => shade.Depth = Mathf.MoveToward(shade.Depth, sheet.Page is null ? 0.45f : 1.9f, (float)delta * 6);

    /// <inheritdoc />
    public override void _UnhandledInput(InputEvent @event)
    {
        if (IsVisibleInTree() && @event.IsActionPressed("ui_cancel"))
        {
            Back();
            GetViewport().SetInputAsHandled();
        }
    }

    private void BuildFront(string note)
    {
        list.AddThemeConstantOverride("separation", 0);
        VBoxContainer column = ui.Stack(0,
            ui.Gap(150),
            ui.Bar(10, new GlyphIcon(ui, 16, false) { Glyph = UiGlyph.Diamond, Tint = ui.AccentBright }, ui.Caption("The fight goes on", ui.Lantern)),
            ui.Heading("Menu", 64),
            ui.Gap(2),
            ui.Rule(ui.Accent, 96),
            ui.Gap(40),
            list,
            ui.Gap(),
            ui.Caption("This game"),
            ui.Gap(6),
            ui.Label(note, 17, ui.Dim),
            ui.Gap(26),
            ui.Hints(("Enter", "A", "Choose"), ("Esc", "B", "Resume")));
        front.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        front.AddThemeConstantOverride("margin_left", 76);
        front.AddThemeConstantOverride("margin_right", 76);
        front.AddThemeConstantOverride("margin_bottom", 34);
        front.AddChild(column);
        AddChild(front);
    }

    private void Add(string name, string title, MenuPage page)
    {
        NavButton entry = new(ui, title, () => Turn(name));
        sheet.Add(page);
        pages.Add(name, (page, entry));
        Enter(entry);
    }

    private void Enter(NavButton entry)
    {
        entries.Add(entry);
        list.AddChild(entry);
    }
}
