namespace Markwardt.CombatSim;

/// <summary>
/// The first screen: the title and a list of where to go over a picture of the valley, and a page for each entry of the list.
/// Backing out of a page leads to the list again.
/// </summary>
internal sealed partial class MainMenu : Control
{
    /// <summary>Builds the screen.</summary>
    /// <param name="ui">The look.</param>
    /// <param name="content">The game content.</param>
    /// <param name="settings">The settings.</param>
    /// <param name="assets">Where models, materials and textures come from.</param>
    /// <param name="clips">The animations.</param>
    /// <param name="message">Why the last game ended, or nothing.</param>
    public MainMenu(UiKit ui, IGameContent content, ISettingsStore settings, IAssetLibrary assets, IClipLibrary clips, string message)
    {
        this.ui = ui;
        this.content = content;
        this.settings = settings;
        this.assets = assets;
        this.message = message;
        Theme = ui.Theme;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        browser = OpenBrowser();
        shade = new MenuShade(ui);
        dialog = new MenuDialog(ui);
        sheet = new PageSheet(ui, "Combat Sim", Back);
        busyWords = ui.Heading("", 26);
        HostPage host = new(ui, settings);
        join = new JoinPage(ui, settings, browser is not null);
        host.HostWanted += (port, bots) => HostWanted?.Invoke(port, bots);
        join.JoinWanted += Join;
        AddChild(shade);
        BuildFront();
        AddChild(sheet);
        Add("host", "Host game", host);
        Add("join", "Join game", join);
        Add("fighter", "Fighter", new LoadoutPanel(ui, content, settings, new FighterArt(assets, clips), "Who you are in the valley, and what you carry.", true));
        Add("settings", "Settings", new SettingsPanel(ui, settings));
        Add("controls", "Controls", new ControlsPanel(ui));
        Enter(new NavButton(ui, "Quit", Leave));
        entries[0].FocusNeighborTop = entries[0].GetPathTo(entries[^1]);
        entries[^1].FocusNeighborBottom = entries[^1].GetPathTo(entries[0]);
        BuildBusy();
        AddChild(dialog);
        Describe();
    }

    private readonly UiKit ui;
    private readonly IGameContent content;
    private readonly ISettingsStore settings;
    private readonly IAssetLibrary assets;
    private readonly LanBrowser? browser;
    private readonly MenuShade shade;
    private readonly MenuDialog dialog;
    private readonly PageSheet sheet;
    private readonly MarginContainer front = new();
    private readonly VBoxContainer list = new();
    private readonly Control busy = new() { Visible = false, MouseFilter = MouseFilterEnum.Stop, FocusMode = FocusModeEnum.All };
    private readonly Label busyWords;
    private readonly JoinPage join;
    private readonly Dictionary<string, (MenuPage Page, NavButton Entry)> pages = [];
    private readonly List<NavButton> entries = [];
    private readonly string message;
    private readonly double backdropDelay = 0.5;
    private MenuBackdrop? backdrop;
    private NavButton? origin;
    private Control? held;
    private string foundKey = "none yet";
    private double time;
    private double waited;

    /// <summary>Asks to host a game on a port with a number of bots.</summary>
    public event Action<int, int>? HostWanted;

    /// <summary>Asks to join the game at an address.</summary>
    public event Action<string>? JoinWanted;

    /// <summary>The names of the pages, in the order of the list.</summary>
    public IReadOnlyList<string> Pages => [.. pages.Keys];

    /// <summary>Whether the picture behind the menu stands and is in full view.</summary>
    public bool IsSettled => backdrop is { IsReady: true } && shade.Cover < 0.03f;

    /// <summary>Opens a page.</summary>
    /// <param name="name">One of <see cref="Pages"/>.</param>
    public void Open(string name)
    {
        if (pages.TryGetValue(name, out (MenuPage Page, NavButton Entry) found))
        {
            Show(found.Page, found.Entry);
        }
    }

    /// <summary>Goes back one step: out of a notice, out of a page, or to the way out of the game.</summary>
    public void Back()
    {
        if (dialog.IsOpen)
        {
            dialog.Close();
        }
        else if (busy.Visible)
        {
            return;
        }
        else if (sheet.Page is not null)
        {
            sheet.Close();
            front.Visible = true;
            front.Modulate = Colors.White with { A = 0 };
            front.CreateTween().TweenProperty(front, "modulate:a", 1f, 0.16);
            Describe();
            (origin ?? entries[0]).GrabFocus();
        }
        else
        {
            entries[^1].GrabFocus();
        }
    }

