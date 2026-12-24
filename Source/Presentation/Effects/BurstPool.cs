namespace Markwardt.CombatSim;

/// <summary>A few emitters of one kind of burst that take turns, so that a burst costs nothing to start and the oldest one gives way when all are busy.</summary>
internal sealed partial class BurstPool : Node3D
{
    /// <summary>Makes the emitters.</summary>
    /// <param name="kit">What the effects are built from.</param>
    /// <param name="style">How the particles behave.</param>
    /// <param name="size">How many bursts can be in the air at once.</param>
    public BurstPool(EffectKit kit, BurstStyle style, int size)
    {
        emitters = new BurstEmitter[size];

        for (int index = 0; index < size; index++)
        {
            emitters[index] = new BurstEmitter(kit, style, false);
            AddChild(emitters[index]);
        }
    }

    private readonly BurstEmitter[] emitters;
    private int next;

    /// <summary>Throws a burst.</summary>
    /// <param name="place">From where.</param>
    /// <param name="direction">Along what.</param>
    /// <param name="cone">How wide the cone about the direction is, from nothing to 1 for every direction.</param>
    /// <param name="power">How hard: 1 is what the style describes.</param>
    /// <param name="start">The tint of the particles at the start of their lives.</param>
    /// <param name="end">The tint at the end.</param>
    /// <param name="ground">The height they bounce off or come to rest on.</param>
    /// <param name="share">How many of the particles, from 0 to 1.</param>
    public void Throw(Vector3 place, Vector3 direction, float cone, float power, Vector4 start, Vector4 end, float ground, float share = 1)
    {
        BurstEmitter emitter = emitters[next];
        next = (next + 1) % emitters.Length;
        emitter.Tint(start, end);
        emitter.Ground(ground);
        emitter.Cone(cone);
        emitter.Throw(place, direction, power, share);
    }
}
