namespace Markwardt.CombatSim;

/// <summary>
/// The arts of the fighter along the bottom of the screen: the special of the weapon in hand, the three skills and the ultimate,
/// each with its key, what it costs and how long it still takes to come back, and below them the fury that pays for the ultimate.
/// </summary>
/// <param name="ui">The look.</param>
/// <param name="moment">What all parts share.</param>
/// <param name="content">The game content.</param>
internal sealed partial class HudSkills(UiKit ui, HudMoment moment, IGameContent content) : HudPart(ui, moment)
{
    private readonly float[] widths = [62, 62, 62, 62, 74];
    private readonly float[] gaps = [34, 24, 24, 34];
    private readonly float[] flashes = new float[5];
    private readonly bool[] wasReady = new bool[5];
    private readonly StringName[] actions = [ActionKeys.Special, ActionKeys.Skill1, ActionKeys.Skill2, ActionKeys.Skill3, ActionKeys.Ultimate];
    private float fury;

    /// <inheritdoc />
    public override void Advance()
    {
        if (Moment.Own is not { } own)
        {
            return;
        }

        fury = Mathf.MoveToward(fury, Math.Clamp(own.Fury / FighterMotor.FullFury, 0, 1), Moment.Delta * 1.2f);

        for (int index = 0; index < flashes.Length; index++)
        {
            bool isReady = own.IsAlive && Wait(own, index) <= 0 && CanPay(own, index);
            flashes[index] = isReady && !wasReady[index] ? 1 : MathF.Max(0, flashes[index] - (Moment.Delta * 2.4f));
            wasReady[index] = isReady;
        }
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        if (Moment.Own is not { } own)
        {
            return;
        }

        float total = widths.Sum() + gaps.Sum();
        float left = MathF.Round((Size.X - total) / 2);
        float bottom = Size.Y - 66;
        float place = left;

        for (int index = 0; index < widths.Length; index++)
        {
            Rect2 slot = new(place, bottom - widths[index], widths[index], widths[index]);
            DrawSlot(own, index, slot);
            place += widths[index] + (index < gaps.Length ? gaps[index] : 0);
        }

        bool isFull = own.Fury >= FighterMotor.FullFury;
        float beat = 0.5f + (0.5f * MathF.Sin((float)Moment.Time * 7));
        Rect2 gauge = new(left + 20, Size.Y - 38, total - 20, 5);
        Ui.Glyphs.Draw(this, UiGlyph.Flame, new Vector2(left + 6, Size.Y - 36), 7, isFull ? Ui.Lantern : Ui.Ember);
        Ui.Paint.Gauge(this, gauge, fury, 0, isFull ? Ui.Ember.Lerp(Ui.Lantern, beat) : Ui.Ember);
    }

    private MoveDefinition Move(FighterState own, int index)
    {
        ClassDefinition kind = content.Classes[(int)own.Class];
        return index switch
        {
            0 => content.Weapons[(int)own.Weapon].Special,
            4 => kind.Ultimate,
            _ => kind.Skills[index - 1]
        };
    }

    // The ticks until a slot is off its cooldown. The ultimate has none: fury alone holds it back.
    private int Wait(FighterState own, int index)
        => index switch
        {
            0 => own.Slot == 0 ? own.Special1Ready : own.Special2Ready,
            1 => own.Skill1Ready,
            2 => own.Skill2Ready,
            3 => own.Skill3Ready,
            _ => Moment.Tick
        } - Moment.Tick;

    private bool CanPay(FighterState own, int index)
    {
        MoveDefinition move = Move(own, index);
        return index == 4 ? own.Fury >= FighterMotor.FullFury : own.Mana >= move.Mana && (move.Stamina <= 0 || own.Stamina >= 1);
    }

    private void DrawSlot(FighterState own, int index, Rect2 slot)
    {
        MoveDefinition move = Move(own, index);
        bool isUltimate = index == 4;
        int wait = Wait(own, index);
        bool canPay = CanPay(own, index);
        bool isReady = own.IsAlive && wait <= 0 && canPay;
        float beat = 0.5f + (0.5f * MathF.Sin((float)Moment.Time * 7));
        Color frame = isReady ? (isUltimate ? Ui.Lantern with { A = 0.7f + (0.3f * beat) } : Ui.Ink with { A = 0.62f }) : Ui.Line;

        if (isUltimate && isReady)
        {
            Ui.Paint.Glow(this, slot.GetCenter(), slot.Size * 0.95f, Ui.Ember with { A = 0.2f + (0.16f * beat) }, Ui.Ember with { A = 0 });
        }

        Ui.Paint.Plate(this, slot, Ui.Night with { A = 0.8f }, frame);

        if (isUltimate)
        {
            float level = MathF.Round((slot.Size.Y - 2) * fury);
            DrawRect(new Rect2(slot.Position.X + 1, slot.End.Y - 1 - level, slot.Size.X - 2, level), Ui.Ember with { A = isReady ? 0.3f + (0.12f * beat) : 0.2f });
            Ui.Paint.Corners(this, slot.Grow(3), 9, Ui.Lantern with { A = isReady ? 0.95f : 0.35f });
        }

        Color ink = isReady ? (isUltimate ? Ui.Lantern.Lerp(Colors.White, 0.4f) : Ui.Ink) : wait > 0 ? Ui.Faint with { A = 0.3f } : canPay ? Ui.Dim with { A = 0.75f } : Ui.Faint with { A = 0.8f };
        Ui.Glyphs.Draw(this, Ui.Glyphs.Of(move), slot.GetCenter(), slot.Size.X * 0.25f, ink);

        if (wait > 0)
        {
            Ui.Paint.Sweep(this, slot.Grow(-1), Math.Clamp(wait / (float)Math.Max(1, move.Cooldown), 0, 1), Ui.Night with { A = 0.74f });
            float seconds = wait / (float)SimTime.TicksPerSecond;
            Ui.Paint.Centered(this, Ui.Strong, seconds >= 9.95f ? $"{seconds:0}" : $"{seconds:0.0}", slot.GetCenter(), 20, Colors.White);
        }

        if (flashes[index] > 0)
        {
            float flash = flashes[index];
            DrawRect(slot, Colors.White with { A = 0.22f * flash });
            Ui.Paint.Frame(this, slot.Grow(1 + (7 * (1 - flash))), Ui.Lantern with { A = flash });
        }

        if (move.Mana > 0 && !isUltimate)
        {
            Ui.Paint.Text(this, Ui.Strong, $"{move.Mana:0}", new Vector2(slot.End.X - 5, slot.End.Y - 5), 12, own.Mana >= move.Mana ? Ui.Tide.Lightened(0.25f) : Ui.AccentBright, HorizontalAlignment.Right, 3);
        }

        Cap(Moment.Key(actions[index]), new Vector2(slot.Position.X + 13, slot.Position.Y), isReady ? 1 : 0.7f);
        string name = move.Name.ToUpperInvariant();
        float room = slot.Size.X + 20;
        int size = Ui.Paint.Fit(Ui.Caps, name, 11, room, 9);
        Ui.Paint.Text(this, Ui.Caps, name, new Vector2(slot.GetCenter().X, slot.End.Y + 15), size, isReady ? (isUltimate ? Ui.Lantern : Ui.Ink with { A = 0.85f }) : Ui.Faint, HorizontalAlignment.Center, 3);
    }
}
