namespace Markwardt.CombatSim;

/// <summary>Shows a projectile.</summary>
internal sealed partial class ProjectileView : EntityView
{
    private readonly ProjectileDefinition definition;
    private readonly Node3D model = new();

    /// <summary>Builds the picture of a kind of projectile.</summary>
    /// <param name="kit">The shapes.</param>
    /// <param name="definition">The kind.</param>
    public ProjectileView(ModelKit kit, ProjectileDefinition definition)
    {
        this.definition = definition;
        AddChild(model);
        Material glow = kit.Material(definition.Color, 2.5f);

        switch (definition.Kind)
        {
            case ProjectileKind.Arrow or ProjectileKind.PowerArrow:
                kit.Cylinder(model, 0.02f, 0.02f, 0.8f, Vector3.Zero, kit.Material(new Color(0.5f, 0.35f, 0.2f)), new Vector3(90, 0, 0));
                kit.Cylinder(model, 0.045f, 0, 0.16f, new Vector3(0, 0, -0.46f), definition.Kind == ProjectileKind.Arrow ? kit.Material(new Color(0.8f, 0.82f, 0.85f), 0, 0.7f) : glow, new Vector3(-90, 0, 0));
                kit.Box(model, new Vector3(0.1f, 0.01f, 0.16f), new Vector3(0, 0, 0.36f), glow);
                break;

            case ProjectileKind.WindCutter or ProjectileKind.WindBlade:
                float width = definition.Radius * 2.2f;

                foreach (float side in (float[])[-1, 1])
                {
                    kit.Box(model, new Vector3(width * 0.6f, 0.03f, 0.14f), new Vector3(side * width * 0.25f, 0, 0.12f), glow, new Vector3(0, side * -28, 0));
                }

                break;

            case ProjectileKind.Talisman:
                kit.Box(model, new Vector3(0.2f, 0.02f, 0.42f), Vector3.Zero, glow);
                kit.Box(model, new Vector3(0.05f, 0.03f, 0.3f), Vector3.Zero, kit.Material(new Color(0.8f, 0.1f, 0.1f)));
                break;

            case ProjectileKind.ThrowingBlade:
                kit.Box(model, new Vector3(0.05f, 0.012f, 0.34f), Vector3.Zero, kit.Material(definition.Color, 0.6f, 0.8f), new Vector3(0, 45, 0));
                kit.Box(model, new Vector3(0.05f, 0.012f, 0.34f), Vector3.Zero, kit.Material(definition.Color, 0.6f, 0.8f), new Vector3(0, -45, 0));
                break;

            case ProjectileKind.SpiritDragon:
                for (int index = 0; index < 7; index++)
                {
                    kit.Ball(model, definition.Radius * (0.8f - (index * 0.09f)), new Vector3(MathF.Sin(index * 0.9f) * 0.5f, MathF.Cos(index * 0.9f) * 0.3f, index * 0.75f), glow);
                }

                break;

            default:
                kit.Ball(model, definition.Radius, Vector3.Zero, glow);
                AddChild(new OmniLight3D { LightColor = definition.Color, LightEnergy = 2, OmniRange = 5 });
                break;
        }

        AddChild(new CpuParticles3D
        {
            Amount = 16,
            Lifetime = 0.25,
            LocalCoords = false,
            Gravity = Vector3.Zero,
            Direction = Vector3.Up,
            Spread = 180,
            InitialVelocityMax = 0.6f,
            Mesh = new SphereMesh { Radius = definition.Radius * 0.35f, Height = definition.Radius * 0.7f, RadialSegments = 6, Rings = 3, Material = kit.Material(definition.Color with { A = 0.35f }, 1.5f) }
        });
    }

    /// <inheritdoc />
    public override void Show(EntityRecord record, double tick)
    {
        ProjectileState state = ProjectileState.Read(record.Values);
        float time = (float)Math.Max(tick, state.Tick);
        Position = state.At(time, definition.Gravity);
        Vector3 heading = state.VelocityAt(time, definition.Gravity).Normalized();
        float spin = definition.Kind == ProjectileKind.ThrowingBlade ? time * 0.9f : 0;
        model.Rotation = new Vector3(MathF.Asin(Math.Clamp(heading.Y, -1, 1)), Heading.Of(heading) + spin, 0);
    }
}
