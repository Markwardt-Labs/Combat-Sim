namespace Markwardt.CombatSim;

/// <summary>Lets the player choose a class and two weapons, and tells what they do.</summary>
internal sealed partial class LoadoutPanel : PanelContainer
{
    private readonly UiKit ui;
    private readonly IGameContent content;
    private readonly List<Button> classes = [];
    private readonly OptionButton primary = new();
    private readonly OptionButton secondary = new();
    private readonly Label about;
    private readonly Label moves;
    private readonly Label arms;

    /// <summary>Builds the panel.</summary>
    /// <param name="ui">The look.</param>
    /// <param name="content">The game content.</param>
    /// <param name="loadout">What is chosen at first.</param>
    public LoadoutPanel(UiKit ui, IGameContent content, Loadout loadout)
    {
        this.ui = ui;
        this.content = content;
        Loadout = loadout;
        about = Paragraph();
        moves = Paragraph();
        arms = Paragraph();
        CustomMinimumSize = new Vector2(560, 0);
        AddChild(Build());
        Refresh();
    }

    /// <summary>Tells that something else was chosen.</summary>
    public event Action<Loadout>? Changed;

    /// <summary>What is chosen.</summary>
    public Loadout Loadout { get; private set; }

    private Control Build()
    {
        GridContainer grid = new() { Columns = 3 };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 8);

        foreach (ClassDefinition kind in content.Classes)
        {
            Button button = ui.Button(kind.Name, () => Choose(new Loadout(kind.Kind, kind.Weapons[0], kind.Weapons[1])));
            button.ToggleMode = true;
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            classes.Add(button);
            grid.AddChild(button);
        }

        foreach (OptionButton list in (OptionButton[])[primary, secondary])
        {
            foreach (WeaponDefinition weapon in content.Weapons)
            {
                list.AddItem(weapon.Name, (int)weapon.Kind);
            }
        }

        primary.ItemSelected += index => Choose(Loadout with { Primary = (WeaponKind)index });
        secondary.ItemSelected += index => Choose(Loadout with { Secondary = (WeaponKind)index });
        return ui.Column(ui.Label("FIGHTER", 22, ui.Accent), grid, about, moves, ui.Named("First weapon", primary), ui.Named("Second", secondary), arms);
    }

    private void Choose(Loadout loadout)
    {
        bool isNew = loadout != Loadout;
        Loadout = loadout;
        Refresh();

        if (isNew)
        {
            Changed?.Invoke(loadout);
        }
    }

    private void Refresh()
    {
        ClassDefinition kind = content.Classes[(int)Loadout.Class];

        for (int index = 0; index < classes.Count; index++)
        {
            classes[index].SetPressedNoSignal(index == (int)Loadout.Class);
        }

        primary.Select((int)Loadout.Primary);
        secondary.Select((int)Loadout.Secondary);
        about.Text = $"{kind.Description}\nHealth {kind.Health:0}   Stamina {kind.Stamina:0}   Mana {kind.Mana:0}";
        moves.Text = $"[1] {kind.Skills[0].Name}   [2] {kind.Skills[1].Name}   [3] {kind.Skills[2].Name}   [4] {kind.Ultimate.Name}";
        arms.Text = $"{content.Weapons[(int)Loadout.Primary].Description}\n{content.Weapons[(int)Loadout.Secondary].Description}";
    }

    private Label Paragraph()
    {
        Label label = ui.Label("", 15, new Color(0.78f, 0.76f, 0.73f));
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.CustomMinimumSize = new Vector2(520, 44);
        return label;
    }
}
