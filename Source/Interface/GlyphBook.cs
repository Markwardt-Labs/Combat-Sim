namespace Markwardt.CombatSim;

/// <summary>Holds the shape of every sign and draws them, and knows which sign stands for which class, weapon, move and effect.</summary>
internal sealed class GlyphBook
{
    /// <summary>Lays out every sign.</summary>
    public GlyphBook()
    {
        AddMarks();
        AddCrests();
        AddWeapons();
        AddMoves();
        AddEffects();
    }

    private readonly Dictionary<UiGlyph, GlyphShape> shapes = [];
    private readonly Dictionary<(UiGlyph Glyph, int Size), GlyphShape> sized = [];

    /// <summary>Gets the sign of a class.</summary>
    /// <param name="kind">The class.</param>
    /// <returns>The sign.</returns>
    public UiGlyph Of(ClassKind kind)
        => kind switch
        {
            ClassKind.Knight => UiGlyph.Shield,
            ClassKind.Barbarian => UiGlyph.Axes,
            ClassKind.Mage => UiGlyph.Star,
            ClassKind.Samurai => UiGlyph.Crescent,
            ClassKind.MartialArtist => UiGlyph.Ring,
            ClassKind.Sorcerer => UiGlyph.Talisman,
            _ => UiGlyph.Diamond
        };

    /// <summary>Gets the sign of a weapon.</summary>
    /// <param name="kind">The weapon.</param>
    /// <returns>The sign.</returns>
    public UiGlyph Of(WeaponKind kind)
        => kind switch
        {
            WeaponKind.Longsword => UiGlyph.Sword,
            WeaponKind.SwordAndShield => UiGlyph.SwordShield,
            WeaponKind.Greataxe => UiGlyph.Axe,
            WeaponKind.Longbow => UiGlyph.Bow,
            WeaponKind.ArcaneStaff => UiGlyph.Staff,
            WeaponKind.Katana => UiGlyph.Katana,
            WeaponKind.Naginata => UiGlyph.Glaive,
            WeaponKind.Fists => UiGlyph.Fist,
            WeaponKind.BoStaff => UiGlyph.Pole,
            WeaponKind.WarFans => UiGlyph.Fan,
            _ => UiGlyph.Diamond
        };

    /// <summary>Gets the sign of a lasting effect.</summary>
    /// <param name="kind">The effect.</param>
    /// <returns>The sign.</returns>
    public UiGlyph Of(StatusKind kind)
        => kind switch
        {
            StatusKind.Rage => UiGlyph.Rage,
            StatusKind.Haste => UiGlyph.Haste,
            StatusKind.Aegis => UiGlyph.Shield,
            StatusKind.Regeneration => UiGlyph.Mend,
            StatusKind.Burn => UiGlyph.Flame,
            StatusKind.Chill => UiGlyph.Frost,
            _ => UiGlyph.Diamond
        };

    /// <summary>Gets the sign that fits what a move does, so that new moves need no drawing.</summary>
    /// <param name="move">The move.</param>
    /// <returns>The sign.</returns>
    public UiGlyph Of(MoveDefinition move)
        => move switch
        {
            { Teleport: not null } => UiGlyph.Blink,
            { CounterMove: not null } => UiGlyph.Counter,
            { Zones.Count: > 0 } => UiGlyph.Sigil,
            { Projectiles.Count: > 0, Hits.Count: 0 } => UiGlyph.Bolt,
            { Hits.Count: 0 } when move.Boons.Any(boon => boon.Heal > 0) => UiGlyph.Mend,
            { Boons.Count: > 0 } => UiGlyph.Surge,
            { Style: SwingStyle.Spin } => UiGlyph.Whirl,
            { Style: SwingStyle.Plunge or SwingStyle.FlyingKick } => UiGlyph.Leap,
            { Style: SwingStyle.Bash } => UiGlyph.Shield,
            { Style: SwingStyle.Thrust or SwingStyle.Uppercut or SwingStyle.PunchLeft or SwingStyle.PunchRight or SwingStyle.Kick } => UiGlyph.Thrust,
            { Style: SwingStyle.Shoot or SwingStyle.Cast } => UiGlyph.Bolt,
            _ => UiGlyph.Slash
        };

