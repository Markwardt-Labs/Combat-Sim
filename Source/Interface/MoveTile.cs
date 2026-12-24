namespace Markwardt.CombatSim;

/// <summary>Shows one skill where a fighter is chosen: its sign on a plate, the key it is on, its name and what it costs.</summary>
/// <param name="ui">The look.</param>
/// <param name="lore">The words about moves.</param>
/// <param name="key">The key the skill is on.</param>
/// <param name="isUltimate">Whether it is the ultimate, which is paid for with fury.</param>
internal sealed partial class MoveTile(UiKit ui, Lore lore, string key, bool isUltimate) : Control
{
    private readonly float plate = 54;
    private MoveDefinition? move;

    /// <summary>The skill to show.</summary>
    public MoveDefinition? Move
    {
        get => move;
        set
        {
            move = value;
            QueueRedraw();
        }
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(112, plate + 48);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        if (move is null)
        {
            return;
        }

        Color sign = isUltimate ? ui.Lantern : ui.Ink;
        Rect2 box = new(MathF.Round((Size.X - plate) / 2), 6, plate, plate);
        ui.Paint.Plate(this, box, new Color(0, 0, 0, 0.42f), (isUltimate ? ui.Lantern : ui.Line) with { A = isUltimate ? 0.6f : 0.4f });
        ui.Glyphs.Draw(this, isUltimate ? UiGlyph.Burst : ui.Glyphs.Of(move), box.GetCenter(), plate * 0.27f, sign);
        Rect2 cap = new(box.Position - new Vector2(7, 6), new Vector2(20, 20));
        ui.Paint.Plate(this, cap, ui.Night, ui.Lantern with { A = 0.5f });
        DrawString(ui.Strong, cap.Position + new Vector2(0, 15), key, HorizontalAlignment.Center, cap.Size.X, 13, ui.Lantern);
        DrawString(ui.Strong, new Vector2(0, box.End.Y + 19), move.Name, HorizontalAlignment.Center, Size.X, 15, ui.Ink);
        string cost = isUltimate ? "Full fury" : lore.Cost(move);
        DrawString(ui.Body, new Vector2(0, box.End.Y + 36), $"{lore.Kind(move)}{(cost.Length > 0 ? $", {cost}" : "")}", HorizontalAlignment.Center, Size.X, 12, ui.Faint);
    }
}
