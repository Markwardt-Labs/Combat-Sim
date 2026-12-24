namespace Markwardt.CombatSim;

/// <summary>Shows one fighter: body, animation, weapon trail and the marks of whatever affects it.</summary>
internal sealed partial class FighterView : Node3D
{
    /// <summary>Makes a view without a body yet.</summary>
    /// <param name="kit">The shapes.</param>
    /// <param name="content">The game content.</param>
    /// <param name="art">What the body is built from.</param>
    public FighterView(ModelKit kit, IGameContent content, FighterArt art)
    {
        this.kit = kit;
        this.content = content;
        this.art = art;
        animator = new FighterAnimator(content, art.Clips, art.Swings, art.Weapons);
        aura = new FighterAura(kit.Effects(art.Assets), content);
        AddChild(aura);
    }

    private readonly ModelKit kit;
    private readonly IGameContent content;
    private readonly FighterArt art;
    private readonly FighterAnimator animator;
    private readonly FighterAura aura;
    private readonly float broad = 2.2f;
    private readonly float keen = 4.5f;
    private FighterRig? rig;
    private WeaponTrail? trail;
    private ClassKind? shownClass;
    private float flash;
    private Color flashColor = Colors.White;
    private float freeze;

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
            rig.Take(animator.Animate(shown, delta, rig.Frame));
        }

        trail!.Advance(animator.IsSwinging(shown), rig.Edge, rig.Tip, delta, kit.Effects().Trails(content).Of(shown));
        MarkEffects(shown, delta);
    }

    private void Rebuild(ClassKind kind)
    {
        rig?.QueueFree();
        trail?.QueueFree();
        shownClass = kind;
        rig = new FighterRig(art.Assets, art.Weapons, content.Classes[(int)kind]);
        trail = new WeaponTrail(kit.Effects());
        AddChild(rig);
        AddChild(trail);
    }

    private void MarkEffects(ShownFighter shown, float delta)
    {
        FighterState state = shown.State;
        double tick = shown.Tick;
        flash = MathF.Max(0, flash - delta);
        float pulse = 0.5f + (0.5f * MathF.Sin((float)tick * 0.3f));

        // A blow lights up the whole body for an instant. What lasts keeps to a thin line at the outline: an unshaded glow is far brighter than a body in the dusk, and any more of it drowns the fighter in its color.
        (Color tint, float core, float edge) = flash > 0 ? (flashColor with { A = 0.85f * Math.Clamp(flash / 0.08f, 0, 1) }, 0.4f, broad)
            : !state.IsAlive ? (new Color(0.02f, 0.02f, 0.03f, Math.Clamp(shown.Elapsed / 120, 0, 0.6f)), 1, broad)
            : tick < state.SafeUntil && state.Action != FighterAction.GetUp ? (new Color(0.7f, 0.9f, 1, 0.3f + (0.25f * pulse)), 0.01f, keen)
            : tick < state.RiposteUntil ? (new Color(1, 0.85f, 0.3f, 0.45f + (0.35f * pulse)), 0.02f, keen)
            : state is { Action: FighterAction.Move, Charge: > 0 } && shown.Elapsed < 60 ? (new Color(1, 0.6f, 0.25f, 0.3f + (0.4f * pulse)), 0.02f, keen)
            : tick < state.ChillUntil ? (new Color(0.45f, 0.75f, 1, 0.5f), 0.07f, 3)
            : tick < state.RageUntil ? (new Color(1, 0.16f, 0.05f, 0.4f + (0.25f * pulse)), 0, keen)
            : tick < state.HasteUntil ? (new Color(0.5f, 1, 0.7f, 0.3f + (0.2f * pulse)), 0, keen)
            : tick < state.RegenerationUntil ? (new Color(0.6f, 1, 0.5f, 0.25f + (0.2f * pulse)), 0, keen)
            : (Colors.Transparent, 0f, broad);
        rig!.Tint(tint, core, edge);
        aura.Show(shown, delta, flash > 0, rig.Tip);
    }
}
