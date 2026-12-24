namespace Markwardt.CombatSim;

/// <summary>
/// Covers the whole picture while a game is joined and its valley is put up: the title, what is happening, a turning mark and a
/// hint on how to fight. It lifts when it is told that everything stands.
/// </summary>
/// <param name="ui">The look.</param>
/// <param name="note">A line about the game being entered, such as how others can join it.</param>
internal sealed partial class LoadingScreen(UiKit ui, string note) : Control
{
    private readonly Lore lore = new();
    private readonly double tipTime = 7;
    private readonly float liftTime = 0.9f;
    private readonly int tipStart = Random.Shared.Next(1000);
    private string stage = "";
    private double time;
    private float lift;

    /// <summary>Whether it has begun to lift.</summary>
    public bool IsLifting { get; private set; }

    /// <summary>Whether nothing of it is left on the screen.</summary>
    public bool IsGone => lift >= 1;

    /// <summary>How long it has been shown, in seconds.</summary>
    public double Age => time;

    /// <summary>Says what is happening.</summary>
    /// <param name="words">A few words, such as that the host is being sought.</param>
    public void Report(string words)
        => stage = words.ToUpperInvariant();

    /// <summary>Begins to uncover the picture.</summary>
    public void Lift()
        => IsLifting = true;

    /// <inheritdoc />
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        time += delta;

        if (IsLifting && lift < 1)
        {
            lift = MathF.Min(1, lift + ((float)delta / liftTime));
            MouseFilter = MouseFilterEnum.Ignore;
            Visible = lift < 1;
        }

        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        float shown = 1 - (lift * lift * (3 - (2 * lift)));
        Color night = ui.Night with { A = shown };
        Color dusk = new(0.06f, 0.1f, 0.11f, shown);
        Vector2 middle = new(Size.X / 2, Size.Y * 0.44f);
        ui.Paint.Fade(this, new Rect2(0, 0, Size.X, Size.Y * 0.6f), night, dusk, true);
        ui.Paint.Fade(this, new Rect2(0, Size.Y * 0.6f, Size.X, Size.Y * 0.4f), dusk, night, true);
        ui.Paint.Glow(this, middle, new Vector2(Size.X * 0.42f, Size.Y * 0.36f), new Color(0.16f, 0.26f, 0.28f, 0.34f * shown), new Color(0.16f, 0.26f, 0.28f, 0));
        ui.Paint.Vignette(this, Size, ui.Night with { A = 0.85f * shown }, 0.6f);

        // The words go first when it lifts, so that the fight is not read through them.
        float words = Math.Clamp(1 - (lift * 2.5f), 0, 1);
        DrawMark(middle - new Vector2(0, 120), words);
        ui.Paint.Text(this, ui.Title, "COMBAT SIM", middle, 58, ui.Ink with { A = words }, HorizontalAlignment.Center, 0);
        DrawRect(new Rect2(middle.X - 60, middle.Y + 22, 120, 2), ui.Accent with { A = words });
        ui.Paint.Text(this, ui.Display, $"{stage}{new string('.', 1 + ((int)(time * 2.5) % 3))}", middle + new Vector2(-ui.Paint.Width(ui.Display, stage, 20) / 2, 66), 20, ui.Lantern with { A = words }, HorizontalAlignment.Left, 0);
        DrawTip(words);
        ui.Paint.Text(this, ui.Body, note, new Vector2(Size.X / 2, Size.Y - 44), 15, ui.Faint with { A = words }, HorizontalAlignment.Center, 0);
        Rect2 key = new(Size.X - 168, Size.Y - 62, 38, 24);
        ui.Paint.Plate(this, key, new Color(0, 0, 0, 0.45f * words), ui.Lantern with { A = 0.45f * words });
        ui.Paint.Centered(this, ui.Strong, "Esc", key.GetCenter(), 14, ui.Lantern with { A = words }, 0);
        ui.Paint.Text(this, ui.Body, "Turn back", new Vector2(key.End.X + 10, Size.Y - 44), 15, ui.Dim with { A = words }, HorizontalAlignment.Left, 0);
    }

    // A ring of small marks, around which a light travels.
    private void DrawMark(Vector2 center, float strength)
    {
        int marks = 12;
        float lead = (float)(time * 0.9 % 1) * marks;

        for (int mark = 0; mark < marks; mark++)
        {
            float angle = (mark * MathF.Tau / marks) - (MathF.PI / 2);
            float behind = (lead - mark + marks) % marks / marks;
            float light = MathF.Pow(1 - behind, 2.4f);
            Vector2 place = center + (new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 36);
            ui.Paint.Diamond(this, place, 3 + (2.6f * light), ui.Faint.Lerp(ui.Lantern, light) with { A = (0.35f + (0.65f * light)) * strength });
        }

        float beat = 0.5f + (0.5f * MathF.Sin((float)time * 2.2f));
        ui.Paint.Diamond(this, center, 9 + beat, ui.AccentBright with { A = (0.55f + (0.35f * beat)) * strength }, 1.6f);
    }

    private void DrawTip(float strength)
    {
        double within = time % tipTime;
        float fade = (float)Math.Clamp(Math.Min(within / 0.5, (tipTime - within) / 0.5), 0, 1) * strength;
        string tip = lore.Tips[(tipStart + (int)(time / tipTime)) % lore.Tips.Count];
        float top = Size.Y - 178;
        float half = MathF.Min(Size.X * 0.36f, 520);
        ui.Paint.Fade(this, new Rect2((Size.X / 2) - half, top, half, 1), ui.Line with { A = 0 }, ui.Line with { A = ui.Line.A * 1.6f * strength });
        ui.Paint.Fade(this, new Rect2(Size.X / 2, top, half, 1), ui.Line with { A = ui.Line.A * 1.6f * strength }, ui.Line with { A = 0 });
        ui.Paint.Text(this, ui.Caps, "HOW TO FIGHT", new Vector2(Size.X / 2, top + 34), 13, ui.AccentBright with { A = strength }, HorizontalAlignment.Center, 0);
        ui.Paint.Text(this, ui.Body, tip, new Vector2(Size.X / 2, top + 66), 21, ui.Ink with { A = 0.9f * fade }, HorizontalAlignment.Center, 0);
    }
}
