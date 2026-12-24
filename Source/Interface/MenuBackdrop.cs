namespace Markwardt.CombatSim;

/// <summary>
/// The picture behind the main menu: the valley itself under its weather, seen by a camera that drifts from one landmark to the
/// next. It is put up in the background, and <see cref="Veil"/> says how much of it should stay hidden meanwhile.
/// </summary>
/// <param name="assets">Where models, materials and textures come from.</param>
/// <param name="quality">How much the picture may cost.</param>
internal sealed partial class MenuBackdrop(IAssetLibrary assets, GraphicsQuality quality) : Node3D
{
    private readonly Camera3D camera = new() { Fov = 50, Far = 900 };
    private readonly uint seed = 3;
    private readonly double stay = 26;
    private readonly double turn = 1.6;

    // Where to stand, what to look at and how far to wander meanwhile. Heights are above the ground there.
    private readonly (Vector3 Eye, Vector3 Target, Vector3 Drift)[] views =
    [
        (new Vector3(26, 2.2f, 4), new Vector3(42, 4.5f, -4), new Vector3(1.2f, 0.25f, 2.6f)),
        (new Vector3(-17, 2.2f, 7), new Vector3(-42, 4, 4), new Vector3(-1.5f, 0.2f, -2.4f)),
        (new Vector3(21, 2.2f, 29), new Vector3(31, 1.8f, 39), new Vector3(2.2f, 0.3f, -1.4f)),
        (new Vector3(11, 2, -2.5f), new Vector3(42, 4.5f, -4), new Vector3(2.6f, 0.4f, 0.6f))
    ];

    private Task<Arena>? survey;
    private Arena? arena;
    private ArenaView? scenery;
    private double time;
    private double settled;

    /// <summary>Whether the valley stands and can be shown.</summary>
    public bool IsReady => scenery?.IsReady == true && settled > 0.5;

    /// <summary>How much of the picture should be hidden right now, from 0 to 1: all of it until it stands and between two views.</summary>
    public float Veil { get; private set; } = 1;

    /// <inheritdoc />
    public override void _Ready()
    {
        AddChild(camera);
        survey = Task.Run(() => new Arena(seed));
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (survey is { IsCompleted: true } done)
        {
            survey = null;

            if (done.IsCompletedSuccessfully)
            {
                arena = done.Result;
                scenery = new ArenaView(arena, assets, quality);
                AddChild(scenery);
                camera.MakeCurrent();
            }
            else
            {
                GD.PushError($"The valley behind the menu could not be made: {done.Exception?.GetBaseException().Message}");
            }
        }

        if (arena is null || scenery is null)
        {
            return;
        }

        // The first frames with everything in place are the slow ones, so the picture is held back a moment longer.
        if (scenery.IsReady)
        {
            settled += delta;
            time += IsReady ? delta : 0;
        }

        double within = time % stay;
        Look(arena, (int)(time / stay) % views.Length, (float)(within / stay));
        Veil = !IsReady ? 1 : (float)Math.Clamp(Math.Max(1 - (within / turn), (within - (stay - turn)) / turn), 0, 1);
        scenery.Follow(camera.GlobalPosition, (float)delta);
    }

    private void Look(Arena ground, int view, float progress)
    {
        (Vector3 eye, Vector3 target, Vector3 drift) = views[view];
        Vector3 from = eye + (drift * (progress - 0.5f));
        from.Y += ground.Floor(new Vector3(from.X, 30, from.Z));
        Vector3 to = target with { Y = target.Y + ground.TerrainHeight(target.X, target.Z) };
        camera.LookAtFromPosition(from, to);

        // The menu stands on the left, so what is looked at belongs on the right.
        camera.RotateY(0.17f);
    }
}
