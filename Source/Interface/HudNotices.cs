namespace Markwardt.CombatSim;

/// <summary>
/// The words that come and go around the middle of the screen: that the player fell and when it returns, that an enemy fell to
/// the player, and what to press when a moment asks for it.
/// </summary>
/// <param name="ui">The look.</param>
/// <param name="moment">What all parts share.</param>
internal sealed partial class HudNotices(UiKit ui, HudMoment moment) : HudPart(ui, moment)
{
    private readonly float hailTime = 2.6f;
    private string hailed = "";
    private double hailedAt = -10;
    private float fallen;

    /// <summary>Who killed the player last, or nothing.</summary>
    public string Killer { get; set; } = "";

    /// <summary>The part of the screen the words about the player's fall stand on, which is empty while the player lives.</summary>
    public Rect2 Cover => Moment.Own is { IsAlive: false } ? new Rect2((Size.X / 2) - 210, MathF.Round(Size.Y * 0.3f) - 70, 420, 200) : new Rect2();

    /// <summary>Tells the player that an enemy fell to it.</summary>
    /// <param name="victim">The enemy's name.</param>
    public void Hail(string victim)
    {
        hailed = victim;
        hailedAt = Moment.Time;
    }

    /// <inheritdoc />
    public override void Advance()
        => fallen = Moment.Own is { IsAlive: false } ? fallen + Moment.Delta : 0;

    /// <inheritdoc />
    public override void _Draw()
    {
        DrawHail();

        if (Moment.Own is not { } own)
        {
            return;
        }

        if (!own.IsAlive)
        {
            DrawFall(own);
        }
        else if (own.Action == FighterAction.Grabbed && Moment.Tick - own.ActionTick <= 16)
        {
            DrawPrompt(Moment.Key(ActionKeys.Grab), "BREAK FREE", Ui.AccentBright);
        }
        else if (Moment.Tick < own.RiposteUntil)
        {
            DrawPrompt("", "RIPOSTE", Ui.Lantern);
        }
    }

    private void DrawHail()
    {
        float age = (float)(Moment.Time - hailedAt);

        if (age > hailTime)
        {
            return;
        }

        float strength = Math.Clamp((hailTime - age) * 2, 0, 1) * Math.Clamp(age * 8, 0, 1);
        float rise = 10 * MathF.Max(0, 1 - (age * 5));
        Vector2 middle = new(Size.X / 2, 150 + rise);
        Ui.Paint.Glow(this, middle + new Vector2(0, 6), new Vector2(260, 62), Ui.Night with { A = 0.6f * strength }, Ui.Night with { A = 0 });
        float label = Ui.Paint.Width(Ui.Caps, "VANQUISHED", 13);
        Ui.Paint.Diamond(this, new Vector2(middle.X - (label / 2) - 14, middle.Y - 8), 4, Ui.AccentBright with { A = strength });
        Ui.Paint.Diamond(this, new Vector2(middle.X + (label / 2) + 14, middle.Y - 8), 4, Ui.AccentBright with { A = strength });
        Ui.Paint.Text(this, Ui.Caps, "VANQUISHED", new Vector2(middle.X, middle.Y - 3), 13, Ui.Lantern with { A = strength }, HorizontalAlignment.Center);
        Ui.Paint.Text(this, Ui.Strong, hailed, new Vector2(middle.X, middle.Y + 24), 23, Ui.Ink with { A = strength }, HorizontalAlignment.Center);
    }

    private void DrawFall(FighterState own)
    {
        float strength = Math.Clamp(fallen * 2.2f, 0, 1);
        float left = MathF.Max(0, (own.ActionEnd - Moment.Tick) / (float)SimTime.TicksPerSecond);
        Vector2 middle = new(Size.X / 2, MathF.Round(Size.Y * 0.3f));
        Ui.Paint.Glow(this, middle + new Vector2(0, 32), new Vector2(MathF.Min(Size.X * 0.3f, 460), 170), Ui.Night with { A = 0.72f * strength }, Ui.Night with { A = 0 });
        Ui.Paint.Text(this, Ui.Title, Killer.Length > 0 ? "SLAIN" : "YOU FELL", middle, 58, Ui.AccentBright with { A = strength }, HorizontalAlignment.Center, 6);

        if (Killer.Length > 0)
        {
            Ui.Paint.Text(this, Ui.Strong, $"by {Killer}", middle + new Vector2(0, 34), 22, Ui.Ink with { A = strength }, HorizontalAlignment.Center);
        }

        DrawRect(new Rect2(middle.X - 46, middle.Y + 50, 92, 2), Ui.Accent with { A = strength });
        Ui.Paint.Text(this, Ui.Body, $"You return in {left:0.0}", middle + new Vector2(0, 82), 19, Ui.Ink with { A = 0.85f * strength }, HorizontalAlignment.Center);
        string key = Moment.Key(ActionKeys.Menu);
        string words = "Change fighter";
        float keyWidth = MathF.Max(22, Ui.Paint.Width(Ui.Strong, key, 13) + 12);
        float whole = keyWidth + 8 + Ui.Paint.Width(Ui.Body, words, 15);
        Cap(key, new Vector2(middle.X - (whole / 2) + (keyWidth / 2), middle.Y + 106), strength);
        Ui.Paint.Text(this, Ui.Body, words, new Vector2(middle.X - (whole / 2) + keyWidth + 8, middle.Y + 111), 15, Ui.Dim with { A = strength });
    }

    private void DrawPrompt(string key, string words, Color tone)
    {
        float beat = 0.5f + (0.5f * MathF.Sin((float)Moment.Time * 11));
        Vector2 middle = new(Size.X / 2, MathF.Round(Size.Y * 0.67f));
        float textWidth = Ui.Paint.Width(Ui.Display, words, 28);
        float keyWidth = key.Length > 0 ? MathF.Max(26, Ui.Paint.Width(Ui.Strong, key, 16) + 12) + 12 : 0;
        float start = middle.X - ((textWidth + keyWidth) / 2);

        if (key.Length > 0)
        {
            Cap(key, new Vector2(start + ((keyWidth - 12) / 2), middle.Y - 10), 1, 16);
        }

        Ui.Paint.Text(this, Ui.Display, words, new Vector2(start + keyWidth, middle.Y), 28, tone.Lerp(Colors.White, beat * 0.45f), HorizontalAlignment.Left, 6);
        DrawRect(new Rect2(middle.X - 40, middle.Y + 12, 80, 2), tone with { A = 0.5f + (0.5f * beat) });
    }
}
