namespace Markwardt.CombatSim;

/// <summary>The ribbon of light a weapon leaves in the air while it strikes. It is rebuilt with every picture from where the edge was in the last moments, and its shader gives it the keen line of the tip and a body that fades and tears.</summary>
internal sealed partial class WeaponTrail : MeshInstance3D
{
    /// <summary>Makes a trail with nothing in it.</summary>
    /// <param name="kit">What the effects are built from.</param>
    public WeaponTrail(EffectKit kit)
    {
        this.kit = kit;
        Mesh = ribbon;
        TopLevel = true;
        CastShadow = ShadowCastingSetting.Off;
        MaterialOverride = kit.Look("Trail");
        kit.Shape(this, new Vector4(GD.Randf() * 10, 0.05f, 0.26f, 0));
    }

    private readonly EffectKit kit;
    private readonly ImmediateMesh ribbon = new();
    private readonly (Vector3 Edge, Vector3 Tip, float Age)[] samples = new (Vector3 Edge, Vector3 Tip, float Age)[32];
    private readonly float life = 0.18f;
    private readonly float turn = 0.11f;
    private readonly int most = 14;
    private int first;
    private int count;
    private bool isDrawn;
    private Vector4 tone;

    /// <summary>Lets the trail age, and grow while a strike goes on.</summary>
    /// <param name="isGrowing">Whether to add to it.</param>
    /// <param name="edge">The start of the weapon's edge.</param>
    /// <param name="tip">The end of the weapon.</param>
    /// <param name="delta">The seconds since the last call.</param>
    /// <param name="tint">The light it is drawn in.</param>
    public void Advance(bool isGrowing, Vector3 edge, Vector3 tip, float delta, Vector4 tint)
    {
        for (int index = 0; index < count; index++)
        {
            samples[(first + index) % samples.Length].Age += delta;
        }

        while (count > 0 && samples[first].Age > life)
        {
            first = (first + 1) % samples.Length;
            count--;
        }

        if (isGrowing)
        {
            if (count == samples.Length)
            {
                first = (first + 1) % samples.Length;
                count--;
            }

            samples[(first + count) % samples.Length] = (edge, tip, 0);
            count++;

            if (tint != tone)
            {
                tone = tint;
                kit.Paint(this, tint);
            }
        }

        if (count < 2)
        {
            if (isDrawn)
            {
                ribbon.ClearSurfaces();
                isDrawn = false;
            }

            return;
        }

        ribbon.ClearSurfaces();
        GlobalTransform = Transform3D.Identity;
        ribbon.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip);

        // A fast swing covers a wide angle in one picture. Between two samples the weapon is therefore turned, not slid, and in as many steps as the angle needs: the tip then draws an arc where sliding would leave the flat side of a polygon.
        for (int index = 0; index < count - 1; index++)
        {
            (Vector3 Edge, Vector3 Tip, float Age) before = At(Math.Max(0, index - 1));
            (Vector3 Edge, Vector3 Tip, float Age) from = At(index);
            (Vector3 Edge, Vector3 Tip, float Age) to = At(index + 1);
            (Vector3 Edge, Vector3 Tip, float Age) after = At(Math.Min(count - 1, index + 2));
            Vector3 fromBlade = from.Tip - from.Edge;
            Vector3 toBlade = to.Tip - to.Edge;
            bool canTurn = fromBlade.LengthSquared() > 0.0001f && toBlade.LengthSquared() > 0.0001f;
            int steps = canTurn ? Math.Clamp((int)MathF.Ceiling(fromBlade.AngleTo(toBlade) / turn), 1, most) : 1;

            for (int step = index == 0 ? 0 : 1; step <= steps; step++)
            {
                float share = step / (float)steps;
                float old = Math.Clamp(Mathf.Lerp(from.Age, to.Age, share) / life, 0, 1);
                Vector3 root = from.Edge.CubicInterpolate(to.Edge, before.Edge, after.Edge, share);
                ribbon.SurfaceSetUV(new Vector2(old, 0));
                ribbon.SurfaceAddVertex(root);
                ribbon.SurfaceSetUV(new Vector2(old, 1));
                ribbon.SurfaceAddVertex(root + (canTurn ? fromBlade.Slerp(toBlade, share) : fromBlade.Lerp(toBlade, share)));
            }
        }

        ribbon.SurfaceEnd();
        isDrawn = true;
    }

    private (Vector3 Edge, Vector3 Tip, float Age) At(int index)
        => samples[(first + index) % samples.Length];
}
