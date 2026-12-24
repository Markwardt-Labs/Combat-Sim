namespace Markwardt.CombatSim;

/// <summary>
/// One part of the screen display. Every part covers the whole screen, lets the mouse through and draws in its own corner from
/// what the shared moment holds.
/// </summary>
/// <param name="ui">The look.</param>
/// <param name="moment">What all parts share.</param>
internal abstract partial class HudPart(UiKit ui, HudMoment moment) : Control
{
    /// <summary>The look.</summary>
    protected UiKit Ui => ui;

    /// <summary>What all parts share.</summary>
    protected HudMoment Moment => moment;

    /// <inheritdoc />
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>Moves on whatever the part animates by itself. Called once a frame, before the part is drawn.</summary>
    public virtual void Advance()
    {
    }

    /// <summary>Draws the picture of a key.</summary>
    /// <param name="name">What is written on it.</param>
    /// <param name="middle">Its middle.</param>
    /// <param name="strength">How opaque it is.</param>
    /// <param name="size">The size of the writing.</param>
    /// <returns>How wide the picture is.</returns>
    protected float Cap(string name, Vector2 middle, float strength = 1, int size = 13)
    {
        if (name.Length == 0)
        {
            return 0;
        }

        float width = MathF.Max(size + 9, MathF.Ceiling(ui.Paint.Width(ui.Strong, name, size)) + 12);
        Rect2 key = new((middle - new Vector2(width / 2, (size + 8) / 2f)).Round(), new Vector2(width, size + 8));
        ui.Paint.Plate(this, key, ui.Night with { A = 0.86f * strength }, ui.Lantern with { A = 0.55f * strength });
        ui.Paint.Centered(this, ui.Strong, name, key.GetCenter(), size, ui.Lantern with { A = strength }, 0);
        return width;
    }

    /// <summary>Draws a small picture for something that lasts on a fighter, with a shade over the part of its time that is gone.</summary>
    /// <param name="sign">The sign.</param>
    /// <param name="place">The top left corner of the picture.</param>
    /// <param name="size">How wide and high the picture is.</param>
    /// <param name="tone">The color of the sign and its frame.</param>
    /// <param name="gone">The share of its time that is over, from 0 to 1.</param>
    /// <param name="strength">How opaque it is.</param>
    protected void Badge(UiGlyph sign, Vector2 place, float size, Color tone, float gone, float strength = 1)
    {
        Rect2 plate = new(place.Round(), new Vector2(size, size));
        ui.Paint.Plate(this, plate, ui.Night with { A = 0.8f * strength }, tone with { A = 0.7f * strength });
        ui.Glyphs.Draw(this, sign, plate.GetCenter(), size * 0.3f, tone with { A = strength });
        ui.Paint.Sweep(this, plate.Grow(-1), gone, ui.Night with { A = 0.62f * strength });
    }
}
