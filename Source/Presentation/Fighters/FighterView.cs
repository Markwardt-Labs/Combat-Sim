namespace Markwardt.CombatSim;

/// <summary>Shows one fighter: body, animation, weapon trail and the marks of whatever affects it.</summary>
internal sealed partial class FighterView : Node3D
{
    private readonly ModelKit kit;
    private readonly IGameContent content;
    private readonly PoseBook book;
    private readonly FighterAnimator animator;
    private readonly MeshInstance3D ward;
    private readonly CpuParticles3D flames;
    private FighterRig? rig;
    private WeaponTrail? trail;
    private ClassKind? shownClass;
    private Pose pose;
    private float flash;
    private Color flashColor = Colors.White;
    private float freeze;

    /// <summary>Makes a view without a body yet.</summary>
    /// <param name="kit">The shapes.</param>
    /// <param name="content">The game content.</param>
    /// <param name="book">The key poses.</param>
    public FighterView(ModelKit kit, IGameContent content, PoseBook book)
    {
        this.kit = kit;
        this.content = content;
        this.book = book;
        animator = new FighterAnimator(content, book);
        pose = book.Guard;
        ward = kit.Ball(this, 1.15f, new Vector3(0, 0.95f, 0), kit.Material(new Color(1, 0.85f, 0.35f, 0.22f), 0.8f));
        ward.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        flames = new CpuParticles3D
        {
            Amount = 24,
            Lifetime = 0.6,
            Emitting = false,
            LocalCoords = false,
            Position = new Vector3(0, 0.8f, 0),
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere,
            EmissionSphereRadius = 0.4f,
            Direction = Vector3.Up,
            Spread = 15,
            InitialVelocityMin = 1.5f,
            InitialVelocityMax = 2.5f,
            Gravity = Vector3.Zero,
            ScaleAmountMin = 0.5f,
            ScaleAmountMax = 1,
            Mesh = new SphereMesh { Radius = 0.09f, Height = 0.18f, RadialSegments = 6, Rings = 3, Material = kit.Material(new Color(1, 0.45f, 0.1f), 3) }
        };
        AddChild(flames);
    }

    /// <summary>What was shown last.</summary>
    public ShownFighter Shown { get; private set; }

    /// <summary>Lights the body up for a moment.</summary>
    /// <param name="color">The color.</param>
    /// <param name="seconds">How long.</param>
    public void Flash(Color color, float seconds)
    {
        flash = seconds;
        flashColor = color;
    }

    /// <summary>Holds the animation for a moment, which gives a hit its weight. The fight itself goes on.</summary>
    /// <param name="seconds">How long.</param>
    public void Freeze(float seconds)
        => freeze = MathF.Max(freeze, seconds);

    /// <summary>Shows a moment.</summary>
    /// <param name="shown">The fighter as it is to be shown.</param>
    /// <param name="delta">The seconds since the last call.</param>
    public void Show(ShownFighter shown, float delta)
    {
        Shown = shown;
        FighterState state = shown.State;

        if (rig is null || shownClass != state.Class)
        {
            Rebuild(state.Class);
        }

        rig!.Hold(state.Weapon);
        Position = shown.Position;
        Rotation = new Vector3(0, shown.Yaw, 0);
        freeze = MathF.Max(0, freeze - delta);

        if (freeze <= 0)
        {
            Pose target = animator.Animate(shown, delta);
            pose = Follow(target, delta);
            rig.Take(pose);
        }

        trail!.Advance(animator.IsSwinging(shown), rig.Edge, rig.Tip, delta);
        MarkEffects(shown, delta);
    }

    private void Rebuild(ClassKind kind)
    {
        rig?.QueueFree();
        trail?.QueueFree();
        shownClass = kind;
        rig = new FighterRig(kit, content.Classes[(int)kind]);
        trail = new WeaponTrail(content.Classes[(int)kind].Accent.Lerp(new Color(0.8f, 0.92f, 1), 0.65f));
        AddChild(rig);
        AddChild(trail);
    }

    // Smooths every change of pose, except for whole turns, which would otherwise unwind when a spin ends.
    private Pose Follow(Pose target, float delta)
    {
        float turn = Mathf.Wrap(target.Hips.Y - pose.Hips.Y, -180, 180);
        Pose near = pose with { Hips = new Vector3(pose.Hips.X, target.Hips.Y - turn, pose.Hips.Z) };
        return near.Blend(target, 1 - MathF.Exp(-34 * delta));
    }

    private void MarkEffects(ShownFighter shown, float delta)
    {
        FighterState state = shown.State;
        double tick = shown.Tick;
        flash = MathF.Max(0, flash - delta);
        float pulse = 0.5f + (0.5f * MathF.Sin((float)tick * 0.3f));

        rig!.Tint = flash > 0 ? flashColor with { A = 0.75f }
            : !state.IsAlive ? new Color(0.1f, 0.1f, 0.12f, Math.Clamp(shown.Elapsed / 120, 0, 0.8f))
            : tick < state.SafeUntil && state.Action != FighterAction.GetUp ? new Color(0.7f, 0.9f, 1, 0.3f + (0.3f * pulse))
            : tick < state.RiposteUntil ? new Color(1, 0.85f, 0.3f, 0.25f + (0.3f * pulse))
            : state is { Action: FighterAction.Move, Charge: > 0 } && shown.Elapsed < 60 ? new Color(1, 0.6f, 0.25f, 0.2f + (0.4f * pulse))
            : tick < state.ChillUntil ? new Color(0.4f, 0.7f, 1, 0.5f)
            : tick < state.RageUntil ? new Color(1, 0.15f, 0.05f, 0.2f + (0.2f * pulse))
            : tick < state.HasteUntil ? new Color(0.5f, 1, 0.7f, 0.12f + (0.15f * pulse))
            : tick < state.RegenerationUntil ? new Color(0.6f, 1, 0.5f, 0.1f + (0.15f * pulse))
            : Colors.Transparent;
        ward.Visible = state.IsAlive && tick < state.AegisUntil;
        flames.Emitting = state.IsAlive && tick < state.BurnUntil;
    }
}
