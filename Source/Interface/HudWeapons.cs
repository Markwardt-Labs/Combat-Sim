namespace Markwardt.CombatSim;

/// <summary>
/// The two weapons in the bottom right corner: the one in hand large, the one put away small above it with the key that brings
/// it out. A switch shows as the two changing places.
/// </summary>
/// <param name="ui">The look.</param>
/// <param name="moment">What all parts share.</param>
/// <param name="content">The game content.</param>
internal sealed partial class HudWeapons(UiKit ui, HudMoment moment, IGameContent content) : HudPart(ui, moment)
{
    private int slot = -1;
    private float swap;

    /// <inheritdoc />
    public override void Advance()
    {
        if (Moment.Own is { } own)
        {
            swap = slot >= 0 && own.Slot != slot ? 1 : MathF.Max(0, swap - (Moment.Delta * 3.4f));
            slot = own.Slot;
        }
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        if (Moment.Own is not { } own)
        {
            return;
        }

        WeaponDefinition held = content.Weapons[(int)own.Weapon];
        WeaponDefinition stowed = content.Weapons[(int)(own.Slot == 0 ? own.Secondary : own.Primary)];
        float right = Size.X - 40;
        float bottom = Size.Y - 40;
        float eased = swap * swap;
        float fresh = 1 - (0.7f * eased);
        Rect2 hand = new(right - 280, bottom - 68, 280, 68);
        Ui.Paint.Plate(this, hand, Ui.Night with { A = 0.8f }, Ui.Line.Lerp(Ui.Lantern, eased));
        DrawRect(new Rect2(hand.Position, new Vector2(3, hand.Size.Y)), Ui.AccentBright);
        DrawRect(new Rect2(hand.Position.X + 72, hand.Position.Y + 12, Ui.Paint.Hair(this), hand.Size.Y - 24), Ui.Line);
        DrawRect(hand, Colors.White with { A = 0.16f * eased });
        Vector2 lift = new(0, -12 * eased);
        Ui.Glyphs.Draw(this, Ui.Glyphs.Of(held.Kind), hand.Position + new Vector2(38, 34) - lift, 21, Ui.Ink with { A = fresh });
        Ui.Paint.Text(this, Ui.Caps, "IN HAND", hand.Position + new Vector2(88, 26), 11, Ui.Lantern with { A = 0.85f }, HorizontalAlignment.Left, 0);
        string name = held.Name.ToUpperInvariant();
        Ui.Paint.Text(this, Ui.Display, name, hand.Position + new Vector2(88, 51) - lift, Ui.Paint.Fit(Ui.Display, name, 19, 180, 13), Ui.Ink with { A = fresh }, HorizontalAlignment.Left, 0);
        Rect2 back = new(right - 232, hand.Position.Y - 44 + (10 * eased), 232, 34);
        Ui.Paint.Plate(this, back, Ui.Night with { A = 0.6f }, Ui.Line with { A = Ui.Line.A * 0.7f });
        Ui.Glyphs.Draw(this, Ui.Glyphs.Of(stowed.Kind), back.Position + new Vector2(22, 17), 10, Ui.Dim with { A = fresh });
        string other = stowed.Name;
        Ui.Paint.Text(this, Ui.Body, other, back.Position + new Vector2(44, 23), Ui.Paint.Fit(Ui.Body, other, 16, 140, 12), Ui.Dim with { A = fresh }, HorizontalAlignment.Left, 0);
        string key = Moment.Key(ActionKeys.Swap);
        Cap(key, new Vector2(back.End.X - 12 - (MathF.Max(22, Ui.Paint.Width(Ui.Strong, key, 13) + 12) / 2), back.GetCenter().Y));
    }
}
