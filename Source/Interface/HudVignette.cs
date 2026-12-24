namespace Markwardt.CombatSim;

/// <summary>
/// Lies behind every other part and tints the edges of the screen: darker along the top and bottom so that the writing there
/// reads, red for a moment when the player is hurt, pulsing while little health is left, and dark while the player lies dead.
/// </summary>
/// <param name="ui">The look.</param>
/// <param name="moment">What all parts share.</param>
/// <param name="content">The game content.</param>
internal sealed partial class HudVignette(UiKit ui, HudMoment moment, IGameContent content) : HudPart(ui, moment)
{
    private readonly Color wound = new(0.62f, 0.04f, 0.03f);
    private float hurt;
    private float gloom;

    /// <summary>Reddens the edges for a moment.</summary>
    /// <param name="strength">How much, up to one.</param>
    public void Flash(float strength)
        => hurt = MathF.Max(hurt, strength);

    /// <inheritdoc />
    public override void Advance()
    {
        hurt = MathF.Max(0, hurt - (Moment.Delta * 1.7f));
        gloom = Mathf.MoveToward(gloom, Moment.Own is { IsAlive: false } ? 1 : 0, Moment.Delta * 1.5f);
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        float danger = 0;

        if (Moment.Own is { IsAlive: true } own)
        {
            float share = own.Health / content.Classes[(int)own.Class].Health;
            danger = share < 0.25f ? 0.24f + (0.1f * MathF.Sin((float)Moment.Time * 5.5f)) : 0;
        }

        Color night = Ui.Night;
        Ui.Paint.Fade(this, new Rect2(0, 0, Size.X, 110), night with { A = 0.42f }, night with { A = 0 }, true);
        Ui.Paint.Fade(this, new Rect2(0, Size.Y - 190, Size.X, 190), night with { A = 0 }, night with { A = 0.6f }, true);
        Ui.Paint.Vignette(this, Size, night with { A = 0.85f * gloom }, 0.3f);
        Ui.Paint.Vignette(this, Size, wound with { A = MathF.Max(hurt * 0.8f, danger) }, 0.5f);
    }
}
