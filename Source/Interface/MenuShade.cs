namespace Markwardt.CombatSim;

/// <summary>
/// Lies between the picture behind a menu and the menu itself: it darkens the side the words stand on and the edges, and hides
/// the picture entirely while there is none yet.
/// </summary>
/// <param name="ui">The look.</param>
internal sealed partial class MenuShade(UiKit ui) : Control
{
    private float cover = 1;
    private float depth;

    /// <summary>How much of the picture behind is hidden, from 0 to 1.</summary>
    public float Cover
    {
        get => cover;
        set
        {
            if (cover != value)
            {
                cover = value;
                QueueRedraw();
            }
        }
    }

    /// <summary>How far the picture is dimmed for a page that has to be read: 1 leaves it in sight, 2 all but hides it.</summary>
    public float Depth
    {
        get => depth;
        set
        {
            if (depth != value)
            {
                depth = value;
                QueueRedraw();
            }
        }
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        Resized += QueueRedraw;
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        Rect2 all = new(Vector2.Zero, Size);
        Color night = ui.Night;
        Color clear = night with { A = 0 };

        // Without a picture there is still a dusk to look at: lighter at the horizon than above and below it.
        if (cover > 0.004f)
        {
            Color dusk = new(0.07f, 0.11f, 0.12f, cover);
            ui.Paint.Fade(this, new Rect2(0, 0, Size.X, Size.Y * 0.58f), night with { A = cover }, dusk, true);
            ui.Paint.Fade(this, new Rect2(0, Size.Y * 0.58f, Size.X, Size.Y * 0.42f), dusk, night with { A = cover }, true);
        }

        DrawRect(all, night with { A = Math.Clamp(0.1f + (0.4f * depth), 0, 1) });
        ui.Paint.Fade(this, new Rect2(0, 0, Size.X * 0.66f, Size.Y), night with { A = 0.86f }, clear);
        ui.Paint.Fade(this, new Rect2(0, 0, Size.X, 170), night with { A = 0.6f }, clear, true);
        ui.Paint.Fade(this, new Rect2(0, Size.Y - 220, Size.X, 220), clear, night with { A = 0.78f }, true);
        ui.Paint.Vignette(this, Size, night with { A = 0.8f }, 0.62f);
    }
}
