namespace Markwardt.CombatSim;

/// <summary>
/// The player's own gauges in the bottom left corner: the crest of the class, health with what was just lost, stamina and mana,
/// and above them whatever lasts on the fighter, with a word about it when it begins.
/// </summary>
/// <param name="ui">The look.</param>
/// <param name="moment">What all parts share.</param>
/// <param name="content">The game content.</param>
internal sealed partial class HudVitals(UiKit ui, HudMoment moment, IGameContent content) : HudPart(ui, moment)
{
    private readonly Lore lore = new();
    private readonly GaugeTrail healthTrail = new();
    private readonly GaugeTrail staminaTrail = new();
    private readonly GaugeTrail manaTrail = new();
    private readonly Dictionary<StatusKind, int> longest = [];
    private readonly List<(StatusKind Kind, int Left)> lasting = [];
    private readonly float gaugeWidth = 380;
    private readonly double wordTime = 3.2;
    private StatusKind told;
    private double toldAt = -10;
    private float health = 1;
    private float pain;

    /// <inheritdoc />
    public override void Advance()
    {
        if (Moment.Own is not { } own)
        {
            return;
        }

        ClassDefinition kind = content.Classes[(int)own.Class];
        float share = Math.Clamp(own.Health / kind.Health, 0, 1);
        pain = share < health - 0.001f ? 1 : MathF.Max(0, pain - (Moment.Delta * 3));
        health = share;
        healthTrail.Follow(share, Moment.Delta);
        staminaTrail.Follow(Math.Clamp(own.Stamina / kind.Stamina, 0, 1), Moment.Delta);
        manaTrail.Follow(kind.Mana > 0 ? Math.Clamp(own.Mana / kind.Mana, 0, 1) : 0, Moment.Delta);
        Gather(own);
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        if (Moment.Own is not { } own)
        {
            return;
        }

        ClassDefinition kind = content.Classes[(int)own.Class];
        float bottom = Size.Y - 40;
        float left = 136;
        bool isLow = own.IsAlive && health < 0.25f;
        float beat = 0.5f + (0.5f * MathF.Sin((float)Moment.Time * 5.5f));
        DrawCrest(new Vector2(80, bottom - 42), kind);
        Ui.Paint.Text(this, Ui.Display, kind.Name.ToUpperInvariant(), new Vector2(left, bottom - 68), 17, Ui.Ink);
        string most = $" / {kind.Health:0}";
        float mostWidth = Ui.Paint.Width(Ui.Body, most, 14);
        Ui.Paint.Text(this, Ui.Body, most, new Vector2(left + gaugeWidth - mostWidth, bottom - 67), 14, Ui.Dim);
        Ui.Paint.Text(this, Ui.Strong, $"{MathF.Max(0, MathF.Ceiling(own.Health)):0}", new Vector2(left + gaugeWidth - mostWidth, bottom - 67), 19, isLow ? Ui.AccentBright.Lerp(Colors.White, beat * 0.5f) : Ui.Ink, HorizontalAlignment.Right);
        Rect2 gauge = new(left, bottom - 58, gaugeWidth, 14);
        Ui.Paint.Gauge(this, gauge, health, healthTrail.Share, isLow ? Ui.Blood.Lerp(Ui.AccentBright, beat) : Ui.Blood);

        for (int quarter = 1; quarter < 4; quarter++)
        {
            DrawRect(new Rect2(gauge.Position.X + (gaugeWidth * quarter / 4), gauge.Position.Y, Ui.Paint.Hair(this), gauge.Size.Y), Ui.Night with { A = 0.45f });
        }

        Ui.Paint.Gauge(this, new Rect2(left, bottom - 32, 300, 7), own.Stamina / kind.Stamina, staminaTrail.Share, Ui.Moss);
        Ui.Paint.Text(this, Ui.Body, $"{MathF.Max(0, own.Stamina):0}", new Vector2(left + 312, bottom - 24), 13, Ui.Dim);

        if (kind.Mana > 0)
        {
            Ui.Paint.Gauge(this, new Rect2(left, bottom - 17, 300, 7), own.Mana / kind.Mana, manaTrail.Share, Ui.Tide);
            Ui.Paint.Text(this, Ui.Body, $"{MathF.Max(0, own.Mana):0}", new Vector2(left + 312, bottom - 9), 13, Ui.Dim);
        }

        DrawLasting(new Vector2(left, bottom - 126));
    }

