namespace Markwardt.CombatSim;

/// <summary>Names the locked target at the top of the screen, with its class, its health and whatever lasts on it.</summary>
/// <param name="ui">The look.</param>
/// <param name="moment">What all parts share.</param>
/// <param name="client">The client.</param>
/// <param name="content">The game content.</param>
internal sealed partial class HudTarget(UiKit ui, HudMoment moment, GameClient client, IGameContent content) : HudPart(ui, moment)
{
    private readonly float width = 440;
    private ShownFighter target;
    private float shown;

    /// <inheritdoc />
    public override void Advance()
    {
        bool isOn = false;

        if (Moment.IsLocked && Moment.Target is { } locked && locked.State.IsAlive)
        {
            target = locked;
            isOn = true;
        }

        shown = Mathf.MoveToward(shown, isOn ? 1 : 0, Moment.Delta * 6);
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        if (shown <= 0.01f || target.State is not { } state)
        {
            return;
        }

        ClassDefinition kind = content.Classes[(int)state.Class];
        Vector2 corner = new(MathF.Round((Size.X - width) / 2), 30 - (10 * (1 - shown)));
        Rect2 plate = new(corner, new Vector2(width, 58));
        float half = width / 2;
        Ui.Paint.Fade(this, new Rect2(corner.X - 60, corner.Y, half + 60, 58), Ui.Night with { A = 0 }, Ui.Night with { A = 0.72f * shown });
        Ui.Paint.Fade(this, new Rect2(corner.X + half, corner.Y, half + 60, 58), Ui.Night with { A = 0.72f * shown }, Ui.Night with { A = 0 });
        Vector2 crest = corner + new Vector2(30, 29);
        Ui.Paint.Diamond(this, crest, 24, Ui.Night with { A = 0.9f * shown });
        Ui.Paint.Diamond(this, crest, 24, Ui.AccentBright with { A = shown }, 1.5f);
        Ui.Glyphs.Draw(this, Ui.Glyphs.Of(kind.Kind), crest, 10, Ui.Ink with { A = shown });
        string name = client.Roster.TryGetValue(target.Id, out RosterName entry) ? entry.Name : "";
        float left = corner.X + 66;
        Ui.Paint.Text(this, Ui.Strong, name, new Vector2(left, corner.Y + 25), 19, Ui.Ink with { A = shown });
        Ui.Paint.Text(this, Ui.Caps, kind.Name.ToUpperInvariant(), new Vector2(plate.End.X - 8, corner.Y + 24), 12, Ui.Lantern with { A = 0.9f * shown }, HorizontalAlignment.Right);
        float share = Math.Clamp(state.Health / kind.Health, 0, 1);
        Ui.Paint.Gauge(this, new Rect2(left, corner.Y + 36, width - 74, 9), share, Moment.Trailing(target.Id), share <= 0.25f ? Ui.Ember : Ui.Blood, shown);
        float place = left + Ui.Paint.Width(Ui.Strong, name, 19) + 12;

        foreach ((StatusKind status, int until) in ((StatusKind, int)[])[(StatusKind.Rage, state.RageUntil), (StatusKind.Haste, state.HasteUntil), (StatusKind.Aegis, state.AegisUntil), (StatusKind.Regeneration, state.RegenerationUntil), (StatusKind.Burn, state.BurnUntil), (StatusKind.Chill, state.ChillUntil)])
        {
            if (until > Moment.Tick)
            {
                Ui.Glyphs.Draw(this, Ui.Glyphs.Of(status), new Vector2(place + 8, corner.Y + 19), 7, (status is StatusKind.Burn or StatusKind.Chill ? Ui.AccentBright : Ui.Lantern) with { A = shown });
                place += 22;
            }
        }
    }
}
