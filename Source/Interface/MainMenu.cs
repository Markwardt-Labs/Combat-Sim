namespace Markwardt.CombatSim;

/// <summary>The first screen: who to be, and whether to host or join.</summary>
internal sealed partial class MainMenu : Control
{
    private readonly UiKit ui;
    private readonly ISettingsStore settings;
    private readonly LanBrowser? browser;
    private readonly LineEdit name;
    private readonly SpinBox port;
    private readonly SpinBox bots;
    private readonly LineEdit address;
    private readonly VBoxContainer found = new();
    private readonly LoadoutPanel loadout;
    private string foundKey = "none yet";

    /// <summary>Builds the screen.</summary>
    /// <param name="ui">The look.</param>
    /// <param name="content">The game content.</param>
    /// <param name="settings">The settings.</param>
    /// <param name="message">Why the last game ended, or nothing.</param>
    public MainMenu(UiKit ui, IGameContent content, ISettingsStore settings, string message)
    {
        this.ui = ui;
        this.settings = settings;
        GameSettingsData current = settings.Current;
        Theme = ui.MakeTheme();
        SetAnchorsPreset(LayoutPreset.FullRect);
        name = new LineEdit { Text = current.Name, MaxLength = NetConfig.MaxName };
        port = new SpinBox { MinValue = 1024, MaxValue = 65535, Value = current.Port };
        bots = new SpinBox { MinValue = 0, MaxValue = World.MaxFighters - 1, Value = current.Bots };
        address = new LineEdit { Text = current.Address, PlaceholderText = "address or address:port" };
        loadout = new LoadoutPanel(ui, content, current.Loadout);
        browser = OpenBrowser();
        Build(message);
    }

    /// <summary>Asks to host a game on a port with a number of bots.</summary>
    public event Action<int, int>? HostWanted;

    /// <summary>Asks to join the game at an address.</summary>
    public event Action<string>? JoinWanted;

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (browser is null)
        {
            return;
        }

        browser.Update(delta);
        string key = string.Join('|', browser.Games);

        if (key != foundKey)
        {
            foundKey = key;
            ListGames(browser.Games);
        }
    }

    /// <inheritdoc />
    public override void _ExitTree()
        => browser?.Dispose();

    private void Build(string message)
    {
        AddChild(new ColorRect { Color = new Color(0.05f, 0.05f, 0.07f), AnchorRight = 1, AnchorBottom = 1 });
        AddChild(new ColorRect { Color = ui.Accent.Darkened(0.55f), AnchorRight = 1, OffsetTop = 0, OffsetBottom = 6 });
        CenterContainer center = new() { AnchorRight = 1, AnchorBottom = 1 };
        AddChild(center);

        Control host = ui.Panel(ui.Column(
            ui.Label("HOST", 22, ui.Accent),
            ui.Named("Port", port),
            ui.Named("Bots", bots),
            ui.Button("Host game", Host)));
        Control join = ui.Panel(ui.Column(
            ui.Label("JOIN", 22, ui.Accent),
            ui.Named("Address", address),
            ui.Button("Join game", () => Join(address.Text)),
            ui.Label("On this network", 15, new Color(0.65f, 0.63f, 0.6f)),
            found));
        Label note = ui.Label(message, 18, new Color(1, 0.6f, 0.45f));
        note.CustomMinimumSize = new Vector2(0, 26);
        VBoxContainer left = ui.Column(ui.Panel(ui.Named("Name", name)), host, join, ui.Button("Quit", () => GetTree().Quit()));
        left.CustomMinimumSize = new Vector2(360, 0);
        center.AddChild(ui.Column(
            ui.Label("COMBAT SIM", 46),
            note,
            ui.Row(left, loadout, ui.Column(new ControlsPanel(ui), new SettingsPanel(ui, settings)))));
        ListGames([]);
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

    private void ListGames(IReadOnlyList<FoundGame> games)
    {
        foreach (Node old in found.GetChildren())
        {
            old.QueueFree();
        }

        if (games.Count == 0)
        {
            found.AddChild(ui.Label("Nothing found yet", 15, new Color(0.5f, 0.5f, 0.5f)));
        }

        foreach (FoundGame game in games)
        {
            Button button = ui.Button($"{game.Name}  {game.Players}/{game.Capacity}  {game.Address}", () => Join(game.Address.ToString()));
            button.Disabled = !game.IsCompatible;
            button.AddThemeFontSizeOverride("font_size", 14);
            found.AddChild(button);
        }
    }

    private void Host()
    {
        Remember(address.Text);
        HostWanted?.Invoke((int)port.Value, (int)bots.Value);
    }

    private void Join(string goal)
    {
        Remember(goal);
        JoinWanted?.Invoke(goal);
    }

    private void Remember(string goal)
        => settings.Save(settings.Current with
        {
            Name = NetConfig.Clean(name.Text, NetConfig.MaxName),
            Port = (int)port.Value,
            Bots = (int)bots.Value,
            Address = goal,
            Loadout = loadout.Loadout
        });
}
