namespace Markwardt.CombatSim;

/// <summary>
/// The flat box with a thin frame that the theme draws controls on. Unlike the engine's own it draws every line of the frame a
/// whole number of screen pixels wide: a window smaller than the layout scales everything down, and a line that comes out
/// thinner than a pixel is lost wherever it falls between two of them.
/// </summary>
internal sealed partial class FrameBox : StyleBox
{
    /// <summary>The color inside the frame. Nothing is filled when it is see-through.</summary>
    public Color Fill { get; set; } = Colors.Transparent;

    /// <summary>The color of the frame.</summary>
    public Color Edge { get; set; } = Colors.Transparent;

    /// <summary>How wide the frame is on the left, in units of the layout.</summary>
    public float Left { get; set; }

    /// <summary>How wide the frame is at the top, in units of the layout.</summary>
    public float Top { get; set; }

    /// <summary>How wide the frame is on the right, in units of the layout.</summary>
    public float Right { get; set; }

    /// <summary>How wide the frame is at the bottom, in units of the layout.</summary>
    public float Bottom { get; set; }

    /// <summary>How far the box reaches beyond the control it is drawn for.</summary>
    public float Reach { get; set; }

    /// <summary>Gives the box a frame of the same width on every side.</summary>
    /// <param name="color">The color of the frame.</param>
    /// <param name="width">How wide it is, in units of the layout.</param>
    public void Surround(Color color, float width = 1)
    {
        Edge = color;
        Left = width;
        Top = width;
        Right = width;
        Bottom = width;
    }

    /// <inheritdoc />
    public override void _Draw(Rid toCanvasItem, Rect2 rect)
    {
        float scale = Engine.GetMainLoop() is SceneTree tree ? tree.Root.GetFinalTransform().X.Length() : 1;
        Rect2 box = rect.Grow(Reach);
        float left = Whole(Left, scale);
        float top = Whole(Top, scale);
        float right = Whole(Right, scale);
        float bottom = Whole(Bottom, scale);
        Vector2 room = new(MathF.Max(0, box.Size.X - left - right), MathF.Max(0, box.Size.Y - top - bottom));
        Rect2 inside = new(box.Position + new Vector2(left, top), room);

        if (Fill.A > 0 && inside.HasArea())
        {
            RenderingServer.CanvasItemAddRect(toCanvasItem, inside, Fill);
        }

        if (Edge.A > 0)
        {
            Line(toCanvasItem, new Rect2(box.Position, new Vector2(box.Size.X, top)));
            Line(toCanvasItem, new Rect2(box.Position.X, inside.End.Y, box.Size.X, bottom));
            Line(toCanvasItem, new Rect2(box.Position.X, inside.Position.Y, left, inside.Size.Y));
            Line(toCanvasItem, new Rect2(inside.End.X, inside.Position.Y, right, inside.Size.Y));
        }
    }

    private void Line(Rid item, Rect2 strip)
    {
        if (strip.HasArea())
        {
            RenderingServer.CanvasItemAddRect(item, strip, Edge);
        }
    }

    private float Whole(float width, float scale)
        => width <= 0 || scale <= 0 ? MathF.Max(0, width) : MathF.Max(1, MathF.Round(width * scale)) / scale;
}
