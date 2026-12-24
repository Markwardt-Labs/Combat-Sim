namespace Markwardt.CombatSim;

/// <summary>Draws the parts the interface paints by itself: text that reads over the fight, gauges, plates and shades.</summary>
/// <param name="edge">The color around text and under gauges.</param>
/// <param name="line">The color of thin lines.</param>
internal sealed class UiPainter(Color edge, Color line)
{
    private readonly int vignetteSteps = 48;

    /// <summary>Measures a line of text.</summary>
    /// <param name="font">The font.</param>
    /// <param name="text">The text.</param>
    /// <param name="size">The size of the font.</param>
    /// <returns>Its width.</returns>
    public float Width(Font font, string text, int size)
        => font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;

    /// <summary>Writes a line of text with a dark edge around it, so that it reads over anything.</summary>
    /// <param name="canvas">The item to draw on.</param>
    /// <param name="font">The font.</param>
    /// <param name="text">The text.</param>
    /// <param name="place">Where its baseline starts, is centered or ends, by the alignment.</param>
    /// <param name="size">The size of the font.</param>
    /// <param name="color">The color.</param>
    /// <param name="alignment">Which part of the text the place is.</param>
    /// <param name="rim">The width of the dark edge, or zero for none.</param>
    public void Text(CanvasItem canvas, Font font, string text, Vector2 place, int size, Color color, HorizontalAlignment alignment = HorizontalAlignment.Left, int rim = 4)
    {
        if (text.Length == 0 || color.A <= 0.004f)
        {
            return;
        }

        float shift = alignment switch
        {
            HorizontalAlignment.Center => Width(font, text, size) / 2,
            HorizontalAlignment.Right => Width(font, text, size),
            _ => 0
        };
        Vector2 start = (place - new Vector2(shift, 0)).Round();

        if (rim > 0)
        {
            canvas.DrawStringOutline(font, start, text, HorizontalAlignment.Left, -1, size, rim, edge with { A = color.A * color.A * 0.8f });
        }

        canvas.DrawString(font, start, text, HorizontalAlignment.Left, -1, size, color);
    }

    /// <summary>Writes a line of text around a point, centered both ways.</summary>
    /// <param name="canvas">The item to draw on.</param>
    /// <param name="font">The font.</param>
    /// <param name="text">The text.</param>
    /// <param name="middle">The middle of the text.</param>
    /// <param name="size">The size of the font.</param>
    /// <param name="color">The color.</param>
    /// <param name="rim">The width of the dark edge, or zero for none.</param>
    public void Centered(CanvasItem canvas, Font font, string text, Vector2 middle, int size, Color color, int rim = 4)
        => Text(canvas, font, text, middle + new Vector2(0, (font.GetAscent(size) - font.GetDescent(size)) / 2), size, color, HorizontalAlignment.Center, rim);

    /// <summary>Finds the largest size at which a line of text is no wider than the room it has.</summary>
    /// <param name="font">The font.</param>
    /// <param name="text">The text.</param>
    /// <param name="size">The size it should have.</param>
    /// <param name="room">The width it may take.</param>
    /// <param name="least">The smallest size that still reads.</param>
    /// <returns>The size to write it at.</returns>
    public int Fit(Font font, string text, int size, float room, int least = 10)
    {
        int fitting = size;

        while (fitting > least && Width(font, text, fitting) > room)
        {
            fitting--;
        }

        return fitting;
    }

    /// <summary>
    /// Tells how wide a thin line has to be drawn to come out a whole number of screen pixels wide. In a window smaller than
    /// the layout, a line of one unit is thinner than a pixel and is lost wherever it falls between two of them.
    /// </summary>
    /// <param name="canvas">The item to draw on.</param>
    /// <param name="width">How wide the line is meant to be, in units of the layout.</param>
    /// <returns>The width to draw it with.</returns>
    public float Hair(CanvasItem canvas, float width = 1)
    {
        float scale = (canvas.GetViewportTransform() * canvas.GetGlobalTransform()).X.Length();
        return scale > 0 ? MathF.Max(1, MathF.Round(width * scale)) / scale : width;
    }

    /// <summary>Draws a frame one pixel wide.</summary>
    /// <param name="canvas">The item to draw on.</param>
    /// <param name="rect">The outer edge of the frame.</param>
    /// <param name="color">The color.</param>
    public void Frame(CanvasItem canvas, Rect2 rect, Color color)
    {
        float hair = Hair(canvas);
        canvas.DrawRect(new Rect2(rect.Position, new Vector2(rect.Size.X, hair)), color);
        canvas.DrawRect(new Rect2(rect.Position + new Vector2(0, rect.Size.Y - hair), new Vector2(rect.Size.X, hair)), color);
        canvas.DrawRect(new Rect2(rect.Position + new Vector2(0, hair), new Vector2(hair, rect.Size.Y - (2 * hair))), color);
        canvas.DrawRect(new Rect2(rect.Position + new Vector2(rect.Size.X - hair, hair), new Vector2(hair, rect.Size.Y - (2 * hair))), color);
    }

