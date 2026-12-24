namespace Markwardt.CombatSim;

/// <summary>Paints the small pictures the theme needs, such as the handle of a slider, so that no picture files are needed.</summary>
internal sealed class UiIcons
{
    private readonly int samples = 4;

    /// <summary>Paints a square standing on its corner.</summary>
    /// <param name="size">The width and height in pixels.</param>
    /// <param name="fill">The color inside.</param>
    /// <param name="rim">The color of the edge, or null for none.</param>
    /// <returns>The picture.</returns>
    public ImageTexture Diamond(int size, Color fill, Color? rim = null)
    {
        float half = size / 2f;
        return Paint(size, size, point =>
        {
            float distance = MathF.Abs(point.X - half) + MathF.Abs(point.Y - half);
            return distance > half - 0.5f ? Colors.Transparent
                : rim is { } edge && distance > half - 2.5f ? edge
                : fill;
        });
    }

    /// <summary>Paints the box of a check box.</summary>
    /// <param name="size">The width and height in pixels.</param>
    /// <param name="line">The color of the frame.</param>
    /// <param name="mark">The color of the mark inside, or null for an empty box.</param>
    /// <returns>The picture.</returns>
    public ImageTexture Check(int size, Color line, Color? mark)
    {
        float half = size / 2f;
        return Paint(size, size, point =>
        {
            float box = MathF.Max(MathF.Abs(point.X - half), MathF.Abs(point.Y - half));
            float diamond = MathF.Abs(point.X - half) + MathF.Abs(point.Y - half);
            return box > half - 1 ? Colors.Transparent
                : box > half - 2.5f ? line
                : mark is { } inside && diamond < half - 4 ? inside
                : new Color(0, 0, 0, 0.35f);
        });
    }

    /// <summary>Paints a switch.</summary>
    /// <param name="isOn">Whether it is switched on.</param>
    /// <param name="line">The color of its frame.</param>
    /// <param name="knob">The color of the part that moves.</param>
    /// <returns>The picture.</returns>
    public ImageTexture Toggle(bool isOn, Color line, Color knob)
    {
        int width = 46;
        int height = 22;
        Vector2 middle = new(isOn ? width - 11 : 11, height / 2f);
        return Paint(width, height, point =>
        {
            float box = MathF.Max(MathF.Abs(point.X - (width / 2f)) - ((width / 2f) - 1), MathF.Abs(point.Y - (height / 2f)) - ((height / 2f) - 1));
            float diamond = MathF.Abs(point.X - middle.X) + MathF.Abs(point.Y - middle.Y);
            return box > 0 ? Colors.Transparent
                : diamond < 7 ? knob
                : box > -1.5f ? line
                : isOn && point.X < middle.X ? knob with { A = 0.28f }
                : new Color(0, 0, 0, 0.35f);
        });
    }

    /// <summary>Paints an arrowhead.</summary>
    /// <param name="size">The width in pixels.</param>
    /// <param name="isUp">Whether it points up rather than down.</param>
    /// <param name="color">Its color.</param>
    /// <returns>The picture.</returns>
    public ImageTexture Chevron(int size, bool isUp, Color color)
    {
        int height = (size / 2) + 3;
        float half = size / 2f;
        return Paint(size, height, point =>
        {
            float y = isUp ? height - point.Y : point.Y;
            float edge = MathF.Abs((half - MathF.Abs(point.X - half)) - (y - 1.5f));
            return edge < 1.1f && MathF.Abs(point.X - half) < half - 1 ? color : Colors.Transparent;
        });
    }

    /// <summary>Paints a plain block, such as the mark on the scale of a slider.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="color">Its color.</param>
    /// <returns>The picture.</returns>
    public ImageTexture Block(int width, int height, Color color)
        => Paint(width, height, _ => color);

    // Every pixel is the average of a grid of points inside it, which smooths the edges.
    private ImageTexture Paint(int width, int height, Func<Vector2, Color> shade)
    {
        Image image = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
        float weight = 1f / (samples * samples);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float red = 0;
                float green = 0;
                float blue = 0;
                float alpha = 0;

                for (int part = 0; part < samples * samples; part++)
                {
                    Color color = shade(new Vector2(x + (((part % samples) + 0.5f) / samples), y + (((part / samples) + 0.5f) / samples)));
                    red += color.R * color.A;
                    green += color.G * color.A;
                    blue += color.B * color.A;
                    alpha += color.A;
                }

                image.SetPixel(x, y, alpha <= 0 ? Colors.Transparent : new Color(red / alpha, green / alpha, blue / alpha, alpha * weight));
            }
        }

        return ImageTexture.CreateFromImage(image);
    }
}
