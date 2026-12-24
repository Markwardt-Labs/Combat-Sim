namespace Markwardt.CombatSim;

/// <summary>
/// Keeps what was said and who came and went, above the player's gauges. Lines fade after a while, and come back for as long
/// as the player is writing.
/// </summary>
/// <param name="ui">The look.</param>
/// <param name="moment">What all parts share.</param>
internal sealed partial class HudChat(UiKit ui, HudMoment moment) : HudPart(ui, moment)
{
    private readonly List<(string Name, string Text, Color Color, double Time)> lines = [];
    private readonly float lineTime = 11;
    private readonly float width = 470;
    private readonly int most = 8;
    private readonly int size = 16;

    /// <summary>Whether the player is writing, which brings back the lines that have faded.</summary>
    public bool IsOpen { get; set; }

    /// <summary>Adds a line.</summary>
    /// <param name="name">Who said it, or nothing for a line that nobody said.</param>
    /// <param name="text">The line.</param>
    /// <param name="color">The color of a line that nobody said.</param>
    public void Add(string name, string text, Color color)
    {
        lines.Add((name, text, color, Moment.Time));

        if (lines.Count > most)
        {
            lines.RemoveAt(0);
        }
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        float bottom = Size.Y - (IsOpen ? 276 : 204);
        float left = 40;

        for (int index = lines.Count - 1; index >= 0 && bottom > Size.Y * 0.4f; index--)
        {
            (string name, string text, Color color, double born) = lines[index];
            float age = (float)(Moment.Time - born);
            float strength = IsOpen ? 1 : Math.Clamp((lineTime - age) / 1.5f, 0, 1);

            if (strength <= 0)
            {
                break;
            }

            string whole = name.Length > 0 ? $"{name}: {text}" : text;
            float height = Ui.Body.GetMultilineStringSize(whole, HorizontalAlignment.Left, width, size, 3).Y;
            Vector2 start = new(left, MathF.Round(bottom - height + Ui.Body.GetAscent(size)));
            Color ink = (name.Length > 0 ? Ui.Ink : color.Lerp(Ui.Ink, 0.25f)) with { A = strength };

            if (IsOpen)
            {
                Ui.Paint.Fade(this, new Rect2(left - 10, bottom - height - 2, width + 80, height + 4), Ui.Night with { A = 0.62f }, Ui.Night with { A = 0 });
            }
            DrawMultilineStringOutline(Ui.Body, start, whole, HorizontalAlignment.Left, width, size, 3, 4, Ui.Night with { A = 0.8f * strength * strength });
            DrawMultilineString(Ui.Body, start, whole, HorizontalAlignment.Left, width, size, 3, ink);

            // The name is written again over itself, in the color that sets it apart from what was said.
            if (name.Length > 0)
            {
                DrawString(Ui.Body, start, $"{name}:", HorizontalAlignment.Left, -1, size, Ui.Lantern with { A = strength });
            }

            bottom -= height + 4;
        }
    }
}
