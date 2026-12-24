namespace Markwardt.CombatSim;

/// <summary>Throws the particles of one kind of burst: all at once from wherever it is sent, or as a steady stream from something it is hung on.</summary>
internal sealed partial class BurstEmitter : GpuParticles3D
{
    /// <summary>Makes an emitter that is still.</summary>
    /// <param name="kit">What the effects are built from.</param>
    /// <param name="style">How its particles behave.</param>
    /// <param name="isSteady">Whether it streams for as long as it is on, and does not throw everything at once.</param>
    public BurstEmitter(EffectKit kit, BurstStyle style, bool isSteady)
    {
        process = kit.Process(style);
        Amount = style.Amount;
        Lifetime = style.Lifetime;
        OneShot = !isSteady;
        Explosiveness = isSteady ? 0 : 1;
        Emitting = false;
        LocalCoords = false;

        // The particles are moved with every picture and by its own time, since a fixed rate would let them stutter and lag behind.
        FixedFps = 0;
        Interpolate = false;
        ProcessMaterial = process;
        DrawPass1 = kit.Card;
        MaterialOverride = kit.Draw(style.Draw);
        CastShadow = ShadowCastingSetting.Off;
        VisibilityAabb = new Aabb(-Vector3.One * style.Reach, Vector3.One * (style.Reach * 2));
    }

    private readonly ShaderMaterial process;
    private readonly StringName from = "from";
    private readonly StringName to = "to";
    private readonly StringName ground = "ground";
    private readonly StringName travel = "travel";
    private readonly StringName spread = "spread";
    private readonly StringName direction = "direction";

    /// <summary>Sets the color the particles start and end with.</summary>
    /// <param name="start">The tint at the start of their lives.</param>
    /// <param name="end">The tint at the end.</param>
    public void Tint(Vector4 start, Vector4 end)
    {
        process.SetShaderParameter(from, start);
        process.SetShaderParameter(to, end);
    }

    /// <summary>Sets the height the particles bounce off or come to rest on.</summary>
    /// <param name="height">The height of the ground.</param>
    public void Ground(float height)
        => process.SetShaderParameter(ground, height);

    /// <summary>Sets how wide the cone is into which the particles are thrown.</summary>
    /// <param name="share">From nothing for a line along the direction to 1 for every direction.</param>
    public void Cone(float share)
        => process.SetShaderParameter(spread, share);

    /// <summary>Sets the direction a steady emitter throws its particles in.</summary>
    /// <param name="along">The direction, as the emitter itself is turned.</param>
    public void Aim(Vector3 along)
        => process.SetShaderParameter(direction, along);

    /// <summary>Tells a steady emitter how far it has come since the last picture, so that it leaves its particles all along that way.</summary>
    /// <param name="step">The way it came.</param>
    public void Follow(Vector3 step)
        => process.SetShaderParameter(travel, step);

    /// <summary>Throws a burst.</summary>
    /// <param name="place">From where.</param>
    /// <param name="direction">Along what.</param>
    /// <param name="power">How hard: 1 is what the style describes.</param>
    /// <param name="share">How many of its particles, from 0 to 1.</param>
    public void Throw(Vector3 place, Vector3 direction, float power, float share)
    {
        Vector3 up = direction.LengthSquared() > 0.0001f ? direction.Normalized() : Vector3.Up;
        Vector3 side = up.Cross(MathF.Abs(up.Y) < 0.99f ? Vector3.Up : Vector3.Right).Normalized();
        Transform = new Transform3D(new Basis(side * power, up * power, side.Cross(up) * power), place);
        AmountRatio = Math.Clamp(share, 0.04f, 1);
        Restart();
    }
}
