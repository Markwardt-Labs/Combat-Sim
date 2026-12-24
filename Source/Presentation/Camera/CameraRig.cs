namespace Markwardt.CombatSim;

/// <summary>
/// The camera of a character action game: centered behind the fighter at some distance, turning by itself to follow the run, and
/// easily overruled by the mouse or stick. When locked on it keeps both fighters in the picture.
/// </summary>
internal sealed partial class CameraRig : Camera3D
{
    private readonly float distance = 5.3f;
    private readonly float pivotHeight = 1.5f;
    private readonly float usualFov = 60;
    private readonly float lockAside = 0.45f;
    private float yaw;
    private float pitch = -0.24f;
    private float shownDistance = 5.3f;
    private Vector3 pivot;
    private bool isPlaced;
    private float shake;
    private float punch;
    private float idleLook;

    // Two lights that fall on fighters alone keep them readable in the dusk: one from beyond them for an edge, a faint one from the camera.
    private readonly OmniLight3D rim = new()
    {
        TopLevel = true,
        LightColor = new Color(0.74f, 0.86f, 1),
        LightEnergy = 3.2f,
        LightSpecular = 0.8f,
        OmniRange = 11,
        OmniAttenuation = 0.6f,
        LightCullMask = RenderLayers.Fighters,
        LightVolumetricFogEnergy = 0
    };

    private readonly OmniLight3D fill = new()
    {
        TopLevel = true,
        LightColor = new Color(1, 0.93f, 0.85f),
        LightEnergy = 0.7f,
        LightSpecular = 0.2f,
        OmniRange = 14,
        OmniAttenuation = 0.5f,
        LightCullMask = RenderLayers.Fighters,
        LightVolumetricFogEnergy = 0
    };

    /// <summary>The yaw of the picture.</summary>
    public float Yaw => yaw;

    /// <summary>The direction of the picture.</summary>
    public Vector3 Look => Heading.Aim(yaw, pitch);

    /// <inheritdoc />
    public override void _Ready()
    {
        AddChild(rim);
        AddChild(fill);
    }

    /// <summary>Points the camera somewhere at once.</summary>
    /// <param name="direction">The yaw to look along.</param>
    public void Face(float direction)
    {
        yaw = direction;
        pitch = -0.24f;
        isPlaced = false;
    }

    /// <summary>Turns the camera by hand.</summary>
    /// <param name="turn">The turn in radians, right and down positive.</param>
    public void Turn(Vector2 turn)
    {
        if (turn != Vector2.Zero)
        {
            yaw = Heading.Wrap(yaw - turn.X);
            pitch = Math.Clamp(pitch - turn.Y, -1.2f, 0.55f);
            idleLook = 0;
        }
    }

    /// <summary>Shakes the picture.</summary>
    /// <param name="strength">How much, up to about one.</param>
    public void Shake(float strength)
        => shake = MathF.Min(1, MathF.Max(shake, strength));

    /// <summary>Pulls the picture closer for a moment, for the big hits.</summary>
    /// <param name="degrees">How much.</param>
    public void Punch(float degrees)
        => punch = MathF.Max(punch, degrees);

    /// <summary>Follows a fighter.</summary>
    /// <param name="own">The fighter.</param>
    /// <param name="locked">Who is locked on, or null.</param>
    /// <param name="arena">The map, whose walls the camera stays in front of.</param>
    /// <param name="delta">The seconds since the last call.</param>
    public void Follow(ShownFighter own, ShownFighter? locked, Arena arena, float delta)
    {
        Vector3 wanted = own.Position + new Vector3(0, pivotHeight, 0);
        idleLook += delta;

        if (!isPlaced)
        {
            pivot = wanted;
            isPlaced = true;
        }

        // Height follows more slowly than place, so that jumps are seen instead of cancelled out.
        pivot.X = Mathf.Lerp(pivot.X, wanted.X, 1 - MathF.Exp(-18 * delta));
        pivot.Z = Mathf.Lerp(pivot.Z, wanted.Z, 1 - MathF.Exp(-18 * delta));
        pivot.Y = Mathf.Lerp(pivot.Y, wanted.Y, 1 - MathF.Exp(-7 * delta));

        if (locked is { } target)
        {
            Vector3 offset = Heading.Flat(target.Position - own.Position);

            if (offset.Length() > 0.8f)
            {
                // From straight behind, the own fighter hides whoever stands close in front of it. So up close the camera keeps to the side of that line it is on already, and both are seen next to each other.
                float along = Heading.Of(offset);
                float aside = lockAside * (1 - Math.Clamp((offset.Length() - 2) / 4, 0, 1));
                float goal = along + (Heading.Wrap(yaw - along) >= 0 ? aside : -aside);
                yaw = Heading.Wrap(yaw + (Heading.Wrap(goal - yaw) * (1 - MathF.Exp(-7 * delta))));
            }

            pitch = Mathf.Lerp(pitch, -0.26f, 1 - MathF.Exp(-3 * delta));
        }
        else if (idleLook > 1.2f && own.State.Action is FighterAction.None or FighterAction.WallRun)
        {
            Drift(own, delta);
        }

        Place(arena, delta);
    }

    /// <summary>Circles a place, for when there is nothing to follow.</summary>
    /// <param name="arena">The map.</param>
    /// <param name="delta">The seconds since the last call.</param>
    public void Circle(Arena arena, float delta)
    {
        pivot = new Vector3(0, arena.TerrainHeight(0, 0) + 3, 0);
        yaw = Heading.Wrap(yaw + (delta * 0.1f));
        Place(arena, delta);
    }

    // Swings behind a running fighter, but not when it runs toward the camera.
    private void Drift(ShownFighter own, float delta)
    {
        Vector3 velocity = Heading.Flat(own.State.Velocity);

        if (velocity.Length() < 3)
        {
            return;
        }

        float angle = Heading.Wrap(Heading.Of(velocity) - yaw);
        float strength = MathF.Sin(MathF.Min(MathF.Abs(angle), MathF.PI)) * 0.9f;
        yaw = Heading.Wrap(yaw + (MathF.Sign(angle) * strength * delta));
        pitch = Mathf.Lerp(pitch, -0.24f, 1 - MathF.Exp(-0.8f * delta));
    }

    private void Place(Arena arena, float delta)
    {
        Vector3 back = -Look;
        float clear = MathF.Max(0.8f, arena.Cast(pivot, back, distance + 0.4f) - 0.4f);
        shownDistance = clear < shownDistance ? clear : Mathf.Lerp(shownDistance, clear, 1 - MathF.Exp(-4 * delta));
        shake = MathF.Max(0, shake - (delta * 3.2f));
        punch *= MathF.Exp(-7 * delta);
        float strength = shake * shake * 0.22f;
        Vector3 jolt = new((float)GD.RandRange(-strength, strength), (float)GD.RandRange(-strength, strength), 0);
        Position = pivot + (back * shownDistance) + (Basis * jolt);
        Position = Position with { Y = MathF.Max(Position.Y, arena.TerrainHeight(Position.X, Position.Z) + 0.3f) };
        Rotation = new Vector3(pitch, yaw, jolt.X * 0.25f);
        Fov = usualFov - punch;
        rim.GlobalPosition = pivot + (Heading.Forward(yaw) * 3.4f) + (Heading.Right(yaw) * 1.6f) + new Vector3(0, 2.4f, 0);
        fill.GlobalPosition = Position + new Vector3(0, 0.8f, 0);
    }
}
