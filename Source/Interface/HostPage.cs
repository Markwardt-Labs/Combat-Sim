namespace Markwardt.CombatSim;

/// <summary>The page for hosting a game: the name to play under, the port and how many bots fight along.</summary>
internal sealed partial class HostPage : MenuPage
{
    /// <summary>Builds the page.</summary>
    /// <param name="ui">The look.</param>
    /// <param name="settings">The settings.</param>
    public HostPage(UiKit ui, ISettingsStore settings)
    {
        this.settings = settings;
        name = new NameField(settings);
        botsValue = ui.Label("", 19);
        botsValue.CustomMinimumSize = new Vector2(34, 0);
        botsValue.HorizontalAlignment = HorizontalAlignment.Right;
        bots.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        bots.ValueChanged += value => botsValue.Text = $"{value:0}";
        port.TextChanged += KeepDigits;
        port.FocusExited += () => port.Text = Port().ToString();
        host = ui.Primary("Host game", Host);
        PanelContainer form = ui.Panel(ui.Stack(22,
            ui.Field("Your name", name),
            ui.Field("Port", port, $"UDP, from 1024 to 65535. Games on {NetConfig.DefaultPort} are found by themselves."),
            ui.Field("Bots", ui.Bar(16, bots, botsValue), "They fill the valley, and make room when players join."),
            ui.Gap(4),
            host));
        form.CustomMinimumSize = new Vector2(540, 0);
        form.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        VBoxContainer guide = ui.Stack(14,
            ui.Heading("How others join", 20, ui.Lantern),
            ui.Rule(ui.Line with { A = 0.34f }),
            Step(ui, "On your network", $"The game shows up in their list under Join when it uses port {NetConfig.DefaultPort}."),
            Step(ui, "From anywhere else", "They enter your address, with :port behind it if it is not the usual one. Forward the UDP port on your router to this machine."),
            Step(ui, "Same version", "Host and players need the same version of the game."),
            Step(ui, "When you leave", "The game ends for everyone."));
        PanelContainer side = ui.Panel(guide);
        side.CustomMinimumSize = new Vector2(520, 0);
        side.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        AddChild(ui.Bar(28, form, side));
        Open();
    }

    private readonly ISettingsStore settings;
    private readonly NameField name;
    private readonly LineEdit port = new() { MaxLength = 5, PlaceholderText = NetConfig.DefaultPort.ToString() };
    private readonly HSlider bots = new() { MinValue = 0, MaxValue = World.MaxFighters - 1, Step = 1, TickCount = World.MaxFighters, TicksOnBorders = true, CustomMinimumSize = new Vector2(0, 30) };
    private readonly Label botsValue;
    private readonly Button host;

    /// <summary>Asks to host a game on a port with a number of bots.</summary>
    public event Action<int, int>? HostWanted;

    /// <inheritdoc />
    public override string Heading => "Host a game";

    /// <inheritdoc />
    public override string About => "Open the valley to others and fight among them.";

    /// <inheritdoc />
    public override Control Entry => host;

    /// <inheritdoc />
    public override void Open()
    {
        port.Text = settings.Current.Port.ToString();
        bots.Value = Math.Clamp(settings.Current.Bots, 0, World.MaxFighters - 1);
        botsValue.Text = $"{bots.Value:0}";
    }

    private Control Step(UiKit ui, string title, string text)
        => ui.Stack(2, ui.Label(title, 18), ui.Paragraph(text, 16, ui.Dim));

    private int Port()
        => int.TryParse(port.Text, out int number) ? Math.Clamp(number, 1024, 65535) : NetConfig.DefaultPort;

    private void KeepDigits(string text)
    {
        string digits = string.Concat(text.Where(char.IsAsciiDigit));

        if (digits != text)
        {
            int caret = port.CaretColumn;
            port.Text = digits;
            port.CaretColumn = Math.Min(caret, digits.Length);
        }
    }

    private void Host()
    {
        name.Keep();
        settings.Save(settings.Current with { Port = Port(), Bots = (int)bots.Value });
        HostWanted?.Invoke(Port(), (int)bots.Value);
    }
}
