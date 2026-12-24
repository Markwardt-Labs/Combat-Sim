namespace Markwardt.CombatSim;

/// <summary>The standings of everyone in the game, shown over the middle of the screen for as long as the player asks for them.</summary>
/// <param name="ui">The look.</param>
/// <param name="moment">What all parts share.</param>
/// <param name="client">The client.</param>
/// <param name="content">The game content.</param>
internal sealed partial class HudScores(UiKit ui, HudMoment moment, GameClient client, IGameContent content) : HudPart(ui, moment)
{
    private readonly float width = 740;
    private readonly float rowHeight = 32;
    private readonly float[] columns = [34, 74, 108, 372, 548, 628, 706];
    private readonly string[] titles = ["", "", "FIGHTER", "CLASS", "KILLS", "DEATHS", "PING"];

    /// <inheritdoc />
    public override void _Draw()
    {
        ShownFighter[] ranked = [.. Moment.Fighters.OrderByDescending(fighter => fighter.State.Kills).ThenBy(fighter => fighter.State.Deaths).ThenBy(fighter => fighter.Id)];
        float height = 118 + (ranked.Length * rowHeight) + 20;
        Vector2 corner = new(MathF.Round((Size.X - width) / 2), MathF.Round(MathF.Max(96, ((Size.Y - height) / 2) - 40)));
        Rect2 panel = new(corner, new Vector2(width, height));
        DrawRect(panel, Ui.Night with { A = 0.9f });
        Ui.Paint.Frame(this, panel, Ui.Line);
        Ui.Paint.Corners(this, panel.Grow(5), 16, Ui.Lantern with { A = 0.7f });
        Ui.Paint.Text(this, Ui.Display, "STANDINGS", corner + new Vector2(34, 50), 28, Ui.Ink, HorizontalAlignment.Left, 0);
        DrawRect(new Rect2(corner.X + 34, corner.Y + 62, 64, 2), Ui.Accent);
        Ui.Paint.Text(this, Ui.Body, ranked.Length == 1 ? "1 fighter in the valley" : $"{ranked.Length} fighters in the valley", corner + new Vector2(width - 34, 48), 15, Ui.Dim, HorizontalAlignment.Right, 0);

        for (int column = 2; column < columns.Length; column++)
        {
            Ui.Paint.Text(this, Ui.Caps, titles[column], corner + new Vector2(columns[column], 98), 12, Ui.Faint, column > 3 ? HorizontalAlignment.Right : HorizontalAlignment.Left, 0);
        }

        DrawRect(new Rect2(corner.X + 24, corner.Y + 108, width - 48, Ui.Paint.Hair(this)), Ui.Line);

        for (int rank = 0; rank < ranked.Length; rank++)
        {
            DrawRow(ranked[rank], rank, new Vector2(corner.X, corner.Y + 114 + (rank * rowHeight)));
        }
    }

    private void DrawRow(ShownFighter fighter, int rank, Vector2 corner)
    {
        FighterState state = fighter.State;
        RosterName entry = client.Roster.GetValueOrDefault(fighter.Id);
        Rect2 row = new(corner.X + 24, corner.Y, width - 48, rowHeight - 2);
        float line = corner.Y + 21;
        Color ink = fighter.IsOwn ? Ui.Lantern : state.IsAlive ? Ui.Ink : Ui.Dim with { A = 0.7f };

        if (fighter.IsOwn)
        {
            DrawRect(row, Ui.Accent with { A = 0.26f });
            DrawRect(new Rect2(row.Position, new Vector2(3, row.Size.Y)), Ui.AccentBright);
        }
        else if (rank % 2 == 1)
        {
            DrawRect(row, Colors.White with { A = 0.028f });
        }

        Ui.Paint.Text(this, Ui.Strong, $"{rank + 1}", corner + new Vector2(columns[0] + 22, 21), 15, Ui.Faint, HorizontalAlignment.Right, 0);
        Ui.Glyphs.Draw(this, Ui.Glyphs.Of(state.Class), new Vector2(corner.X + columns[1] + 8, corner.Y + 15), 8, ink with { A = 0.85f });
        Ui.Paint.Text(this, Ui.Strong, entry.Name ?? "", new Vector2(corner.X + columns[2], line), 17, ink, HorizontalAlignment.Left, 0);
        Ui.Paint.Text(this, Ui.Body, content.Classes[(int)state.Class].Name, new Vector2(corner.X + columns[3], line), 16, ink with { A = 0.75f }, HorizontalAlignment.Left, 0);
        Ui.Paint.Text(this, Ui.Strong, state.Kills.ToString(), new Vector2(corner.X + columns[4], line), 18, ink, HorizontalAlignment.Right, 0);
        Ui.Paint.Text(this, Ui.Body, state.Deaths.ToString(), new Vector2(corner.X + columns[5], line), 17, ink with { A = 0.8f }, HorizontalAlignment.Right, 0);
        Ui.Paint.Text(this, Ui.Body, entry.IsBot ? "bot" : $"{state.Ping} ms", new Vector2(corner.X + columns[6], line), 15, Ui.Dim with { A = 0.8f }, HorizontalAlignment.Right, 0);
    }
}