    /// <summary>Draws a sign. This leaves the drawing transform of the item reset.</summary>
    /// <param name="canvas">The item to draw on.</param>
    /// <param name="glyph">The sign.</param>
    /// <param name="center">Its middle.</param>
    /// <param name="radius">Half its width.</param>
    /// <param name="color">Its color.</param>
    /// <param name="weight">A factor on the width of its lines.</param>
    public void Draw(CanvasItem canvas, UiGlyph glyph, Vector2 center, float radius, Color color, float weight = 1)
    {
        GlyphShape shape = Sized(glyph, radius);
        float width = MathF.Max(1.3f, radius * 0.15f * weight);
        canvas.DrawSetTransform(center);

        foreach (Vector2[] fill in shape.Fills)
        {
            canvas.DrawColoredPolygon(fill, color);
        }

        foreach (Vector2[] stroke in shape.Strokes)
        {
            canvas.DrawPolyline(stroke, color, width, true);
        }

        canvas.DrawSetTransform(Vector2.Zero);
    }

    // Shapes are kept at the sizes they are drawn in, so that drawing one makes no garbage.
    private GlyphShape Sized(UiGlyph glyph, float radius)
    {
        int size = (int)MathF.Round(radius * 4);

        if (!sized.TryGetValue((glyph, size), out GlyphShape? shape))
        {
            GlyphShape unit = shapes.GetValueOrDefault(glyph) ?? shapes[UiGlyph.Diamond];
            shape = new GlyphShape(Scale(unit.Strokes, size / 4f), Scale(unit.Fills, size / 4f));
            sized.Add((glyph, size), shape);
        }

        return shape;
    }

    private Vector2[][] Scale(Vector2[][] paths, float factor)
        => [.. paths.Select(path => path.Select(point => point * factor).ToArray())];

    private void AddMarks()
    {
        Add(UiGlyph.Diamond, [], [Path(0, -1, 1, 0, 0, 1, -1, 0)]);
        Add(UiGlyph.Chevron, [Path(-0.35f, -0.75f, 0.4f, 0, -0.35f, 0.75f)]);
        Add(UiGlyph.Tower,
        [
            Path(-0.62f, 0.95f, -0.62f, -0.3f, -0.85f, -0.3f, -0.85f, -0.9f, -0.45f, -0.9f, -0.45f, -0.6f, -0.2f, -0.6f, -0.2f, -0.9f, 0.2f, -0.9f, 0.2f, -0.6f, 0.45f, -0.6f, 0.45f, -0.9f, 0.85f, -0.9f, 0.85f, -0.3f, 0.62f, -0.3f, 0.62f, 0.95f, -0.62f, 0.95f),
            [new Vector2(-0.2f, 0.95f), .. Arc(0, 0.45f, 0.2f, 180, 360, 8), new Vector2(0.2f, 0.95f)]
        ]);
        Add(UiGlyph.Gate,
        [
            Path(-0.98f, -0.84f, -0.6f, -0.7f, 0.6f, -0.7f, 0.98f, -0.84f),
            Path(-0.74f, -0.3f, 0.74f, -0.3f),
            Path(-0.52f, -0.7f, -0.6f, 0.95f),
            Path(0.52f, -0.7f, 0.6f, 0.95f),
            Path(0, -0.7f, 0, -0.3f)
        ]);
    }