    /// <summary>Tells the player something that went wrong, over whatever page is open.</summary>
    /// <param name="text">The message.</param>
    /// <param name="title">What it is about.</param>
    public void Notify(string text, string title = "Notice")
    {
        if (busy.Visible)
        {
            busy.Visible = false;

            if (held is not null && IsInstanceValid(held) && held.IsVisibleInTree())
            {
                held.GrabFocus();
            }
        }

        dialog.Tell(title, text);
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        entries[0].GrabFocus();

        if (message.Length > 0)
        {
            Notify(message, "Returned to the menu");
        }
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        time += delta;
        waited += Math.Min(delta, 0.1);

        // The picture waits a moment, so that a menu that is skipped at once need not pay for it.
        if (backdrop is null && waited >= backdropDelay && !IsQueuedForDeletion())
        {
            backdrop = new MenuBackdrop(assets, settings.Current.Quality);
            AddChild(backdrop);
        }

        shade.Cover = Mathf.MoveToward(shade.Cover, backdrop?.Veil ?? 1, (float)delta * 1.4f);
        shade.Depth = Mathf.MoveToward(shade.Depth, sheet.Page is null ? 0 : 1, (float)delta * 4);

        if (busy.Visible)
        {
            busyWords.Modulate = Colors.White with { A = 0.7f + (0.3f * MathF.Sin((float)time * 4)) };
        }

        if (browser is null)
        {
            return;
        }

        browser.Update(delta);
        IReadOnlyList<FoundGame> games = browser.Games;
        string key = string.Join('|', games);

        if (key != foundKey)
        {
            foundKey = key;
            join.List(games);
            pages["join"].Entry.Note = games.Count switch { 0 => "", 1 => "1 game found", _ => $"{games.Count} games found" };
        }
    }

    /// <inheritdoc />
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("ui_cancel"))
        {
            Back();
            GetViewport().SetInputAsHandled();
        }
    }

    /// <inheritdoc />
    public override void _ExitTree()
        => browser?.Dispose();

    private void BuildFront()
    {
        Label title = ui.Label("COMBAT SIM", 104);
        title.AddThemeFontOverride("font", ui.Title);
        title.AddThemeColorOverride("font_shadow_color", ui.Night with { A = 0.55f });
        title.AddThemeConstantOverride("shadow_offset_x", 0);
        title.AddThemeConstantOverride("shadow_offset_y", 4);
        title.AddThemeConstantOverride("shadow_outline_size", 10);
        Label tagline = ui.Label("West and east meet in a valley of rain.\nEveryone fights everyone, and the fallen return.", 20, ui.Dim);
        tagline.AddThemeColorOverride("font_shadow_color", ui.Night with { A = 0.6f });
        tagline.AddThemeConstantOverride("shadow_offset_x", 0);
        tagline.AddThemeConstantOverride("shadow_offset_y", 1);
        tagline.AddThemeConstantOverride("shadow_outline_size", 6);
        list.AddThemeConstantOverride("separation", 0);
        VBoxContainer column = ui.Stack(0,
            ui.Gap(112),
            ui.Bar(10, new GlyphIcon(ui, 16, false) { Glyph = UiGlyph.Diamond, Tint = ui.AccentBright }, ui.Caption("Open battle for sixteen", ui.Lantern)),
            title,
            ui.Gap(2),
            ui.Rule(ui.Accent, 120),
            ui.Gap(16),
            tagline,
            ui.Gap(44),
            list,
            ui.Gap(),
            ui.Hints(("Enter", "A", "Choose"), ("Esc", "B", "Quit")));
        front.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        front.AddThemeConstantOverride("margin_left", 76);
        front.AddThemeConstantOverride("margin_right", 76);
        front.AddThemeConstantOverride("margin_bottom", 34);
        front.AddChild(column);
        AddChild(front);
    }

    private void BuildBusy()
    {
        busy.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        ColorRect dim = new() { Color = ui.Night with { A = 0.8f }, MouseFilter = MouseFilterEnum.Ignore };
        dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        CenterContainer center = new() { MouseFilter = MouseFilterEnum.Ignore };
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        center.AddChild(busyWords);
        busy.AddChild(dim);
        busy.AddChild(center);
        AddChild(busy);
    }

    private void Add(string name, string title, MenuPage page)
    {
        NavButton entry = new(ui, title, () => Open(name));
        sheet.Add(page);
        pages.Add(name, (page, entry));
        Enter(entry);
    }

    private void Enter(NavButton entry)
    {
        entries.Add(entry);
        list.AddChild(entry);
    }

    private void Show(MenuPage page, NavButton from)
    {
        origin = from;
        front.Visible = false;
        sheet.Turn(page);
    }

    // The list says beside its entries what is chosen behind them.
    private void Describe()
    {
        GameSettingsData current = settings.Current;
        ClassDefinition kind = content.Classes[Math.Clamp((int)current.Loadout.Class, 0, content.Classes.Count - 1)];
        pages["fighter"].Entry.Note = $"{current.Name}, {kind.Name}";
    }

    private void Leave()
        => GetTree().Quit();

    // Finding a host by name can take a while, and nothing else should be started meanwhile.
    private void Join(string goal)
    {
        if (busy.Visible)
        {
            return;
        }

        held = GetViewport().GuiGetFocusOwner();
        busyWords.Text = "SEEKING THE HOST";
        busy.Visible = true;
        busy.GrabFocus();
        JoinWanted?.Invoke(goal);
    }

    private LanBrowser? OpenBrowser()
    {
        try
        {
            return new LanBrowser(new UdpTransport(), NetConfig.DefaultPort);
        }
        catch (SocketException)
        {
            return null;
        }
    }
}
