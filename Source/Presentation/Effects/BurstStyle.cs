namespace Markwardt.CombatSim;

/// <summary>How one kind of burst behaves: how many particles it throws, how they fly and how they are drawn. What changes from use to use (place, direction, force and color) is not part of it.</summary>
internal sealed record BurstStyle
{
    /// <summary>The most particles one burst throws.</summary>
    public required int Amount { get; init; }

    /// <summary>The seconds the longest lived particle lasts.</summary>
    public required float Lifetime { get; init; }

    /// <summary>How the particles are drawn.</summary>
    public BurstDraw Draw { get; init; }

    /// <summary>The lowest and the highest speed a particle starts with, in meters a second at a force of one.</summary>
    public Vector2 Speed { get; init; } = new(2, 6);

    /// <summary>How far from the middle a particle may start, in meters at a force of one.</summary>
    public float Radius { get; init; } = 0.05f;

    /// <summary>How much of the speed along the direction is taken away, which at 1 leaves a flat ring around it.</summary>
    public float Squash { get; init; }

    /// <summary>What pulls on the particles, in meters a second squared: gravity for sparks, a lift for embers.</summary>
    public Vector3 Pull { get; init; } = new(0, -12, 0);

    /// <summary>How quickly the air slows the particles.</summary>
    public float Drag { get; init; } = 1;

    /// <summary>How strongly the particles wander.</summary>
    public float Swirl { get; init; }

    /// <summary>How much of its speed a particle keeps when it bounces off the ground.</summary>
    public float Bounce { get; init; } = 0.35f;

    /// <summary>The smallest and the largest width of a particle in meters.</summary>
    public Vector2 Size { get; init; } = new(0.02f, 0.05f);

    /// <summary>How much of the force of a burst goes into the size of its particles, from 0 to 1.</summary>
    public float Swell { get; init; }

    /// <summary>How long a particle is drawn for its speed, in seconds of flight.</summary>
    public float Stretch { get; init; } = 0.03f;

    /// <summary>How much of its width a particle has lost at the end of its life, from 0 to 1.</summary>
    public float Shrink { get; init; } = 1;

    /// <summary>How many times its width a particle gains over its life.</summary>
    public float Grow { get; init; }

    /// <summary>The share of its life over which a particle fades in, which keeps a puff from popping up.</summary>
    public float Rise { get; init; }

    /// <summary>The shortest and the longest life of a particle as shares of the lifetime.</summary>
    public Vector2 Life { get; init; } = new(0.5f, 1);

    /// <summary>How far around the emitter the particles are still drawn, in meters.</summary>
    public float Reach { get; init; } = 9;
}