    private void AddCrests()
    {
        Add(UiGlyph.Shield,
        [
            Path(-0.78f, -0.85f, 0.78f, -0.85f, 0.78f, 0, 0.55f, 0.5f, 0, 0.95f, -0.55f, 0.5f, -0.78f, 0, -0.78f, -0.85f),
            Path(0, -0.5f, 0, 0.5f),
            Path(-0.4f, -0.18f, 0.4f, -0.18f)
        ]);
        Add(UiGlyph.Axes,
        [
            Path(0, -0.95f, 0, 0.95f),
            Path(0, -0.62f, 0.55f, -0.85f, 0.9f, -0.45f, 0.9f, 0.05f, 0.55f, 0.42f, 0, 0.2f),
            Path(0, -0.62f, -0.55f, -0.85f, -0.9f, -0.45f, -0.9f, 0.05f, -0.55f, 0.42f, 0, 0.2f)
        ]);
        Add(UiGlyph.Star,
        [
            Path(0, -1, 0.24f, -0.24f, 1, 0, 0.24f, 0.24f, 0, 1, -0.24f, 0.24f, -1, 0, -0.24f, -0.24f, 0, -1),
            Path(0.46f, -0.46f, 0.7f, -0.7f),
            Path(-0.46f, -0.46f, -0.7f, -0.7f),
            Path(0.46f, 0.46f, 0.7f, 0.7f),
            Path(-0.46f, 0.46f, -0.7f, 0.7f)
        ]);
        Vector2[] horns = [.. Arc(0, -0.35f, 1, 15, 165, 18), .. Arc(0, -0.75f, 0.95f, 155, 25, 16)];
        Add(UiGlyph.Crescent, [[.. horns, horns[0]]], [Path(0, -0.78f, 0.2f, -0.52f, 0, -0.26f, -0.2f, -0.52f)]);
        Add(UiGlyph.Ring, [Arc(0, 0, 0.85f, -35, 270, 30)], [Arc(0, 0, 0.24f, 0, 330, 11)]);
        Add(UiGlyph.Talisman,
        [
            Path(-0.48f, -0.95f, 0.48f, -0.95f, 0.48f, 0.95f, -0.48f, 0.95f, -0.48f, -0.95f),
            Path(0.18f, -0.6f, -0.18f, -0.15f, 0.18f, 0.15f, -0.18f, 0.6f)
        ]);
    }

