namespace Markwardt.CombatSim;

/// <summary>
/// Where the fighter is chosen: the classes by where they come from, the chosen one standing in the middle, and what it is, can do
/// and carries on the right. Every choice is kept in the settings at once.
/// </summary>
internal sealed partial class LoadoutPanel : MenuPage
{
    /// <summary>Builds the page.</summary>
    /// <param name="ui">The look.</param>
    /// <param name="content">The game content.</param>
    /// <param name="settings">The settings.</param>
    /// <param name="art">What the bodies of fighters are built from.</param>
    /// <param name="about">A line about when a choice counts.</param>
    /// <param name="canRename">Whether the player's name can be changed here too.</param>
    public LoadoutPanel(UiKit ui, IGameContent content, ISettingsStore settings, FighterArt art, string about, bool canRename)
    {
        this.ui = ui;
        this.content = content;
        this.settings = settings;
        this.about = about;
        Loadout = settings.Current.Loadout;
        preview = new FighterPreview(ui, content, art) { SizeFlagsVertical = SizeFlags.ExpandFill };
        realmSign = new GlyphIcon(ui, 22, false) { Tint = ui.Lantern };
        primarySign = new GlyphIcon(ui, 46);
        secondarySign = new GlyphIcon(ui, 46);
        title = ui.Heading("", 36);
        realm = ui.Caption("", ui.Lantern);
        story = ui.Paragraph("", 17, ui.Ink with { A = 0.82f });
        traits = ui.Paragraph("", 16, ui.Lantern);
        primaryStory = ui.Paragraph("", 15, ui.Dim);
        secondaryStory = ui.Paragraph("", 15, ui.Dim);
        health = new StatLine(ui, "Health", ui.Blood);
        stamina = new StatLine(ui, "Stamina", ui.Moss);
        mana = new StatLine(ui, "Mana", ui.Tide);
        speed = new StatLine(ui, "Speed", ui.Ink with { A = 0.8f });
        AddChild(ui.Bar(28, BuildClasses(canRename), BuildStage(), BuildDetails()));
        Refresh();
    }

    private readonly UiKit ui;
    private readonly IGameContent content;
    private readonly ISettingsStore settings;
    private readonly Lore lore = new();
    private readonly string about;
    private readonly List<Button> cards = [];
    private readonly List<MoveTile> skills = [];
    private readonly OptionButton primary = new();
    private readonly OptionButton secondary = new();
    private readonly FighterPreview preview;
    private readonly GlyphIcon realmSign;
    private readonly GlyphIcon primarySign;
    private readonly GlyphIcon secondarySign;
    private readonly Label title;
    private readonly Label realm;
    private readonly Label story;
    private readonly Label traits;
    private readonly Label primaryStory;
    private readonly Label secondaryStory;
    private readonly StatLine health;
    private readonly StatLine stamina;
    private readonly StatLine mana;
    private readonly StatLine speed;
    private int slot;

    /// <summary>Tells that something else was chosen.</summary>
    public event Action<Loadout>? Changed;

    /// <summary>What is chosen.</summary>
    public Loadout Loadout { get; private set; }

    /// <inheritdoc />
    public override string Heading => "Fighter";

    /// <inheritdoc />
    public override string About => about;

    /// <inheritdoc />
    public override Control Entry => cards[Math.Clamp((int)Loadout.Class, 0, cards.Count - 1)];

    /// <inheritdoc />
    public override void Open()
    {
        Loadout = settings.Current.Loadout;
        slot = 0;
        Refresh();
    }

    private Control BuildClasses(bool canRename)
    {
        VBoxContainer west = ui.Stack(8, Origin("West", UiGlyph.Tower));
        VBoxContainer east = ui.Stack(8, Origin("East", UiGlyph.Gate));

        foreach (ClassDefinition kind in content.Classes)
        {
            Label name = ui.Heading(kind.Name, 19);
            Label role = ui.Label(kind.Description.Split(". ")[0].TrimEnd('.'), 14, ui.Faint);
            role.ClipText = true;
            role.CustomMinimumSize = new Vector2(216, 0);
            Button card = ui.Card(60, new GlyphIcon(ui, 38) { Glyph = ui.Glyphs.Of(kind.Kind) }, ui.Stack(-3, name, role));
            card.ToggleMode = true;
            card.Pressed += () => Choose(new Loadout(kind.Kind, kind.Weapons[0], kind.Weapons[1]), 0);
            cards.Add(card);
            (lore.IsEastern(kind.Kind) ? east : west).AddChild(card);
        }

        VBoxContainer column = ui.Stack(18);

        if (canRename)
        {
            column.AddChild(ui.Field("Your name", new NameField(settings)));
        }

        column.AddChild(west);
        column.AddChild(east);
        column.CustomMinimumSize = new Vector2(300, 0);
        return column;
    }