    /// <summary>Draws a dark plate with a thin frame.</summary>
    /// <param name="canvas">The item to draw on.</param>
    /// <param name="rect">Where.</param>
    /// <param name="fill">The color inside.</param>
    /// <param name="frame">The color of the frame, or null for the usual thin line.</param>
    public void Plate(CanvasItem canvas, Rect2 rect, Color fill, Color? frame = null)
    {
        canvas.DrawRect(rect, fill);
        Frame(canvas, rect, frame ?? line);
    }

    /// <summary>Marks the corners of a rectangle with short lines.</summary>
    /// <param name="canvas">The item to draw on.</param>
    /// <param name="rect">The rectangle.</param>
    /// <param name="length">How long each line is.</param>
    /// <param name="color">The color.</param>
    /// <param name="width">How wide each line is.</param>
    public void Corners(CanvasItem canvas, Rect2 rect, float length, Color color, float width = 1)
    {
        width = Hair(canvas, width);

        foreach ((float x, float y) in ((float, float)[])[(0, 0), (1, 0), (0, 1), (1, 1)])
        {
            Vector2 corner = rect.Position + new Vector2(x * (rect.Size.X - width), y * (rect.Size.Y - width));
            canvas.DrawRect(new Rect2(corner + new Vector2(x > 0 ? width - length : 0, 0), new Vector2(length, width)), color);
            canvas.DrawRect(new Rect2(corner + new Vector2(0, y > 0 ? width - length : 0), new Vector2(width, length)), color);
        }
    }

    /// <summary>Draws a gauge: a dark bed, what is left in color, and what was just lost in a pale one.</summary>
    /// <param name="canvas">The item to draw on.</param>
    /// <param name="rect">Where the filling goes.</param>
    /// <param name="share">How full it is, from 0 to 1.</param>
    /// <param name="trailing">How full it was a moment ago, from 0 to 1.</param>
    /// <param name="color">The color of the filling.</param>
    /// <param name="strength">How opaque the whole gauge is.</param>
    public void Gauge(CanvasItem canvas, Rect2 rect, float share, float trailing, Color color, float strength = 1)
    {
        float full = Math.Clamp(share, 0, 1) * rect.Size.X;
        float before = Math.Clamp(trailing, 0, 1) * rect.Size.X;
        canvas.DrawRect(rect.Grow(2), edge with { A = 0.62f * strength });
        Frame(canvas, rect.Grow(2), line with { A = line.A * 1.3f * strength });

        if (before > full)
        {
            canvas.DrawRect(new Rect2(rect.Position + new Vector2(full, 0), new Vector2(before - full, rect.Size.Y)), new Color(0.96f, 0.84f, 0.66f, 0.85f * strength));
        }

        if (full > 0)
        {
            canvas.DrawRect(new Rect2(rect.Position, new Vector2(full, rect.Size.Y)), color with { A = color.A * strength });
            canvas.DrawRect(new Rect2(rect.Position, new Vector2(full, MathF.Max(1, MathF.Round(rect.Size.Y * 0.3f)))), color.Lightened(0.3f) with { A = 0.55f * strength });
            canvas.DrawRect(new Rect2(rect.Position + new Vector2(MathF.Max(0, full - 1), 0), new Vector2(1, rect.Size.Y)), color.Lightened(0.55f) with { A = 0.9f * strength });
        }
    }

    /// <summary>Draws a square on its corner.</summary>
    /// <param name="canvas">The item to draw on.</param>
    /// <param name="center">Its middle.</param>
    /// <param name="radius">From the middle to a corner.</param>
    /// <param name="color">The color.</param>
    /// <param name="width">The width of its outline, or zero to fill it.</param>
    public void Diamond(CanvasItem canvas, Vector2 center, float radius, Color color, float width = 0)
    {
        Vector2[] corners = [center + new Vector2(0, -radius), center + new Vector2(radius, 0), center + new Vector2(0, radius), center + new Vector2(-radius, 0), center + new Vector2(0, -radius)];

        if (width > 0)
        {
            canvas.DrawPolyline(corners, color, width, true);
        }
        else
        {
            canvas.DrawColoredPolygon(corners[..4], color);
        }
    }