    private void AddWeapons()
    {
        Add(UiGlyph.Sword, [Path(-0.85f, 0.85f, 0.9f, -0.9f), Path(-0.75f, 0.1f, -0.1f, 0.75f)]);
        Add(UiGlyph.SwordShield,
        [
            Path(-0.8f, -0.43f, 0.16f, -0.43f, 0.16f, 0.1f, 0.02f, 0.41f, -0.32f, 0.69f, -0.66f, 0.41f, -0.8f, 0.1f, -0.8f, -0.43f),
            Path(0.6f, -0.95f, 0.6f, 0.9f),
            Path(0.32f, 0.3f, 0.88f, 0.3f)
        ]);
        Add(UiGlyph.Axe,
        [
            Path(-0.75f, 0.92f, 0.42f, -0.92f),
            Path(0.28f, -0.7f, 0.75f, -0.88f, 0.98f, -0.35f, 0.8f, 0.12f, 0.5f, -0.05f, 0.06f, -0.36f)
        ]);
        Add(UiGlyph.Bow,
        [
            Arc(-0.95f, 0, 1.25f, -50, 50, 16),
            Path(-0.15f, -0.957f, -0.15f, 0.957f),
            Path(-0.8f, 0, 0.92f, 0),
            Path(0.62f, -0.24f, 0.92f, 0, 0.62f, 0.24f)
        ]);
        Add(UiGlyph.Staff, [Path(-0.72f, 0.95f, 0.22f, -0.28f), Arc(0.48f, -0.58f, 0.34f, 0, 360, 16)], [Path(0.48f, -0.71f, 0.61f, -0.58f, 0.48f, -0.45f, 0.35f, -0.58f)]);
        Add(UiGlyph.Katana,
        [
            [new Vector2(-0.92f, 0.9f), .. Curve(new Vector2(-0.55f, 0.62f), new Vector2(0.35f, 0.3f), new Vector2(0.92f, -0.9f), 12)],
            Path(-0.64f, 0.4f, -0.46f, 0.84f)
        ]);
        Add(UiGlyph.Glaive,
        [
            Path(-0.9f, 0.9f, 0.3f, -0.3f),
            Path(0.3f, -0.3f, 0.62f, -0.34f, 0.86f, -0.55f, 0.95f, -0.95f, 0.3f, -0.3f),
            Path(0.14f, -0.34f, 0.34f, -0.14f)
        ]);
        Add(UiGlyph.Fist,
        [
            Path(-0.72f, -0.5f, 0.55f, -0.5f, 0.78f, -0.25f, 0.78f, 0.45f, 0.5f, 0.75f, -0.72f, 0.75f, -0.72f, -0.5f),
            Path(-0.36f, -0.5f, -0.36f, 0),
            Path(0, -0.5f, 0, 0),
            Path(0.36f, -0.5f, 0.36f, 0),
            Path(-0.72f, 0, 0.5f, 0, 0.5f, 0.36f, -0.2f, 0.36f)
        ]);
        Add(UiGlyph.Pole, [Path(-0.9f, 0.9f, 0.9f, -0.9f), Path(-0.62f, 0.38f, -0.38f, 0.62f), Path(0.38f, -0.62f, 0.62f, -0.38f)]);
        Vector2 pivot = new(0, 0.9f);
        Vector2[] edge = Arc(0, 0.9f, 1.7f, 235, 305, 12);
        Add(UiGlyph.Fan,
        [
            [pivot, .. edge, pivot],
            [pivot, edge[3]],
            [pivot, edge[6]],
            [pivot, edge[9]],
            Arc(0, 0.9f, 0.75f, 235, 305, 8)
        ]);
    }

    private void AddMoves()
    {
        Add(UiGlyph.Slash, [Arc(0.25f, 0.35f, 1.05f, 185, 300, 16), Arc(0.25f, 0.35f, 0.6f, 200, 290, 10)]);
        Add(UiGlyph.Thrust, [Path(-0.85f, 0.85f, 0.85f, -0.85f), Path(0.25f, -0.85f, 0.85f, -0.85f, 0.85f, -0.25f)]);
        Add(UiGlyph.Whirl,
        [
            Arc(0, 0, 0.8f, 190, 350, 16),
            Path(0.48f, -0.33f, 0.79f, -0.14f, 0.98f, -0.44f),
            Arc(0, 0, 0.8f, 10, 170, 16),
            Path(-0.48f, 0.33f, -0.79f, 0.14f, -0.98f, 0.44f)
        ]);
        Add(UiGlyph.Leap,
        [
            Path(0, -0.9f, 0, 0.45f),
            Path(-0.42f, 0.05f, 0, 0.5f, 0.42f, 0.05f),
            Path(-0.85f, 0.9f, 0.85f, 0.9f),
            Path(-0.6f, 0.62f, -0.82f, 0.45f),
            Path(0.6f, 0.62f, 0.82f, 0.45f)
        ]);
        Add(UiGlyph.Bolt,
        [
            Path(-0.9f, 0.9f, 0.05f, -0.05f),
            Path(-0.45f, 0.9f, 0, 0.45f),
            Path(-0.9f, 0.45f, -0.45f, 0)
        ],
        [Path(0.92f, -0.92f, 0.55f, -0.3f, 0.2f, -0.2f, 0.3f, -0.55f)]);
        Add(UiGlyph.Sigil, [Arc(0, 0, 0.9f, 0, 360, 28), Path(0, -0.55f, 0.48f, 0.28f, -0.48f, 0.28f, 0, -0.55f)]);
        Add(UiGlyph.Mend, [Arc(0, 0, 0.92f, 0, 360, 28), Path(0, -0.55f, 0, 0.55f), Path(-0.55f, 0, 0.55f, 0)]);
        Add(UiGlyph.Surge, [Path(-0.6f, 0, 0, -0.6f, 0.6f, 0), Path(-0.6f, 0.7f, 0, 0.1f, 0.6f, 0.7f)]);
        Add(UiGlyph.Blink, [Path(-0.38f, -0.16f, 0.1f, 0.32f, -0.38f, 0.8f, -0.86f, 0.32f, -0.38f, -0.16f)], [Path(0.38f, -0.74f, 0.82f, -0.3f, 0.38f, 0.14f, -0.06f, -0.3f)]);
        Add(UiGlyph.Counter,
        [
            Path(-0.9f, -0.35f, 0.5f, -0.35f),
            Path(0.15f, -0.7f, 0.5f, -0.35f, 0.15f, 0),
            Path(0.9f, 0.35f, -0.5f, 0.35f),
            Path(-0.15f, 0, -0.5f, 0.35f, -0.15f, 0.7f)
        ]);
        Add(
            UiGlyph.Burst,
            [.. Enumerable.Range(0, 8).Select(ray => (Vector2[])[Spoke(ray * 45, 0.42f), Spoke(ray * 45, ray % 2 == 0 ? 0.98f : 0.72f)])],
            [Path(0, -0.24f, 0.24f, 0, 0, 0.24f, -0.24f, 0)]);
    }

