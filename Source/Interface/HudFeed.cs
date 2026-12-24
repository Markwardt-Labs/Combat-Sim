namespace Markwardt.CombatSim;

/// <summary>Lists in the top right corner who slew whom of late. What the player had a part in stands out.</summary>
/// <param name="ui">The look.</param>
/// <param name="moment">What all parts share.</param>
internal sealed partial class HudFeed(UiKit ui, HudMoment moment) : HudPart(ui, moment)
{
    private readonly List<(string Killer, string Victim, bool IsMine, bool IsMe, double Time)> kills = [];
    private readonly float lineTime = 8;
    private readonly int most = 5;

    /// <summary>Adds a death.</summary>
    /// <param name="killer">Who did it, or nothing when the victim fell by itself.</param>
    /// <param name="victim">Who died.</param>
    /// <param name="isMine">Whether the player did it.</param>
    /// <param name="isMe">Whether the player died.</param>
    public void Add(string killer, string victim, bool isMine, bool isMe)
    {
        kills.Add((killer, victim, isMine, isMe, Moment.Time));

        if (kills.Count > most)
        {
            kills.RemoveAt(0);
        }
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        float top = 26;

        foreach ((string killer, string victim, bool isMine, bool isMe, double born) in kills)
        {
            float age = (float)(Moment.Time - born);

            if (age > lineTime)
            {
                continue;
            }

            float strength = Math.Clamp((lineTime - age) / 1.5f, 0, 1);
            float entry = MathF.Max(0, 1 - (age * 5));
            float right = Size.X - 30 + (60 * entry * entry);
            float victimWidth = Ui.Paint.Width(Ui.Strong, victim, 16);
            float killerWidth = killer.Length > 0 ? Ui.Paint.Width(Ui.Strong, killer, 16) : 0;
            float total = victimWidth + killerWidth + 78;
            Ui.Paint.Fade(this, new Rect2(right - total - 30, top, total + 30, 28), Ui.Night with { A = 0 }, Ui.Night with { A = 0.66f * strength });

            if (isMine || isMe)
            {
                DrawRect(new Rect2(right, top, 3, 28), (isMine ? Ui.Lantern : Ui.AccentBright) with { A = strength });
            }

            Ui.Paint.Text(this, Ui.Strong, victim, new Vector2(right - 14, top + 20), 16, (isMe ? Ui.AccentBright : Ui.Ink) with { A = strength }, HorizontalAlignment.Right, 3);
            Ui.Glyphs.Draw(this, killer.Length > 0 ? UiGlyph.Sword : UiGlyph.Leap, new Vector2(right - 14 - victimWidth - 22, top + 14), 8, Ui.AccentBright with { A = strength });
            Ui.Paint.Text(this, Ui.Strong, killer, new Vector2(right - 14 - victimWidth - 44, top + 20), 16, (isMine ? Ui.Lantern : Ui.Ink) with { A = strength }, HorizontalAlignment.Right, 3);
            top += 32;
        }
    }
}
