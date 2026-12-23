namespace Markwardt.CombatSim;

/// <summary>The bright ribbon a weapon leaves behind in a strike.</summary>
internal sealed partial class WeaponTrail : MeshInstance3D
{
    private readonly ImmediateMesh ribbon = new();
    private readonly List<(Vector3 Edge, Vector3 Tip, float Age)> samples = [];
    private readonly float life = 0.13f;
    private readonly int steps = 4;
    private readonly Color color;

    /// <summary>Makes a trail.</summary>
    /// <param name="color">Its color.</param>
    public WeaponTrail(Color color)
    {
        this.color = color;
        Mesh = ribbon;
        TopLevel = true;
        CastShadow = ShadowCastingSetting.Off;
        MaterialOverride = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = BaseMaterial3D.BlendModeEnum.Add,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            VertexColorUseAsAlbedo = true,
            AlbedoColor = Colors.White
        };
    }

    /// <summary>Lets the trail age, and grow while a strike goes on.</summary>
    /// <param name="isGrowing">Whether to add to it.</param>
    /// <param name="edge">The start of the weapon's edge.</param>
    /// <param name="tip">The end of the weapon.</param>
    /// <param name="delta">The seconds since the last call.</param>
    public void Advance(bool isGrowing, Vector3 edge, Vector3 tip, float delta)
    {
        for (int index = 0; index < samples.Count; index++)
        {
            samples[index] = samples[index] with { Age = samples[index].Age + delta };
        }

        samples.RemoveAll(sample => sample.Age > life);

        if (isGrowing)
        {
            samples.Add((edge, tip, 0));
        }

        ribbon.ClearSurfaces();
        GlobalTransform = Transform3D.Identity;

        if (samples.Count < 2)
        {
            return;
        }

        ribbon.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip);

        // The curve between the samples is guessed from their neighbors, since a fast swing covers much ground in a frame.
        for (int index = 0; index < samples.Count - 1; index++)
        {
            (Vector3 Edge, Vector3 Tip, float Age) before = samples[Math.Max(0, index - 1)];
            (Vector3 Edge, Vector3 Tip, float Age) from = samples[index];
            (Vector3 Edge, Vector3 Tip, float Age) to = samples[index + 1];
            (Vector3 Edge, Vector3 Tip, float Age) after = samples[Math.Min(samples.Count - 1, index + 2)];

            for (int step = 0; step <= steps; step++)
            {
                float share = step / (float)steps;
                Add(from.Edge.CubicInterpolate(to.Edge, before.Edge, after.Edge, share), from.Tip.CubicInterpolate(to.Tip, before.Tip, after.Tip, share), Mathf.Lerp(from.Age, to.Age, share));
            }
        }

        ribbon.SurfaceEnd();
    }

    private void Add(Vector3 edge, Vector3 tip, float age)
    {
        float strength = 1 - (age / life);
        ribbon.SurfaceSetColor(color with { A = 0.08f * strength });
        ribbon.SurfaceAddVertex(edge);
        ribbon.SurfaceSetColor(color with { A = 0.6f * strength });
        ribbon.SurfaceAddVertex(tip);
    }
}