    private void AddEffects()
    {
        Add(UiGlyph.Flame, [Path(0, -0.95f, 0.42f, -0.3f, 0.62f, 0.3f, 0.38f, 0.78f, 0, 0.95f, -0.38f, 0.78f, -0.62f, 0.3f, -0.42f, -0.1f, -0.15f, 0.15f, 0, -0.95f)]);
        Add(UiGlyph.Rage, [Path(-0.85f, 0.6f, -0.55f, -0.6f, -0.25f, 0.2f, 0, -0.95f, 0.25f, 0.2f, 0.55f, -0.6f, 0.85f, 0.6f, -0.85f, 0.6f)]);
        Add(UiGlyph.Haste, [Path(-0.75f, -0.6f, -0.15f, 0, -0.75f, 0.6f), Path(0, -0.6f, 0.6f, 0, 0, 0.6f)]);
        Add(UiGlyph.Frost, [.. Enumerable.Range(0, 3).Select(arm => (Vector2[])[Spoke(30 + (arm * 60), 0.92f), Spoke(210 + (arm * 60), 0.92f)])]);
        Add(UiGlyph.Ward, [Arc(0, 0, 0.88f, 0, 360, 28), Arc(0, 0, 0.42f, 0, 360, 16)]);
    }

    private void Add(UiGlyph glyph, Vector2[][] strokes, Vector2[][]? fills = null)
        => shapes.Add(glyph, new GlyphShape(strokes, fills ?? []));

    private Vector2[] Path(params float[] values)
        => [.. Enumerable.Range(0, values.Length / 2).Select(index => new Vector2(values[index * 2], values[(index * 2) + 1]))];

    // Angles are in degrees from the right, growing clockwise as the screen has it.
    private Vector2[] Arc(float x, float y, float radius, float from, float to, int steps)
        => [.. Enumerable.Range(0, steps + 1).Select(step => new Vector2(x, y) + Spoke(Mathf.Lerp(from, to, step / (float)steps), radius))];

    private Vector2[] Curve(Vector2 start, Vector2 pull, Vector2 end, int steps)
        => [.. Enumerable.Range(0, steps + 1).Select(step => start.Lerp(pull, step / (float)steps).Lerp(pull.Lerp(end, step / (float)steps), step / (float)steps))];

    private Vector2 Spoke(float degrees, float radius)
        => new Vector2(MathF.Cos(Mathf.DegToRad(degrees)), MathF.Sin(Mathf.DegToRad(degrees))) * radius;
}
