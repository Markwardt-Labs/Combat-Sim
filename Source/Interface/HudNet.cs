namespace Markwardt.CombatSim;

/// <summary>
/// Tells in the top left corner how good the connection is: bars and the round trip, and below them in small writing the loss,
/// the traffic and the frames a second.
/// </summary>
/// <param name="ui">The look.</param>
/// <param name="moment">What all parts share.</param>
/// <param name="client">The client.</param>
internal sealed partial class HudNet(UiKit ui, HudMoment moment, GameClient client) : HudPart(ui, moment)
{
    private readonly int bars = 4;

    /// <inheritdoc />
    public override void _Draw()
    {
        NetStats stats = client.Stats;
        int level = Math.Max(1, stats.Ping switch { < 70 => 4, < 130 => 3, < 220 => 2, _ => 1 } - (stats.Loss > 0.05f ? 1 : 0));
        Color tone = level switch { 4 => Ui.Moss, 3 => Ui.Lantern, 2 => Ui.Ember, _ => Ui.AccentBright };
        Vector2 corner = new(30, 24);

        for (int bar = 0; bar < bars; bar++)
        {
            float height = 5 + (bar * 3.5f);
            Rect2 rect = new(corner.X + (bar * 6), corner.Y + 15 - height, 4, height);
            DrawRect(rect.Grow(1), Ui.Night with { A = 0.6f });
            DrawRect(rect, bar < level ? tone : Ui.Faint with { A = 0.5f });
        }

        Ui.Paint.Text(this, Ui.Strong, $"{stats.Ping:0} ms", corner + new Vector2(34, 15), 15, Ui.Ink with { A = 0.88f });
        Ui.Paint.Text(this, Ui.Body, $"loss {stats.Loss * 100:0}%   {stats.DownRate:0.0} / {stats.UpRate:0.0} KiB/s   {Engine.GetFramesPerSecond():0} fps", corner + new Vector2(0, 36), 13, Ui.Dim with { A = 0.62f });
    }
}
