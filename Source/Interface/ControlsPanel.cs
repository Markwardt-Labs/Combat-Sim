namespace Markwardt.CombatSim;

/// <summary>Lists the controls.</summary>
internal sealed partial class ControlsPanel : PanelContainer
{
    /// <summary>Builds the panel.</summary>
    /// <param name="ui">The look.</param>
    public ControlsPanel(UiKit ui)
    {
        GridContainer grid = new() { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 18);
        grid.AddThemeConstantOverride("v_separation", 2);

        foreach ((string keys, string use) in ((string, string)[])
        [
            ("WASD, mouse", "Move, look. Attacks go where you push"),
            ("Left click", "Light attack, chains into strings"),
            ("E", "Heavy, hold to charge. After lights: launcher or finisher"),
            ("Right click", "Block all in front. Just in time: parry"),
            ("Shift", "Dodge, also out of a struck guard. Hold: sprint"),
            ("Space", "Jump. Into a wall: wall run, again: wall jump"),
            ("F", "Grab, light to strike, F to throw. Breaks grabs too"),
            ("Air: click / E / R / F", "Air string / plunge / flying strike / drop"),
            ("R", "Special move of the weapon"),
            ("G", "Throwing blade"),
            ("1 2 3, 4 or X", "Skills, ultimate at full fury"),
            ("Q or wheel", "Switch weapons, also in the middle of a string"),
            ("T or middle click", "Lock on"),
            ("Tab, Enter, Esc", "Scores, chat, menu")
        ])
        {
            grid.AddChild(ui.Label(keys, 15, new Color(1, 0.85f, 0.6f)));
            grid.AddChild(ui.Label(use, 15, new Color(0.8f, 0.78f, 0.75f)));
        }

        AddChild(ui.Column(ui.Label("CONTROLS", 22, ui.Accent), grid));
    }
}
