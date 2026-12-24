namespace Markwardt.CombatSim;

/// <summary>The root of the game: moves between the menu and a game, and owns the server while hosting.</summary>
internal sealed partial class Main : Node
{
    private readonly UiKit ui = new();
    private ServerRunner? server;
    private MainMenu? menu;

    /// <summary>The game content.</summary>
    [Inject]
    public required IGameContent Content { get; init; }

    /// <summary>The settings.</summary>
    [Inject]
    public required ISettingsStore Settings { get; init; }

    /// <summary>The sounds.</summary>
    [Inject]
    public required ISoundBank Sounds { get; init; }

    /// <summary>Where models, materials and textures come from.</summary>
    [Inject]
    public required IAssetLibrary Assets { get; init; }

    /// <summary>The animations.</summary>
    [Inject]
    public required IClipLibrary Clips { get; init; }

    /// <summary>The game being played, or null.</summary>
    public GameScreen? Screen { get; private set; }

    /// <inheritdoc />
    public override void _Ready()
    {
        // A test launch starts the main scene as well, but without the services it needs.
        if (Content is null)
        {
            return;
        }

        LaunchOptions options = new(OS.GetCmdlineUserArgs());

        if (options.IsServer)
        {
            Serve(options);
            return;
        }

        new InputBindings().Register();
        SettingsPanel.Apply(Settings.Current);
        ShowMenu("");

        if (options.Auto is not null)
        {
            AddChild(new AutoPilot(this, options, Content));
        }
        else if (options.IsHost)
        {
            Host(options.Port ?? Settings.Current.Port, options.Bots ?? Settings.Current.Bots, options.Seed, options.Name);
        }
        else if (options.Join is { } address)
        {
            Join(address, options.Name);
        }
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (server?.Failure is { } failure)
        {
            GD.PushError(failure.ToString());
            Leave("The game stopped because of an error.");
        }
    }

    /// <inheritdoc />
    public override void _ExitTree()
        => server?.Dispose();

    /// <summary>Hosts a game and joins it.</summary>
    /// <param name="port">The port.</param>
    /// <param name="bots">The number of bots.</param>
    /// <param name="seed">The seed of the map, or null for a random one.</param>
    /// <param name="name">The player's name, or null for the one in the settings.</param>
    public void Host(int port, int bots, int? seed = null, string? name = null)
    {
        try
        {
            server = Open(port, bots, seed, $"{name ?? Settings.Current.Name}'s game");
        }
        catch (SocketException)
        {
            Refuse($"Port {port} is taken. Choose another one.");
            return;
        }

        Play(new IPEndPoint(IPAddress.Loopback, server.Port), name, $"Others join at your address, port {server.Port} (UDP).");
    }

    /// <summary>Joins a game.</summary>
    /// <param name="address">The host's name or address, optionally with a port.</param>
    /// <param name="name">The player's name, or null for the one in the settings.</param>
    public async void Join(string address, string? name = null)
    {
        IPEndPoint? host = await Resolve(address);

        if (Screen is not null || !IsInsideTree())
        {
            return;
        }

        if (host is null)
        {
            Refuse($"\"{address}\" is not a known address.");
            return;
        }

        Play(host, name, $"Playing at {host}.");
    }

    /// <summary>Leaves the game and shows the menu.</summary>
    /// <param name="reason">Why, or nothing.</param>
    public void Leave(string reason)
    {
        if (reason.Length > 0)
        {
            GD.Print($"Left the game: {reason}");
        }

        Screen?.QueueFree();
        Screen = null;
        server?.Dispose();
        server = null;
        ShowMenu(reason);
    }

    private void Serve(LaunchOptions options)
    {
        int port = options.Port ?? NetConfig.DefaultPort;

        try
        {
            server = Open(port, options.Bots ?? 0, options.Seed, options.Name ?? "Dedicated server");
            GD.Print($"Hosting on UDP port {server.Port}.");
        }
        catch (SocketException exception)
        {
            GD.PrintErr($"Cannot host on port {port}: {exception.Message}");
            GetTree().Quit(1);
        }
    }

    private ServerRunner Open(int port, int bots, int? seed, string name)
    {
        UdpTransport transport = new(port);
        ServerOptions options = new() { Name = name, Bots = bots, Seed = (uint)(seed ?? Random.Shared.Next(1, 1000000)) };
        return new ServerRunner(new GameServer(transport, Content, options), transport);
    }

    private void Play(IPEndPoint host, string? name, string note)
    {
        PlayerInput input = new();
        GameClient client = new(new UdpTransport(), host, Content, input, name ?? Settings.Current.Name, Settings.Current.Loadout);
        menu?.QueueFree();
        menu = null;
        Screen = new GameScreen(client, input, Content, Settings, Sounds, Assets, Clips, note);
        Screen.Ended += Leave;
        AddChild(Screen);
    }

    private void ShowMenu(string message)
    {
        menu?.QueueFree();
        menu = new MainMenu(ui, Content, Settings, Assets, Clips, message);
        menu.HostWanted += (port, bots) => Host(port, bots);
        menu.JoinWanted += address => Join(address);
        AddChild(menu);
    }

    // A game that could not be started leaves the player on the page it was asked for.
    private void Refuse(string message)
    {
        if (menu is null)
        {
            ShowMenu(message);
        }
        else
        {
            menu.Notify(message, "That did not work");
        }
    }

    private async Task<IPEndPoint?> Resolve(string address)
    {
        string goal = address.Trim();

        if (goal.Length == 0)
        {
            return null;
        }

        int colon = goal.LastIndexOf(':');
        int port = Settings.Current.Port;

        if (colon >= 0 && !int.TryParse(goal[(colon + 1)..], out port))
        {
            return null;
        }

        try
        {
            IPAddress[] found = await Dns.GetHostAddressesAsync(colon >= 0 ? goal[..colon] : goal, AddressFamily.InterNetwork);
            return found.Length > 0 && port is > 0 and <= 65535 ? new IPEndPoint(found[0], port) : null;
        }
        catch (Exception exception) when (exception is SocketException or ArgumentException)
        {
            return null;
        }
    }
}
