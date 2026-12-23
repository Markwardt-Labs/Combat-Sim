namespace Markwardt.CombatSim;

/// <summary>Changes the settings that take effect at once.</summary>
internal sealed partial class SettingsPanel : PanelContainer
{
    private readonly ISettingsStore settings;

    /// <summary>Builds the panel.</summary>
    /// <param name="ui">The look.</param>
    /// <param name="settings">The settings.</param>
    public SettingsPanel(UiKit ui, ISettingsStore settings)
    {
        this.settings = settings;
        HSlider sensitivity = Slider(0.2f, 3, settings.Current.Sensitivity, value => settings.Save(settings.Current with { Sensitivity = value }));
        HSlider volume = Slider(0, 1, settings.Current.Volume, value => settings.Save(settings.Current with { Volume = value }));
        CheckButton fullscreen = new() { Text = "Fullscreen", ButtonPressed = settings.Current.Fullscreen };
        fullscreen.Toggled += isOn => Change(settings.Current with { Fullscreen = isOn });
        AddChild(ui.Column(ui.Label("SETTINGS", 22, ui.Accent), ui.Named("Camera speed", sensitivity), ui.Named("Volume", volume), fullscreen));
    }

    /// <summary>Applies the settings to the engine.</summary>
    /// <param name="settings">The settings.</param>
    public static void Apply(GameSettingsData settings)
    {
        AudioServer.SetBusVolumeDb(0, Mathf.LinearToDb(MathF.Max(0.0001f, settings.Volume)));
        AudioServer.SetBusMute(0, settings.Volume <= 0.001f);
        DisplayServer.WindowMode wanted = settings.Fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed;

        if (settings.Fullscreen != (DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen))
        {
            DisplayServer.WindowSetMode(wanted);
        }
    }

    private void Change(GameSettingsData changed)
    {
        settings.Save(changed);
        Apply(changed);
    }

    private HSlider Slider(float low, float high, float value, Action<float> save)
    {
        HSlider slider = new() { MinValue = low, MaxValue = high, Step = 0.05, Value = value, CustomMinimumSize = new Vector2(180, 28) };
        slider.ValueChanged += next =>
        {
            save((float)next);
            Apply(settings.Current);
        };
        return slider;
    }
}