    private void DrawCrest(Vector2 middle, ClassDefinition kind)
    {
        Ui.Paint.Diamond(this, middle, 43, Ui.Night with { A = 0.82f });
        Ui.Paint.Diamond(this, middle, 43, Ui.Line.Lerp(Ui.AccentBright, pain) with { A = 0.5f + (0.5f * pain) }, 1.5f);
        Ui.Paint.Diamond(this, middle, 36, Ui.Lantern with { A = 0.3f }, 1);
        Ui.Glyphs.Draw(this, Ui.Glyphs.Of(kind.Kind), middle, 17, Ui.Ink.Lerp(Ui.AccentBright, pain));
    }

    // Collects what lasts on the fighter and how long each has left, and notes when something new begins.
    private void Gather(FighterState own)
    {
        lasting.Clear();
        (StatusKind Kind, int Until)[] all =
        [
            (StatusKind.None, own.SafeUntil),
            (StatusKind.Rage, own.RageUntil),
            (StatusKind.Haste, own.HasteUntil),
            (StatusKind.Aegis, own.AegisUntil),
            (StatusKind.Regeneration, own.RegenerationUntil),
            (StatusKind.Burn, own.BurnUntil),
            (StatusKind.Chill, own.ChillUntil)
        ];

        foreach ((StatusKind kind, int until) in all)
        {
            int left = own.IsAlive ? until - Moment.Tick : 0;

            // The short moments nothing connects in, as when getting up, are no news.
            if (left <= 0 || (kind == StatusKind.None && left < 30 && !longest.ContainsKey(kind)))
            {
                longest.Remove(kind);
                continue;
            }

            if (!longest.TryGetValue(kind, out int most))
            {
                told = kind;
                toldAt = Moment.Time;
            }

            longest[kind] = Math.Max(most, left);
            lasting.Add((kind, left));
        }
    }

    private void DrawLasting(Vector2 corner)
    {
        float place = corner.X;

        foreach ((StatusKind kind, int left) in lasting)
        {
            bool isHarm = kind is StatusKind.Burn or StatusKind.Chill;
            Color tone = isHarm ? Ui.AccentBright : kind == StatusKind.None ? Ui.Ink : Ui.Lantern;
            float gone = 1 - (left / (float)Math.Max(1, longest.GetValueOrDefault(kind, left)));
            Badge(kind == StatusKind.None ? UiGlyph.Ward : Ui.Glyphs.Of(kind), new Vector2(place, corner.Y), 28, tone, gone);
            Ui.Paint.Text(this, Ui.Strong, $"{left / (float)SimTime.TicksPerSecond:0.0}", new Vector2(place + 34, corner.Y + 19), 14, tone);
            place += 72;
        }

        float age = (float)(Moment.Time - toldAt);

        if (age < wordTime && lasting.Any(entry => entry.Kind == told))
        {
            float strength = Math.Clamp((float)(wordTime - age) * 2, 0, 1) * Math.Clamp(age * 6, 0, 1);
            bool isHarm = told is StatusKind.Burn or StatusKind.Chill;
            string name = told == StatusKind.None ? "WARDED" : lore.Name(told).ToUpperInvariant();
            string about = told == StatusKind.None ? "Nothing touches you for a moment" : lore.About(told);
            Ui.Paint.Text(this, Ui.Caps, name, new Vector2(corner.X, corner.Y - 12), 13, (isHarm ? Ui.AccentBright : Ui.Lantern) with { A = strength });
            Ui.Paint.Text(this, Ui.Body, about, new Vector2(corner.X + Ui.Paint.Width(Ui.Caps, name, 13) + 10, corner.Y - 12), 14, Ui.Ink with { A = 0.8f * strength });
        }
    }
}
