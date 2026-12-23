namespace Markwardt.CombatSim;

/// <summary>Shows a zone: a marked area that fills up as the strike comes closer, and what comes down on it.</summary>
internal sealed partial class ZoneView : EntityView
{
    private readonly ZoneDefinition definition;
    private readonly Arena arena;
    private readonly MeshInstance3D fill;
    private readonly Node3D striker = new();

    /// <summary>Builds the picture of a kind of zone.</summary>
    /// <param name="kit">The shapes.</param>
    /// <param name="definition">The kind.</param>
    /// <param name="arena">The map it lies on.</param>
    public ZoneView(ModelKit kit, ZoneDefinition definition, Arena arena)
    {
        this.definition = definition;
        this.arena = arena;
        Material line = kit.Material(definition.Color with { A = 0.85f }, 2);
        Material area = kit.Material(definition.Color with { A = 0.25f }, 1);
        Material glow = kit.Material(definition.Color, 2.5f);
        kit.Ring(this, definition.Radius - 0.1f, definition.Radius, new Vector3(0, 0.12f, 0), line).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        fill = kit.Cylinder(this, definition.Radius, definition.Radius, 0.06f, new Vector3(0, 0.1f, 0), area, default, 32);
        fill.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        AddChild(striker);

        switch (definition.Kind)
        {
            case ZoneKind.Meteor:
                kit.Ball(striker, 1.6f, Vector3.Zero, glow);
                striker.AddChild(new OmniLight3D { LightColor = definition.Color, LightEnergy = 5, OmniRange = 16 });
                break;

            case ZoneKind.Judgement:
                kit.Box(striker, new Vector3(1.6f, 1, 1), new Vector3(0, 0.5f, 0), glow);
                kit.Cylinder(striker, 0.12f, 0.12f, 2.4f, new Vector3(0, 2, 0), glow);
                break;

            case ZoneKind.DragonStorm:
                for (int index = 0; index < 16; index++)
                {
                    float angle = index * 0.55f;
                    kit.Ball(striker, 0.5f - (index * 0.022f), (Heading.Forward(angle) * (definition.Radius * 0.75f)) + new Vector3(0, 0.4f + (index * 0.26f), 0), glow);
                }

                break;
        }
    }

    /// <inheritdoc />
    public override void Show(EntityRecord record, double tick)
    {
        ZoneState state = ZoneState.Read(record.Values);
        float age = (float)Math.Max(0, tick - state.Tick);
        Vector3 place = state.At(state.Tick + age, definition.Speed);
        Position = place with { Y = definition.Speed > 0 ? arena.Floor(place + new Vector3(0, 1, 0)) : place.Y };
        float progress = Math.Clamp(age / definition.Delay, 0, 1);
        fill.Scale = new Vector3(MathF.Max(0.01f, progress), 1, MathF.Max(0.01f, progress));
        bool isOver = age > definition.Delay + definition.Duration;
        Visible = !isOver;

        switch (definition.Kind)
        {
            case ZoneKind.Meteor:
                striker.Position = new Vector3(8, 30, 5) * (1 - progress);
                break;

            case ZoneKind.Judgement:
                striker.Position = new Vector3(0, 7 * (1 - (progress * progress * progress)), 0);
                break;

            default:
                striker.Rotation = new Vector3(0, age * 0.12f, 0);
                break;
        }
    }
}
