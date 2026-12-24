namespace Markwardt.CombatSim;

/// <summary>The look of the whole interface: its colors, fonts and theme, and shortcuts for building screens out of them.</summary>
internal sealed class UiKit
{
    /// <summary>Loads the fonts and builds the theme.</summary>
    public UiKit()
    {
        FontFile serif = GD.Load<FontFile>($"{fontRoot}Cinzel.ttf");
        FontFile bold = GD.Load<FontFile>($"{fontRoot}AlegreyaSans-Bold.ttf");
        Display = Vary(serif, 600, 1);
        Title = Vary(serif, 700, 4);
        Body = Level(GD.Load<FontFile>($"{fontRoot}AlegreyaSans-Medium.ttf"), 0);
        Strong = Level(bold, 0);
        Caps = Level(bold, 1);
        Paint = new UiPainter(Night, Line);
        Theme = BuildTheme();

        // How wide a thin line is drawn depends on the size of the window, so everything is drawn anew when that changes.
        if (Engine.GetMainLoop() is SceneTree tree)
        {
            tree.Root.SizeChanged += Theme.EmitChanged;
        }
    }

    private readonly string fontRoot = "res://Assets/Interface/Fonts/";
    private readonly UiIcons icons = new();

    /// <summary>The vermilion of what is chosen or dangerous.</summary>
    public Color Accent { get; } = new(0.8f, 0.25f, 0.16f);

    /// <summary>A lighter vermilion for small marks.</summary>
    public Color AccentBright { get; } = new(0.94f, 0.37f, 0.23f);

    /// <summary>The warm light of a lantern, for what has the focus and what is ready.</summary>
    public Color Lantern { get; } = new(0.96f, 0.76f, 0.44f);

    /// <summary>The warm white of text.</summary>
    public Color Ink { get; } = new(0.93f, 0.9f, 0.83f);

    /// <summary>The color of text that matters less.</summary>
    public Color Dim { get; } = new(0.7f, 0.69f, 0.64f);

    /// <summary>The color of text that barely matters.</summary>
    public Color Faint { get; } = new(0.47f, 0.49f, 0.48f);

    /// <summary>The color of thin lines.</summary>
    public Color Line { get; } = new(0.82f, 0.84f, 0.8f, 0.2f);

    /// <summary>The darkest color, of a wet night.</summary>
    public Color Night { get; } = new(0.02f, 0.03f, 0.035f);

    /// <summary>The dark, see-through color of panels.</summary>
    public Color Glass { get; } = new(0.03f, 0.045f, 0.052f, 0.84f);

    /// <summary>The color of health.</summary>
    public Color Blood { get; } = new(0.76f, 0.17f, 0.13f);

    /// <summary>The color of stamina.</summary>
    public Color Moss { get; } = new(0.6f, 0.73f, 0.42f);

    /// <summary>The color of mana.</summary>
    public Color Tide { get; } = new(0.33f, 0.6f, 0.82f);

    /// <summary>The color of fury.</summary>
    public Color Ember { get; } = new(0.95f, 0.6f, 0.2f);

    /// <summary>The serif capitals of headings.</summary>
    public Font Display { get; }

    /// <summary>The heavier, wider serif capitals of the game's title.</summary>
    public Font Title { get; }

    /// <summary>The font of running text.</summary>
    public Font Body { get; }

    /// <summary>The font of text that stands out.</summary>
    public Font Strong { get; }

    /// <summary>The spaced font of buttons and small labels.</summary>
    public Font Caps { get; }

    /// <summary>The signs drawn in place of pictures.</summary>
    public GlyphBook Glyphs { get; } = new();

    /// <summary>What draws the parts the interface paints by itself.</summary>
    public UiPainter Paint { get; }

    /// <summary>The theme every screen uses.</summary>
    public Theme Theme { get; }

