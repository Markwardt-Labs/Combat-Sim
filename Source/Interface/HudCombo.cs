namespace Markwardt.CombatSim;

/// <summary>
/// Counts the player's hits that follow each other closely, at the right edge of the screen: the number jumps with every hit,
/// a line below it runs out with the time left to add another, and under that stands the damage of the whole string.
/// </summary>
/// <param name="ui">The look.</param>
/// <param name="moment">What all parts share.</param>
internal sealed partial class HudCombo(UiKit ui, HudMoment moment) : HudPart(ui, moment)
{
    private readonly float window = 1.8f;
    private int hits;
    private int damage;
    private double last = -10;

    /// <summary>Adds a hit of the player.</summary>
    /// <param name="dealt">Its damage.</param>
    public void Count(int dealt)
    {
        bool goesOn = Moment.Time - last < window;
        hits = goesOn ? hits + 1 : 1;
        damage = goesOn ? damage + dealt : dealt;
        last = Moment.Time;
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        float age = (float)(Moment.Time - last);

        if (hits < 2 || age > window)
        {
            return;
        }

        float strength = Math.Clamp((window - age) * 3, 0, 1);
        float punch = MathF.Max(0, 1 - (age * 7));
        int size = 66 + (int)(34 * punch * punch);
        Color tone = hits >= 10 ? Ui.AccentBright : hits >= 5 ? Ui.Lantern : Ui.Ink;
        Vector2 place = new(Size.X - 46, MathF.Round(Size.Y * 0.44f));
        Ui.Paint.Glow(this, place + new Vector2(-40, -14), new Vector2(250, 96), Ui.Night with { A = 0.55f * strength }, Ui.Night with { A = 0 });
        Ui.Paint.Text(this, Ui.Display, "HITS", place, 20, tone with { A = strength }, HorizontalAlignment.Right);
        Ui.Paint.Text(this, Ui.Title, hits.ToString(), place - new Vector2(70, 0), size, tone.Lerp(Colors.White, punch) with { A = strength }, HorizontalAlignment.Right, 6);
        float left = 170 * (1 - (age / window));
        DrawRect(new Rect2(place.X - 170, place.Y + 12, 170, 2), Ui.Night with { A = 0.6f * strength });
        DrawRect(new Rect2(place.X - left, place.Y + 12, left, 2), Ui.Accent with { A = strength });
        Ui.Paint.Text(this, Ui.Body, $"{damage} damage", place + new Vector2(0, 38), 17, Ui.Dim with { A = strength }, HorizontalAlignment.Right);
    }
}
