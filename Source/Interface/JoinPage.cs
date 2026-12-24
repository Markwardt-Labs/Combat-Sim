namespace Markwardt.CombatSim;

/// <summary>The page for joining a game: the games found on the local network, and a field for the address of any other host.</summary>
internal sealed partial class JoinPage : MenuPage
{
    /// <summary>Builds the page.</summary>
    /// <param name="ui">The look.</param>
    /// <param name="settings">The settings.</param>
    /// <param name="canSearch">Whether the local network can be searched at all.</param>
    public JoinPage(UiKit ui, ISettingsStore settings, bool canSearch)
    {
        this.ui = ui;
        this.settings = settings;
        name = new NameField(settings);
        searching = ui.Label("", 15, ui.Faint);
        searching.Visible = canSearch;
        empty = ui.Paragraph(
            canSearch
                ? $"No game has answered yet. Games on port {NetConfig.DefaultPort} show up here by themselves."
                : "The local network cannot be searched from this machine. Enter the address of a host instead.",
            17,
            ui.Faint);
        empty.HorizontalAlignment = HorizontalAlignment.Center;
        empty.SizeFlagsVertical = SizeFlags.ExpandFill;
        empty.VerticalAlignment = VerticalAlignment.Center;
        found.AddThemeConstantOverride("separation", 8);
        found.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(ui.Pad(found, 4, 4));
        PanelContainer list = ui.Panel(ui.Stack(12,
            ui.Row(ui.Heading("On this network", 20, ui.Lantern), ui.Gap(), searching),
            ui.Rule(ui.Line with { A = 0.34f }),
            empty,
            scroll));
        list.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        list.SizeFlagsVertical = SizeFlags.ExpandFill;
        address.TextSubmitted += _ => Join(address.Text);
        join = ui.Primary("Join game", () => Join(address.Text));
        PanelContainer form = ui.Panel(ui.Stack(22,
            ui.Field("Your name", name),
            ui.Field("Address of the host", address, $"Such as 192.168.1.20 or example.org:{NetConfig.DefaultPort}."),
            ui.Gap(4),
            join,
            ui.Paragraph("Host and players need the same version of the game.", 15, ui.Faint)));
        form.CustomMinimumSize = new Vector2(480, 0);
        form.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        HBoxContainer columns = ui.Bar(28, list, form);
        AddChild(columns);
        List([]);
        Open();
    }

    private readonly UiKit ui;
    private readonly ISettingsStore settings;
    private readonly NameField name;
    private readonly LineEdit address = new() { PlaceholderText = "address or address:port" };
    private readonly VBoxContainer found = new();
    private readonly ScrollContainer scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill };
    private readonly Label searching;
    private readonly Label empty;
    private readonly Button join;
    private double time;

    /// <summary>Asks to join the game at an address.</summary>
    public event Action<string>? JoinWanted;

    /// <inheritdoc />
    public override string Heading => "Join a game";

    /// <inheritdoc />
    public override string About => "Pick a game on your network, or enter the address of a host.";

    /// <inheritdoc />
    public override Control Entry => found.GetChildren().OfType<Button>().FirstOrDefault(button => !button.Disabled) ?? (Control)address;

    /// <inheritdoc />
    public override void Open()
        => address.Text = settings.Current.Address;

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        time += delta;
        searching.Text = $"Searching{new string('.', 1 + ((int)(time * 2) % 3))}";
    }

    /// <summary>Shows the games that were found.</summary>
    /// <param name="games">The games.</param>
    public void List(IReadOnlyList<FoundGame> games)
    {
        string chosen = found.GetChildren().OfType<Button>().FirstOrDefault(button => button.HasFocus())?.Name.ToString() ?? "";
        bool isKept = chosen.Length == 0;

        foreach (Node old in found.GetChildren())
        {
            found.RemoveChild(old);
            old.QueueFree();
        }

        empty.Visible = games.Count == 0;
        scroll.Visible = games.Count > 0;

        foreach (FoundGame game in games)
        {
            Button row = Row(game);
            found.AddChild(row);

            if (!isKept && row.Name.ToString() == chosen)
            {
                row.GrabFocus();
                isKept = true;
            }
        }

        // A game that vanished while it was chosen must not take the keyboard along.
        if (!isKept && IsVisibleInTree())
        {
            address.GrabFocus();
        }
    }

    private Button Row(FoundGame game)
    {
        Label title = ui.Label(game.Name, 20, game.IsCompatible ? ui.Ink : ui.Faint);
        title.AddThemeFontOverride("font", ui.Strong);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        title.ClipText = true;
        Label state = ui.Label(game.IsCompatible ? $"{game.Players} / {game.Capacity} fighters" : "Another version", 16, game.IsCompatible ? ui.Dim : ui.AccentBright);
        state.CustomMinimumSize = new Vector2(150, 0);
        Label place = ui.Label(game.Address.ToString(), 15, ui.Faint);
        place.CustomMinimumSize = new Vector2(190, 0);
        place.HorizontalAlignment = HorizontalAlignment.Right;
        Button row = ui.Card(62, new GlyphIcon(ui, 30) { Glyph = UiGlyph.Gate, Tint = game.IsCompatible ? ui.Lantern : ui.Faint }, title, state, place);
        row.Disabled = !game.IsCompatible;
        row.Name = game.Address.ToString().Replace('.', '_').Replace(':', '_');
        row.Pressed += () => Join(game.Address.ToString());
        return row;
    }

    private void Join(string goal)
    {
        if (goal.Trim().Length == 0)
        {
            address.GrabFocus();
            return;
        }

        name.Keep();
        settings.Save(settings.Current with { Address = goal.Trim() });
        JoinWanted?.Invoke(goal.Trim());
    }
}
