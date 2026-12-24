namespace Markwardt.CombatSim;

/// <summary>Shows one sign, on a small dark plate when it is framed.</summary>
/// <param name="ui">The look.</param>
/// <param name="size">The width and height.</param>
/// <param name="isFramed">Whether it stands on a plate.</param>
internal sealed partial class GlyphIcon(UiKit ui, float size, bool isFramed = true) : Control
{
    private UiGlyph glyph = UiGlyph.Diamond;
    private Color? tint;

    /// <summary>The sign.</summary>
    public UiGlyph Glyph
    {
        get => glyph;
        set
        {
            glyph = value;
            QueueRedraw();
        }
    }

    /// <summary>The color of the sign, or null for the color of text.</summary>
    public Color? Tint
    {
        get => tint;
        set
        {
            tint = value;
            QueueRedraw();
        }
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        CustomMinimumSize = Vector2.One * size;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        Rect2 plate = new((Size - (Vector2.One * size)) / 2, Vector2.One * size);

        if (isFramed)
        {
            ui.Paint.Plate(this, plate, new Color(0, 0, 0, 0.4f), ui.Line with { A = 0.34f });
        }

        ui.Glyphs.Draw(this, glyph, plate.GetCenter(), size * (isFramed ? 0.29f : 0.42f), tint ?? ui.Ink);
    }
}
