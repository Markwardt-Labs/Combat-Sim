namespace Markwardt.CombatSim;

/// <summary>Changes the settings. All but the quality of the picture take effect at once.</summary>
internal sealed partial class SettingsPanel : MenuPage
{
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

    /// <summary>Builds the page.</summary>
    /// <param name="ui">The look.</param>
    /// <param name="settings">The settings.</param>
    public SettingsPanel(UiKit ui, ISettingsStore settings)
    {
        this.ui = ui;
        this.settings = settings;
        qualityNote = ui.Paragraph("", 15, ui.Faint);
        volumeValue = Value();
        sensitivityValue = Value();
        volume = Slider(0, 1, value => settings.Current with { Volume = value });
        sensitivity = Slider(0.2f, 3, value => settings.Current with { Sensitivity = value });

        foreach (GraphicsQuality level in Enum.GetValues<GraphicsQuality>())
        {
            quality.AddItem(level.ToString(), (int)level);
        }

        quality.GetPopup().TransparentBg = true;
        quality.ItemSelected += index => Change(settings.Current with { Quality = (GraphicsQuality)quality.GetItemId((int)index) });
        fullscreen.Toggled += isOn => Change(settings.Current with { Fullscreen = isOn });
        flickLock.Toggled += isOn => Change(settings.Current with { FlickLock = isOn });
        VBoxContainer rows = ui.Stack(0,
            ui.Heading("Picture", 18, ui.Lantern),
            ui.Gap(8),
            ui.Rule(ui.Line with { A = 0.34f }),
            Setting("Fullscreen", "Or play in a window.", fullscreen),
            Setting("Quality", "Counts from the next match on.", ui.Stack(6, quality, qualityNote)),
            ui.Gap(26),
            ui.Heading("Sound", 18, ui.Lantern),
            ui.Gap(8),
            ui.Rule(ui.Line with { A = 0.34f }),
            Setting("Volume", "Of everything that is heard.", ui.Bar(16, volume, volumeValue)),
            ui.Gap(26),
            ui.Heading("Camera", 18, ui.Lantern),
            ui.Gap(8),
            ui.Rule(ui.Line with { A = 0.34f }),
            Setting("Camera speed", "How far the mouse or stick turns the view.", ui.Bar(16, sensitivity, sensitivityValue)),
            Setting("Lock switching", "A quick flick aside moves a lock on to the next enemy.", flickLock));
        PanelContainer panel = ui.Panel(rows);
        panel.CustomMinimumSize = new Vector2(820, 0);
        panel.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        panel.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        AddChild(panel);
        Open();
    }

    private readonly UiKit ui;
    private readonly ISettingsStore settings;
    private readonly CheckButton fullscreen = new() { Text = "Fill the screen" };
    private readonly CheckButton flickLock = new() { Text = "Flick the mouse or stick" };
    private readonly OptionButton quality = new() { CustomMinimumSize = new Vector2(240, 44) };
    private readonly Label qualityNote;
    private readonly HSlider volume;
    private readonly HSlider sensitivity;
    private readonly Label volumeValue;
    private readonly Label sensitivityValue;
    private bool isRefreshing;

    /// <inheritdoc />
    public override string Heading => "Settings";

    /// <inheritdoc />
    public override string About => "Kept between sessions.";

    /// <inheritdoc />
    public override Control Entry => fullscreen;

    /// <inheritdoc />
    public override void Open()
    {
        isRefreshing = true;
        GameSettingsData current = settings.Current;
        fullscreen.SetPressedNoSignal(current.Fullscreen);
        flickLock.SetPressedNoSignal(current.FlickLock);
        quality.Select(quality.GetItemIndex((int)current.Quality));
        volume.Value = current.Volume;
        sensitivity.Value = current.Sensitivity;
        isRefreshing = false;
        Describe(current);
    }

    private void Change(GameSettingsData changed)
    {
        if (isRefreshing)
        {
            return;
        }

        settings.Save(changed);
        Apply(changed);
        Describe(changed);
    }

    private void Describe(GameSettingsData current)
    {
        volumeValue.Text = $"{current.Volume * 100:0}%";
        sensitivityValue.Text = $"{current.Sensitivity:0.00}";
        qualityNote.Text = current.Quality switch
        {
            GraphicsQuality.Low => "For weak graphics cards: no fog volumes, no ambient occlusion, short shadows.",
            GraphicsQuality.Medium => "Fog volumes, ambient occlusion and long shadows.",
            GraphicsQuality.High => "Adds bounced light, reflections on wet ground and a soft far distance.",
            _ => "Adds bounced light in screen space and the densest ground cover."
        };
    }

    private Control Setting(string name, string note, Control control)
    {
        VBoxContainer words = ui.Stack(0, ui.Label(name, 18), ui.Label(note, 14, ui.Faint));
        words.CustomMinimumSize = new Vector2(330, 0);
        words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        control.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        control.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        return ui.Pad(ui.Bar(24, words, control), 2, 12);
    }

    private Label Value()
    {
        Label value = ui.Label("", 17, ui.Dim);
        value.CustomMinimumSize = new Vector2(52, 0);
        value.HorizontalAlignment = HorizontalAlignment.Right;
        return value;
    }

    // A value takes effect while the slider is dragged, but is only written down when it is let go.
    private HSlider Slider(float low, float high, Func<float, GameSettingsData> change)
    {
        HSlider slider = new() { MinValue = low, MaxValue = high, Step = 0.05, CustomMinimumSize = new Vector2(260, 30), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        bool isDragged = false;
        slider.DragStarted += () => isDragged = true;
        slider.DragEnded += _ =>
        {
            isDragged = false;
            Change(change((float)slider.Value));
        };
        slider.ValueChanged += next =>
        {
            if (isRefreshing)
            {
                return;
            }

            if (isDragged)
            {
                GameSettingsData shown = change((float)next);
                Apply(shown);
                Describe(shown);
            }
            else
            {
                Change(change((float)next));
            }
        };
        return slider;
    }
}