    /// <summary>Makes a line of text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="size">The size.</param>
    /// <param name="color">The color, or null for the usual one.</param>
    /// <returns>The label.</returns>
    public Label Label(string text, int size = 18, Color? color = null)
    {
        Label label = new() { Text = text };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color ?? Ink);
        return label;
    }

    /// <summary>Makes a heading in serif capitals.</summary>
    /// <param name="text">The text.</param>
    /// <param name="size">The size.</param>
    /// <param name="color">The color, or null for the usual one.</param>
    /// <returns>The label.</returns>
    public Label Heading(string text, int size = 24, Color? color = null)
    {
        Label label = Label(text.ToUpperInvariant(), size, color);
        label.AddThemeFontOverride("font", Display);
        return label;
    }

    /// <summary>Makes a small spaced label, as stands above a field or a group.</summary>
    /// <param name="text">The text.</param>
    /// <param name="color">The color, or null for the usual one.</param>
    /// <returns>The label.</returns>
    public Label Caption(string text, Color? color = null)
    {
        Label label = Label(text.ToUpperInvariant(), 13, color ?? Dim);
        label.AddThemeFontOverride("font", Caps);
        return label;
    }

    /// <summary>Makes text that wraps onto as many lines as it needs.</summary>
    /// <param name="text">The text.</param>
    /// <param name="size">The size.</param>
    /// <param name="color">The color, or null for the usual one.</param>
    /// <returns>The label.</returns>
    public Label Paragraph(string text, int size = 17, Color? color = null)
    {
        Label label = Label(text, size, color ?? Dim);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        return label;
    }

    /// <summary>Makes the picture of a key, as hints to the controls show it.</summary>
    /// <param name="text">What is written on the key.</param>
    /// <returns>The label.</returns>
    public Label Key(string text)
    {
        Label label = Label(text, 14, Lantern);
        label.AddThemeFontOverride("font", Strong);
        label.AddThemeStyleboxOverride("normal", Box(new Color(0, 0, 0, 0.45f), Lantern with { A = 0.45f }, 8, 2));
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.CustomMinimumSize = new Vector2(30, 0);
        label.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        return label;
    }

    /// <summary>Makes a button.</summary>
    /// <param name="text">Its text.</param>
    /// <param name="action">What it does.</param>
    /// <returns>The button.</returns>
    public Button Button(string text, Action action)
    {
        Button button = new() { Text = text.ToUpperInvariant(), CustomMinimumSize = new Vector2(0, 44) };
        button.Pressed += action;
        return button;
    }

    /// <summary>Makes the button of the main thing to do on a page.</summary>
    /// <param name="text">Its text.</param>
    /// <param name="action">What it does.</param>
    /// <returns>The button.</returns>
    public Button Primary(string text, Action action)
    {
        Button button = Button(text, action);
        button.ThemeTypeVariation = "PrimaryButton";
        button.CustomMinimumSize = new Vector2(0, 52);
        return button;
    }

    /// <summary>Makes a stack of controls.</summary>
    /// <param name="children">The controls from top to bottom.</param>
    /// <returns>The stack.</returns>
    public VBoxContainer Column(params Control[] children)
        => Fill(new VBoxContainer(), 10, children);

    /// <summary>Makes a stack of controls with a chosen distance between them.</summary>
    /// <param name="gap">The distance.</param>
    /// <param name="children">The controls from top to bottom.</param>
    /// <returns>The stack.</returns>
    public VBoxContainer Stack(int gap, params Control[] children)
        => Fill(new VBoxContainer(), gap, children);

    /// <summary>Makes a row of controls.</summary>
    /// <param name="children">The controls from left to right.</param>
    /// <returns>The row.</returns>
    public HBoxContainer Row(params Control[] children)
        => Fill(new HBoxContainer(), 12, children);

    /// <summary>Makes a row of controls with a chosen distance between them.</summary>
    /// <param name="gap">The distance.</param>
    /// <param name="children">The controls from left to right.</param>
    /// <returns>The row.</returns>
    public HBoxContainer Bar(int gap, params Control[] children)
        => Fill(new HBoxContainer(), gap, children);

    /// <summary>Puts a control on a panel.</summary>
    /// <param name="content">The control.</param>
    /// <returns>The panel.</returns>
    public PanelContainer Panel(Control content)
        => Fill(new PanelContainer(), 0, content);

    /// <summary>Makes a button that shows a row of controls in place of a text.</summary>
    /// <param name="height">How high it is.</param>
    /// <param name="parts">The controls from left to right.</param>
    /// <returns>The button.</returns>
    public Button Card(float height, params Control[] parts)
    {
        Button card = new() { CustomMinimumSize = new Vector2(0, height) };
        HBoxContainer line = Bar(14, parts);
        line.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        line.OffsetLeft = 14;
        line.OffsetRight = -16;

        foreach (Control part in parts)
        {
            part.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        }

        card.AddChild(line);
        Silence(line);
        return card;
    }

    /// <summary>Lists what keys do, as stands at the foot of a screen.</summary>
    /// <param name="hints">For each entry the name of its key, of its control on a gamepad, and what they do.</param>
    /// <returns>The row.</returns>
    public HintBar Hints(params (string Key, string Pad, string Use)[] hints)
        => Fill(new HintBar(this, hints), 8);

    /// <summary>Puts a caption above a control, and a line of explanation below it.</summary>
    /// <param name="name">The caption.</param>
    /// <param name="control">The control.</param>
    /// <param name="hint">The explanation, or nothing.</param>
    /// <returns>The stack.</returns>
    public VBoxContainer Field(string name, Control control, string hint = "")
    {
        VBoxContainer field = Stack(6, Caption(name), control);

        if (hint.Length > 0)
        {
            field.AddChild(Paragraph(hint, 15, Faint));
        }

        return field;
    }

    /// <summary>Makes a thin line across.</summary>
    /// <param name="color">The color, or null for the usual one.</param>
    /// <param name="width">How long it is, or zero for as long as there is room.</param>
    /// <returns>The line.</returns>
    public Control Rule(Color? color = null, float width = 0)
    {
        float height = color is null ? 1 : 2;
        Panel rule = new()
        {
            CustomMinimumSize = new Vector2(width, height),
            SizeFlagsHorizontal = width > 0 ? Control.SizeFlags.ShrinkBegin : Control.SizeFlags.Fill,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };

        rule.AddThemeStyleboxOverride("panel", new FrameBox { Edge = color ?? Line, Top = height });
        return rule;
    }

    /// <summary>Makes empty room.</summary>
    /// <param name="height">How high it is, or zero for as much as there is.</param>
    /// <param name="width">How wide it is, or zero for as much as there is.</param>
    /// <returns>The empty control.</returns>
    public Control Gap(float height = 0, float width = 0)
        => new()
        {
            CustomMinimumSize = new Vector2(width, height),
            SizeFlagsVertical = height > 0 ? Control.SizeFlags.ShrinkBegin : Control.SizeFlags.ExpandFill,
            SizeFlagsHorizontal = width > 0 ? Control.SizeFlags.ShrinkBegin : Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };

    /// <summary>Puts room around a control.</summary>
    /// <param name="content">The control.</param>
    /// <param name="sides">The room left and right.</param>
    /// <param name="ends">The room above and below.</param>
    /// <returns>The container.</returns>
    public MarginContainer Pad(Control content, int sides, int ends)
    {
        MarginContainer pad = new();
        pad.AddThemeConstantOverride("margin_left", sides);
        pad.AddThemeConstantOverride("margin_right", sides);
        pad.AddThemeConstantOverride("margin_top", ends);
        pad.AddThemeConstantOverride("margin_bottom", ends);
        pad.AddChild(content);
        return pad;
    }

    /// <summary>Makes the box controls are drawn on.</summary>
    /// <param name="fill">The color inside.</param>
    /// <param name="border">The color of its thin frame, or null for none.</param>
    /// <param name="sides">The room left and right of what is in it.</param>
    /// <param name="ends">The room above and below what is in it.</param>
    /// <returns>The box.</returns>
    public FrameBox Box(Color fill, Color? border = null, int sides = 18, int ends = 9)
    {
        FrameBox box = new()
        {
            Fill = fill,
            ContentMarginLeft = sides,
            ContentMarginRight = sides,
            ContentMarginTop = ends,
            ContentMarginBottom = ends
        };

        if (border is { } color)
        {
            box.Surround(color);
        }

        return box;
    }

    // What lies on a button must not take the mouse away from it.
    private void Silence(Control control)
    {
        control.MouseFilter = Control.MouseFilterEnum.Ignore;

        foreach (Control child in control.GetChildren().OfType<Control>())
        {
            Silence(child);
        }
    }

    private T Fill<T>(T container, int gap, params Control[] children)
        where T : Container
    {
        container.AddThemeConstantOverride("separation", gap);

        foreach (Control child in children)
        {
            container.AddChild(child);
        }

        return container;
    }

    private FontVariation Vary(Font font, int weight, int spacing)
        => new()
        {
            BaseFont = font,
            SpacingGlyph = spacing,
            VariationOpentype = new Godot.Collections.Dictionary { { TextServerManager.GetPrimaryInterface().NameToTag("wght"), weight } }
        };

    // The digits of the sans font hang below the line unless told otherwise, which reads badly in numbers that change.
    private FontVariation Level(Font font, int spacing)
        => new()
        {
            BaseFont = font,
            SpacingGlyph = spacing,
            OpentypeFeatures = new Godot.Collections.Dictionary { { TextServerManager.GetPrimaryInterface().NameToTag("lnum"), 1 } }
        };

    private Theme BuildTheme()
    {
        Theme theme = new() { DefaultFont = Body, DefaultFontSize = 18 };
        StyleButtons(theme);
        StyleFields(theme);
        StyleSliders(theme);
        StyleChecks(theme);
        StyleScrolling(theme);
        StylePanels(theme);
        StylePopups(theme);
        return theme;
    }

    private void StyleButtons(Theme theme)
    {
        foreach (string type in (string[])["Button", "OptionButton", "MenuButton"])
        {
            theme.SetStylebox("normal", type, Box(new Color(0.07f, 0.09f, 0.1f, 0.78f), Line));
            theme.SetStylebox("hover", type, Box(new Color(0.17f, 0.2f, 0.21f, 0.9f), Ink with { A = 0.6f }));
            theme.SetStylebox("pressed", type, Marked(Box(Accent.Darkened(0.5f) with { A = 0.92f }, AccentBright with { A = 0.75f })));
            theme.SetStylebox("hover_pressed", type, Marked(Box(Accent.Darkened(0.36f) with { A = 0.95f }, AccentBright)));
            theme.SetStylebox("disabled", type, Box(new Color(0.05f, 0.06f, 0.07f, 0.4f), Line with { A = 0.07f }));
            theme.SetStylebox("focus", type, Halo());
            theme.SetFont("font", type, Caps);
            theme.SetFontSize("font_size", type, 16);
            theme.SetColor("font_color", type, Ink with { A = 0.86f });
            theme.SetColor("font_hover_color", type, Colors.White);
            theme.SetColor("font_focus_color", type, Ink);
            theme.SetColor("font_pressed_color", type, Ink);
            theme.SetColor("font_hover_pressed_color", type, Colors.White);
            theme.SetColor("font_disabled_color", type, Faint with { A = 0.65f });
            theme.SetConstant("h_separation", type, 10);
        }

        theme.SetIcon("arrow", "OptionButton", icons.Chevron(12, false, Dim));
        theme.SetConstant("arrow_margin", "OptionButton", 14);
        theme.SetColor("modulate_arrow", "OptionButton", Colors.White);
        theme.SetTypeVariation("PrimaryButton", "Button");
        theme.SetStylebox("normal", "PrimaryButton", Box(Accent.Darkened(0.14f) with { A = 0.94f }, AccentBright with { A = 0.7f }));
        theme.SetStylebox("hover", "PrimaryButton", Box(Accent.Lightened(0.06f), Lantern));
        theme.SetStylebox("pressed", "PrimaryButton", Box(Accent.Darkened(0.4f), Lantern));
        theme.SetStylebox("disabled", "PrimaryButton", Box(Accent.Darkened(0.62f) with { A = 0.5f }, Line with { A = 0.08f }));
        theme.SetFontSize("font_size", "PrimaryButton", 18);
        theme.SetColor("font_color", "PrimaryButton", Colors.White);
        theme.SetTypeVariation("QuietButton", "Button");
        theme.SetStylebox("normal", "QuietButton", Box(Colors.Transparent, null, 14));
        theme.SetStylebox("hover", "QuietButton", Box(new Color(1, 1, 1, 0.06f), null, 14));
        theme.SetStylebox("pressed", "QuietButton", Box(new Color(1, 1, 1, 0.1f), null, 14));
        theme.SetColor("font_color", "QuietButton", Dim);
    }

    private void StyleFields(Theme theme)
    {
        FrameBox field = Box(new Color(0.01f, 0.02f, 0.025f, 0.72f), null, 12, 8);
        field.Edge = Line with { A = 0.55f };
        field.Bottom = 1;
        FrameBox lit = new() { Edge = Lantern, Bottom = 2 };
        FrameBox locked = Box(new Color(0.01f, 0.02f, 0.025f, 0.35f), null, 12, 8);
        theme.SetStylebox("normal", "LineEdit", field);
        theme.SetStylebox("focus", "LineEdit", lit);
        theme.SetStylebox("read_only", "LineEdit", locked);
        theme.SetFontSize("font_size", "LineEdit", 19);
        theme.SetColor("font_color", "LineEdit", Ink);
        theme.SetColor("font_placeholder_color", "LineEdit", Faint);
        theme.SetColor("font_uneditable_color", "LineEdit", Dim);
        theme.SetColor("font_selected_color", "LineEdit", Colors.White);
        theme.SetColor("caret_color", "LineEdit", Lantern);
        theme.SetColor("selection_color", "LineEdit", Accent with { A = 0.6f });
        theme.SetConstant("minimum_character_width", "LineEdit", 4);
        theme.SetColor("font_color", "Label", Ink);
        theme.SetConstant("line_spacing", "Label", 2);
        theme.SetColor("default_color", "RichTextLabel", Ink);
    }

    private void StyleSliders(Theme theme)
    {
        theme.SetStylebox("slider", "HSlider", Strip(Line with { A = 0.3f }, 0, 1.5f));
        theme.SetStylebox("grabber_area", "HSlider", Strip(Ink with { A = 0.78f }, 0, 1.5f));
        theme.SetStylebox("grabber_area_highlight", "HSlider", Strip(Lantern, 0, 1.5f));
        theme.SetIcon("grabber", "HSlider", icons.Diamond(18, Ink, Night));
        theme.SetIcon("grabber_highlight", "HSlider", icons.Diamond(22, Lantern, Night));
        theme.SetIcon("grabber_disabled", "HSlider", icons.Diamond(18, Faint, Night));
        theme.SetIcon("tick", "HSlider", icons.Block(1, 5, Line with { A = 0.5f }));
        theme.SetStylebox("background", "ProgressBar", Strip(Line with { A = 0.22f }, 0, 2));
        theme.SetStylebox("fill", "ProgressBar", Strip(Ink with { A = 0.8f }, 0, 2));
    }

    private void StyleChecks(Theme theme)
    {
        foreach (string type in (string[])["CheckBox", "CheckButton"])
        {
            theme.SetStylebox("normal", type, Box(Colors.Transparent, null, 6, 8));
            theme.SetStylebox("hover", type, Box(new Color(1, 1, 1, 0.05f), null, 6, 8));
            theme.SetStylebox("pressed", type, Box(Colors.Transparent, null, 6, 8));
            theme.SetStylebox("hover_pressed", type, Box(new Color(1, 1, 1, 0.05f), null, 6, 8));
            theme.SetStylebox("disabled", type, Box(Colors.Transparent, null, 6, 8));
            theme.SetStylebox("focus", type, Halo());
            theme.SetFontSize("font_size", type, 18);
            theme.SetColor("font_color", type, Ink with { A = 0.88f });
            theme.SetColor("font_hover_color", type, Colors.White);
            theme.SetColor("font_pressed_color", type, Ink);
            theme.SetColor("font_hover_pressed_color", type, Colors.White);
            theme.SetColor("font_focus_color", type, Ink);
            theme.SetColor("font_disabled_color", type, Faint);
            theme.SetConstant("h_separation", type, 12);
        }

        theme.SetIcon("checked", "CheckBox", icons.Check(22, Ink with { A = 0.8f }, AccentBright));
        theme.SetIcon("unchecked", "CheckBox", icons.Check(22, Ink with { A = 0.55f }, null));
        theme.SetIcon("checked_disabled", "CheckBox", icons.Check(22, Faint, Faint));
        theme.SetIcon("unchecked_disabled", "CheckBox", icons.Check(22, Faint, null));
        theme.SetIcon("checked", "CheckButton", icons.Toggle(true, Ink with { A = 0.7f }, AccentBright));
        theme.SetIcon("unchecked", "CheckButton", icons.Toggle(false, Ink with { A = 0.45f }, Dim));
        theme.SetIcon("checked_disabled", "CheckButton", icons.Toggle(true, Faint, Faint));
        theme.SetIcon("unchecked_disabled", "CheckButton", icons.Toggle(false, Faint, Faint));
    }

    private void StyleScrolling(Theme theme)
    {
        foreach ((string type, float sides, float ends) in ((string, float, float)[])[("VScrollBar", 3, 0), ("HScrollBar", 0, 3)])
        {
            theme.SetStylebox("scroll", type, Strip(Line with { A = 0.1f }, sides, ends));
            theme.SetStylebox("scroll_focus", type, Strip(Lantern with { A = 0.2f }, sides, ends));
            theme.SetStylebox("grabber", type, Strip(Ink with { A = 0.34f }, sides, ends));
            theme.SetStylebox("grabber_highlight", type, Strip(Ink with { A = 0.62f }, sides, ends));
            theme.SetStylebox("grabber_pressed", type, Strip(Lantern, sides, ends));
        }

        theme.SetStylebox("panel", "ScrollContainer", new StyleBoxEmpty());
        theme.SetStylebox("focus", "ScrollContainer", new StyleBoxEmpty());
    }

    private void StylePanels(Theme theme)
    {
        theme.SetStylebox("panel", "PanelContainer", Box(Glass, Line, 28, 24));
        theme.SetStylebox("panel", "Panel", Box(Glass, Line, 0, 0));
        theme.SetStylebox("separator", "HSeparator", new FrameBox { Edge = Line, Top = 1, ContentMarginTop = 1 });
        theme.SetStylebox("separator", "VSeparator", new FrameBox { Edge = Line, Left = 1, ContentMarginLeft = 1 });
        theme.SetConstant("separation", "HSeparator", 18);
        theme.SetConstant("separation", "VSeparator", 18);
        theme.SetStylebox("panel", "TooltipPanel", Box(Night with { A = 0.96f }, Lantern with { A = 0.5f }, 10, 6));
        theme.SetColor("font_color", "TooltipLabel", Ink);
        theme.SetFontSize("font_size", "TooltipLabel", 15);
    }

    private void StylePopups(Theme theme)
    {
        theme.SetStylebox("panel", "PopupMenu", Box(new Color(0.035f, 0.05f, 0.056f, 0.98f), Line with { A = 0.5f }, 6, 6));
        theme.SetStylebox("hover", "PopupMenu", Marked(Box(Accent.Darkened(0.4f) with { A = 0.9f }, null, 0, 0)));
        theme.SetStylebox("separator", "PopupMenu", new FrameBox { Edge = Line, Top = 1, ContentMarginTop = 1 });
        theme.SetStylebox("panel", "PopupPanel", Box(new Color(0.035f, 0.05f, 0.056f, 0.98f), Line with { A = 0.5f }, 12, 12));
        theme.SetFontSize("font_size", "PopupMenu", 17);
        theme.SetColor("font_color", "PopupMenu", Ink with { A = 0.86f });
        theme.SetColor("font_hover_color", "PopupMenu", Colors.White);
        theme.SetColor("font_disabled_color", "PopupMenu", Faint);
        theme.SetConstant("v_separation", "PopupMenu", 12);
        theme.SetConstant("h_separation", "PopupMenu", 10);
        theme.SetConstant("item_start_padding", "PopupMenu", 14);
        theme.SetConstant("item_end_padding", "PopupMenu", 18);

        foreach (string name in (string[])["checked", "radio_checked"])
        {
            theme.SetIcon(name, "PopupMenu", icons.Diamond(12, Lantern));
        }

        foreach (string name in (string[])["unchecked", "radio_unchecked"])
        {
            theme.SetIcon(name, "PopupMenu", icons.Diamond(12, Colors.Transparent, Line with { A = 0.5f }));
        }
    }

    // What has the keyboard or the gamepad gets a second, warm frame a little outside its own.
    private FrameBox Halo()
    {
        FrameBox halo = new() { Reach = 3 };
        halo.Surround(Lantern);
        return halo;
    }

    private FrameBox Marked(FrameBox box)
    {
        box.Edge = AccentBright;
        box.Left = 3;
        return box;
    }

    private StyleBoxFlat Strip(Color color, float sides, float ends)
        => new()
        {
            BgColor = color,
            AntiAliasing = false,
            ContentMarginLeft = sides,
            ContentMarginRight = sides,
            ContentMarginTop = ends,
            ContentMarginBottom = ends
        };
}