    /// <summary>Covers part of a square as the hand of a clock sweeps it, from the top and clockwise.</summary>
    /// <param name="canvas">The item to draw on.</param>
    /// <param name="rect">The square.</param>
    /// <param name="share">The share that is covered, from 0 to 1.</param>
    /// <param name="color">The color.</param>
    public void Sweep(CanvasItem canvas, Rect2 rect, float share, Color color)
    {
        if (share <= 0.001f)
        {
            return;
        }

        if (share >= 0.999f)
        {
            canvas.DrawRect(rect, color);
            return;
        }

        Vector2 middle = rect.GetCenter();
        float turn = (1 - share) * MathF.Tau;
        Vector2 before = Rim(rect, turn);

        // What is left of the wait is the part the hand has yet to pass, so the cover shrinks as the hand goes around.
        for (float angle = MathF.Ceiling((turn / (MathF.PI / 4)) + 0.001f) * (MathF.PI / 4); angle <= MathF.Tau + 0.001f; angle += MathF.PI / 4)
        {
            Vector2 next = Rim(rect, angle);
            canvas.DrawColoredPolygon([middle, before, next], color);
            before = next;
        }
    }

    /// <summary>Fills a rectangle with a color that changes from one side to the other.</summary>
    /// <param name="canvas">The item to draw on.</param>
    /// <param name="rect">The rectangle.</param>
    /// <param name="from">The color at the left or top.</param>
    /// <param name="to">The color at the right or bottom.</param>
    /// <param name="isVertical">Whether it changes from top to bottom rather than from left to right.</param>
    public void Fade(CanvasItem canvas, Rect2 rect, Color from, Color to, bool isVertical = false)
        => canvas.DrawPolygon(
            [rect.Position, rect.Position + new Vector2(rect.Size.X, 0), rect.End, rect.Position + new Vector2(0, rect.Size.Y)],
            isVertical ? [from, from, to, to] : [from, to, to, from]);

    /// <summary>Draws a soft round patch that fades from its middle to its edge.</summary>
    /// <param name="canvas">The item to draw on.</param>
    /// <param name="center">Its middle.</param>
    /// <param name="reach">Half its width and half its height.</param>
    /// <param name="inside">The color in the middle.</param>
    /// <param name="outside">The color at the edge.</param>
    public void Glow(CanvasItem canvas, Vector2 center, Vector2 reach, Color inside, Color outside)
    {
        Vector2[] points = new Vector2[vignetteSteps + 1];
        Color[] colors = new Color[vignetteSteps + 1];
        int[] indices = new int[vignetteSteps * 3];
        points[0] = center;
        colors[0] = inside;

        for (int step = 0; step < vignetteSteps; step++)
        {
            float angle = step * MathF.Tau / vignetteSteps;
            points[step + 1] = center + (new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * reach);
            colors[step + 1] = outside;
            indices[step * 3] = 0;
            indices[(step * 3) + 1] = step + 1;
            indices[(step * 3) + 2] = ((step + 1) % vignetteSteps) + 1;
        }

        RenderingServer.CanvasItemAddTriangleArray(canvas.GetCanvasItem(), indices, points, colors);
    }

    /// <summary>Darkens or tints the edges of an area, leaving its middle clear.</summary>
    /// <param name="canvas">The item to draw on.</param>
    /// <param name="size">The size of the area, which starts at the origin.</param>
    /// <param name="color">The color at the very corners.</param>
    /// <param name="clear">How far from the middle the tint begins, as a share of the way to the edge.</param>
    public void Vignette(CanvasItem canvas, Vector2 size, Color color, float clear = 0.55f)
    {
        if (color.A <= 0.004f)
        {
            return;
        }

        (float Reach, float Strength)[] rings = [(clear, 0), (Mathf.Lerp(clear, 1.45f, 0.5f), 0.38f), (1.45f, 1)];
        Vector2[] points = new Vector2[rings.Length * vignetteSteps];
        Color[] colors = new Color[points.Length];
        List<int> indices = [];

        for (int ring = 0; ring < rings.Length; ring++)
        {
            for (int step = 0; step < vignetteSteps; step++)
            {
                float angle = step * MathF.Tau / vignetteSteps;
                points[(ring * vignetteSteps) + step] = (size / 2) + (new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * size / 2 * rings[ring].Reach);
                colors[(ring * vignetteSteps) + step] = color with { A = color.A * rings[ring].Strength };

                if (ring > 0)
                {
                    int next = (step + 1) % vignetteSteps;
                    int inner = (ring - 1) * vignetteSteps;
                    int outer = ring * vignetteSteps;
                    indices.AddRange([inner + step, outer + step, outer + next, inner + step, outer + next, inner + next]);
                }
            }
        }

        RenderingServer.CanvasItemAddTriangleArray(canvas.GetCanvasItem(), [.. indices], points, colors);
    }

    // Where a ray from the middle of a square meets its edge. The angle starts at the top and grows clockwise.
    private Vector2 Rim(Rect2 rect, float angle)
    {
        Vector2 direction = new(MathF.Sin(angle), -MathF.Cos(angle));
        float reach = 1 / MathF.Max(MathF.Abs(direction.X), MathF.Abs(direction.Y));
        return rect.GetCenter() + (direction * reach * rect.Size / 2);
    }
}
