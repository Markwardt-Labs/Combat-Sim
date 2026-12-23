namespace Markwardt.CombatSim;

/// <summary>Shows an orb.</summary>
internal sealed partial class PickupView : EntityView
{
    private readonly Node3D orb = new();

    /// <summary>Builds the picture of an orb.</summary>
    /// <param name="kit">The shapes.</param>
    /// <param name="state">The orb.</param>
    public PickupView(ModelKit kit, PickupState state)
    {
        Color color = state.Kind switch
        {
            PickupKind.Health => new Color(0.35f, 0.6f, 1),
            PickupKind.Mana => new Color(1, 0.3f, 0.45f),
            _ => new Color(1, 0.8f, 0.25f)
        };
        AddChild(orb);
        kit.Ball(orb, state.IsEssence ? 0.14f : 0.24f, Vector3.Zero, kit.Material(color, 2.5f));

        if (!state.IsEssence)
        {
            kit.Ring(orb, 0.34f, 0.38f, Vector3.Zero, kit.Material(color, 1.2f), new Vector3(70, 0, 0));
            kit.Cylinder(this, 0.7f, 0.6f, 0.1f, new Vector3(0, 0.05f, 0), kit.Material(new Color(0.35f, 0.33f, 0.32f)));
        }
    }

    /// <inheritdoc />
    public override void Show(EntityRecord record, double tick)
    {
        PickupState state = PickupState.Read(record.Values);
        Position = state.Position;
        orb.Visible = tick >= state.ReadyTick || state.IsEssence;
        orb.Position = new Vector3(0, 0.95f + (MathF.Sin((float)tick * 0.06f) * 0.12f), 0);
        orb.Rotation = new Vector3(0, (float)tick * 0.03f, 0);
    }
}