    private Control BuildStage()
    {
        HBoxContainer row = ui.Bar(4);

        foreach ((string key, int index) in ((string, int)[])[("1", 0), ("2", 1), ("3", 2), ("4", 3)])
        {
            MoveTile tile = new(ui, lore, key, index == 3);
            skills.Add(tile);
            row.AddChild(tile);
        }

        VBoxContainer column = ui.Stack(6, preview, ui.Rule(ui.Line with { A = 0.2f }), row);
        column.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        return column;
    }

    private Control BuildDetails()
    {
        foreach (OptionButton list in (OptionButton[])[primary, secondary])
        {
            foreach (WeaponDefinition weapon in content.Weapons)
            {
                list.AddItem(weapon.Name.ToUpperInvariant(), (int)weapon.Kind);
            }

            list.Alignment = HorizontalAlignment.Left;
            list.CustomMinimumSize = new Vector2(0, 44);
            list.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            list.GetPopup().TransparentBg = true;
        }

        primary.ItemSelected += index => Choose(Loadout with { Primary = (WeaponKind)primary.GetItemId((int)index) }, 0);
        secondary.ItemSelected += index => Choose(Loadout with { Secondary = (WeaponKind)secondary.GetItemId((int)index) }, 1);
        primary.FocusEntered += () => Hold(0);
        secondary.FocusEntered += () => Hold(1);
        VBoxContainer column = ui.Stack(8,
            title,
            ui.Bar(8, realmSign, realm),
            ui.Gap(2),
            story,
            ui.Gap(4),
            health,
            stamina,
            mana,
            speed,
            traits,
            ui.Gap(2),
            ui.Rule(ui.Line with { A = 0.3f }),
            ui.Gap(2),
            Slot("First weapon", primarySign, primary, primaryStory),
            ui.Gap(2),
            Slot("Second weapon", secondarySign, secondary, secondaryStory));
        PanelContainer panel = ui.Panel(column);
        panel.CustomMinimumSize = new Vector2(452, 0);
        panel.AddThemeStyleboxOverride("panel", ui.Box(ui.Glass, ui.Line, 24, 18));
        return panel;
    }

    private Control Origin(string name, UiGlyph sign)
        => ui.Bar(8, new GlyphIcon(ui, 20, false) { Glyph = sign, Tint = ui.Lantern }, ui.Caption(name, ui.Lantern));

    private Control Slot(string name, GlyphIcon sign, OptionButton list, Label words)
    {
        sign.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        VBoxContainer side = ui.Stack(5, ui.Caption(name), list, words);
        side.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        return ui.Bar(12, ui.Stack(0, ui.Gap(22), sign), side);
    }

    private void Hold(int hand)
    {
        slot = hand;
        preview.Dress(Loadout, slot);
    }

    private void Choose(Loadout loadout, int hand)
    {
        bool isNew = loadout != Loadout;
        Loadout = loadout;
        slot = hand;
        Refresh();

        if (isNew)
        {
            settings.Save(settings.Current with { Loadout = loadout });
            Changed?.Invoke(loadout);
        }
    }

    private void Refresh()
    {
        ClassDefinition kind = content.Classes[Math.Clamp((int)Loadout.Class, 0, content.Classes.Count - 1)];
        WeaponDefinition first = content.Weapons[Math.Clamp((int)Loadout.Primary, 0, content.Weapons.Count - 1)];
        WeaponDefinition second = content.Weapons[Math.Clamp((int)Loadout.Secondary, 0, content.Weapons.Count - 1)];

        for (int index = 0; index < cards.Count; index++)
        {
            cards[index].SetPressedNoSignal(index == (int)Loadout.Class);
        }

        primary.Select(primary.GetItemIndex((int)first.Kind));
        secondary.Select(secondary.GetItemIndex((int)second.Kind));
        title.Text = kind.Name.ToUpperInvariant();
        realm.Text = lore.Realm(kind.Kind).ToUpperInvariant();
        realmSign.Glyph = lore.IsEastern(kind.Kind) ? UiGlyph.Gate : UiGlyph.Tower;
        story.Text = kind.Description;
        IReadOnlyList<string> special = lore.Traits(kind);
        traits.Text = string.Join("\n", special);
        traits.Visible = special.Count > 0;
        float least = content.Classes.Min(other => other.Speed);
        float most = content.Classes.Max(other => other.Speed);
        health.Measure(kind.Health, 0, content.Classes.Max(other => other.Health));
        stamina.Measure(kind.Stamina, 0, content.Classes.Max(other => other.Stamina));
        mana.Measure(kind.Mana, 0, content.Classes.Max(other => other.Mana));
        speed.Measure(kind.Speed, least - ((most - least) * 0.5f), most, "0.0");
        primarySign.Glyph = ui.Glyphs.Of(first.Kind);
        secondarySign.Glyph = ui.Glyphs.Of(second.Kind);
        primaryStory.Text = first.Description;
        secondaryStory.Text = second.Description;

        for (int index = 0; index < skills.Count; index++)
        {
            skills[index].Move = index < kind.Skills.Count ? kind.Skills[index] : kind.Ultimate;
        }

        preview.Dress(Loadout, slot);
    }
}
