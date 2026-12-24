namespace Markwardt.CombatSim;

/// <summary>The parts of the interface that work something out, rather than draw it, get it right.</summary>
/// <param name="testScene">The scene of the test run.</param>
internal sealed class InterfaceTests(Node testScene) : TestClass(testScene)
{
    private readonly GameContent content = new();

    /// <summary>What a gauge lost stays in sight for a moment and then drains, and what it gains shows at once.</summary>
    [Test]
    public void ALossTrailsBehind()
    {
        GaugeTrail trail = new();
        trail.Follow(1, 0.1f).ShouldBe(1);
        trail.Follow(0.4f, 0.1f).ShouldBe(1);
        trail.Follow(0.4f, 1).ShouldBe(1);
        trail.Follow(0.4f, 0.2f).ShouldBe(0.89f, 0.001f);
        trail.Follow(0.4f, 5).ShouldBe(0.4f);
        trail.Follow(0.7f, 0.1f).ShouldBe(0.7f);
    }

    /// <summary>A loss that follows another makes the trail wait again, so that a string of hits shows as one piece.</summary>
    [Test]
    public void AnotherLossHoldsTheTrail()
    {
        GaugeTrail trail = new();
        trail.Follow(1, 0.1f);
        trail.Follow(0.8f, 1);
        trail.Follow(0.8f, 0.2f).ShouldBe(0.89f, 0.001f);
        trail.Follow(0.5f, 0.1f).ShouldBe(0.89f, 0.001f);
        trail.Follow(0.5f, 0.3f).ShouldBe(0.89f, 0.001f);
    }

    /// <summary>Keys, buttons and sticks get the names the controls are listed with.</summary>
    [Test]
    public void ControlsAreNamed()
    {
        BindingNames names = new();
        names.Name(new InputEventKey { PhysicalKeycode = Key.Escape }).ShouldBe("Esc");
        names.Name(new InputEventKey { Keycode = Key.Q }).ShouldBe("Q");
        names.Name(new InputEventMouseButton { ButtonIndex = MouseButton.Right }).ShouldBe("Right click");
        names.Name(new InputEventJoypadButton { ButtonIndex = JoyButton.RightShoulder }).ShouldBe("RB");
        names.Name(new InputEventJoypadMotion { Axis = JoyAxis.TriggerLeft }).ShouldBe("LT");
        names.Name(new InputEventMouseMotion()).ShouldBe("");
    }

    /// <summary>An action is named after what it is on, apart for the keyboard and the gamepad, and briefly for the picture of a key.</summary>
    [Test]
    public void ActionsAreNamedAfterTheirControls()
    {
        StringName action = "interface_tests_action";
        InputMap.AddAction(action);
        InputMap.ActionAddEvent(action, new InputEventMouseButton { ButtonIndex = MouseButton.Left });
        InputMap.ActionAddEvent(action, new InputEventKey { PhysicalKeycode = Key.F });
        InputMap.ActionAddEvent(action, new InputEventJoypadButton { ButtonIndex = JoyButton.DpadUp });

        try
        {
            BindingNames names = new();
            names.Keys(action).ShouldBe(["Left click", "F"]);
            names.Pads(action).ShouldBe(["D-pad up"]);
            names.Short(action, false).ShouldBe("LMB");
            names.Short(action, true).ShouldBe("\u2191");
            names.Short("interface_tests_nothing", false).ShouldBe("");
        }
        finally
        {
            InputMap.EraseAction(action);
        }
    }

    /// <summary>Every class, weapon and effect has a sign of its own, and every move and effect its words, so that a new one cannot go without.</summary>
    [Test]
    public void ContentHasSignsAndWords()
    {
        GlyphBook glyphs = new();
        Lore lore = new();
        Enum.GetValues<ClassKind>().ShouldAllBe(kind => glyphs.Of(kind) != UiGlyph.Diamond);
        Enum.GetValues<WeaponKind>().ShouldAllBe(kind => glyphs.Of(kind) != UiGlyph.Diamond);

        foreach (StatusKind status in Enum.GetValues<StatusKind>().Where(status => status != StatusKind.None))
        {
            glyphs.Of(status).ShouldNotBe(UiGlyph.Diamond, status.ToString());
            lore.About(status).ShouldNotBeEmpty(status.ToString());
        }

        content.Moves.ShouldAllBe(move => lore.Kind(move).Length > 0);
    }

    /// <summary>Every hint fits the one line the loading screen gives it.</summary>
    [Test]
    public void HintsAreShort()
        => new Lore().Tips.ShouldAllBe(tip => tip.Length > 0 && tip.Length <= 110);

    /// <summary>The keys at the foot of a menu are named after the gamepad once the player takes it, and after the keyboard again with the next key.</summary>
    [Test]
    public void KeyHintsFollowWhatIsInHand()
    {
        HintBar hints = new UiKit().Hints(("Enter", "A", "Choose"), ("Esc", "B", "Back"));

        try
        {
            Words(hints).ShouldBe(["Enter", "Choose", "Esc", "Back"]);
            hints._Input(new InputEventJoypadButton { ButtonIndex = JoyButton.A, Pressed = true });
            Words(hints).ShouldBe(["A", "Choose", "B", "Back"]);
            hints._Input(new InputEventJoypadMotion { Axis = JoyAxis.LeftX, AxisValue = 0.1f });
            hints._Input(new InputEventMouseMotion());
            Words(hints).ShouldBe(["A", "Choose", "B", "Back"]);
            hints._Input(new InputEventKey { PhysicalKeycode = Key.Down, Pressed = true });
            Words(hints).ShouldBe(["Enter", "Choose", "Esc", "Back"]);
        }
        finally
        {
            hints.Free();
        }
    }

    private string[] Words(HintBar hints)
        => [.. hints.GetChildren().OfType<Label>().Select(label => label.Text)];
}
