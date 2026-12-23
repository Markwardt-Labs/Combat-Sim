namespace Markwardt.CombatSim;

/// <summary>The menu over a running game. The fight does not wait for it.</summary>
internal sealed partial class PauseMenu : CenterContainer
{
    /// <summary>Builds the menu.</summary>
    /// <param name="ui">The look.</param>
    /// <param name="content">The game content.</param>
    /// <param name="settings">The settings.</param>
    /// <param name="note">A line shown above it, such as how others can join.</param>
    public PauseMenu(UiKit ui, IGameContent content, ISettingsStore settings, string note)
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        LoadoutPanel loadout = new(ui, content, settings.Current.Loadout);
        loadout.Changed += chosen =>
        {
            settings.Save(settings.Current with { Loadout = chosen });
            LoadoutChosen?.Invoke(chosen);
        };
        VBoxContainer left = ui.Column(
            ui.Button("Resume", () => ResumeWanted?.Invoke()),
            ui.Button("Leave game", () => LeaveWanted?.Invoke()),
            new SettingsPanel(ui, settings));
        left.CustomMinimumSize = new Vector2(330, 0);
        AddChild(ui.Panel(ui.Column(
            ui.Label(note, 16, new Color(0.8f, 0.8f, 0.75f)),
            ui.Row(left, ui.Column(loadout, ui.Label("A new choice counts from your next life.", 15, new Color(0.7f, 0.68f, 0.6f))), new ControlsPanel(ui)))));
    }

    /// <summary>Asks to go back to the fight.</summary>
    public event Action? ResumeWanted;

    /// <summary>Asks to leave the game.</summary>
    public event Action? LeaveWanted;

    /// <summary>Tells what to fight with in the next life.</summary>
    public event Action<Loadout>? LoadoutChosen;
}
