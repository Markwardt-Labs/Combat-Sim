namespace Markwardt.CombatSim;

/// <summary>One number of a class as a named bar, so that classes can be compared at a glance.</summary>
/// <param name="ui">The look.</param>
/// <param name="name">What the number is.</param>
/// <param name="color">The color of the bar.</param>
internal sealed partial class StatLine(UiKit ui, string name, Color color) : Control
{
    private readonly string title = name.ToUpperInvariant();
    private string value = "";
    private float share;

    /// <summary>Sets the number.</summary>
    /// <param name="amount">The number.</param>
    /// <param name="low">The number an empty bar stands for.</param>
    /// <param name="high">The number a full bar stands for.</param>
    /// <param name="format">How the number is written.</param>
    public void Measure(float amount, float low, float high, string format = "0")
    {
        value = amount.ToString(format);
        share = Math.Clamp((amount - low) / MathF.Max(0.001f, high - low), 0, 1);
        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(0, 24);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        float middle = Size.Y / 2;
        Rect2 bed = new(104, middle - 3, Size.X - 104 - 56, 6);
        DrawString(ui.Caps, new Vector2(0, middle + 5), title, HorizontalAlignment.Left, -1, 13, ui.Dim);
        DrawRect(bed, ui.Line with { A = 0.16f });
        DrawRect(new Rect2(bed.Position, new Vector2(bed.Size.X * share, bed.Size.Y)), color);
        DrawRect(new Rect2(bed.Position, new Vector2(bed.Size.X * share, 2)), color.Lightened(0.3f));
        DrawString(ui.Strong, new Vector2(Size.X - 52, middle + 6), value, HorizontalAlignment.Right, 52, 17, ui.Ink);
    }
}
