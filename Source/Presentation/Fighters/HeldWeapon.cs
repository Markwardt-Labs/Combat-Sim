namespace Markwardt.CombatSim;

/// <summary>How a weapon is carried: its models, where the hands are on it and how a fighter stands with it.</summary>
internal sealed record HeldWeapon
{
    /// <summary>The model in the right hand, or null for none.</summary>
    public string? Main { get; init; }

    /// <summary>The model in the left hand, or null for none.</summary>
    public string? Off { get; init; }

    /// <summary>Whether what the left hand carries is a shield, which is strapped on rather than gripped.</summary>
    public bool HasShield { get; init; }

    /// <summary>The model worn at the left hip, or null for none.</summary>
    public string? Worn { get; init; }

    /// <summary>How far the tip is from the origin of the model, which is where the main hand holds it unless <see cref="Slide"/> says otherwise, in meters.</summary>
    public required float Reach { get; init; }

    /// <summary>Where the part that strikes begins, as a share of the reach.</summary>
    public float Edge { get; init; } = 0.35f;

    /// <summary>
    /// Where the left hand holds on, in meters along the weapon from the origin of its model: above zero toward the butt, below
    /// zero toward the tip. Null for a weapon held in one hand.
    /// </summary>
    public float? Second { get; init; }

    /// <summary>Gets where the main hand waits at the ready, in the space of a body of standard height (x to its left, y up, z ahead), or null to leave the arm to the stance.</summary>
    public Vector3? Guard { get; init; }

    /// <summary>Gets where the weapon points at the ready.</summary>
    public Vector3 GuardPoint { get; init; } = new(0, 0.4f, 1);

    /// <summary>Gets where the weapon's edge faces at the ready.</summary>
    public Vector3 GuardEdge { get; init; } = Vector3.Down;

    /// <summary>How far the legs are straightened out of the stance toward standing, from 0 to 1: the stances of the library crouch lower than someone who only waits would.</summary>
    public float Rise { get; init; } = 0.4f;

    /// <summary>How the weapon is turned in the hand, in degrees: tipped up, turned about the line of the forearm and rolled about its own length.</summary>
    public Vector3 Turn { get; init; }

    /// <summary>How far up the weapon the main hand holds it, in meters from the origin of the model toward the tip.</summary>
    public float Slide { get; init; }

    /// <summary>The animation of standing ready.</summary>
    public required string Stance { get; init; }

    /// <summary>The moment of the stance to hold still, in seconds, or null to play it as a loop.</summary>
    public float? Still { get; init; }

    /// <summary>How much of the stance the arms keep while running, from 0 to 1.</summary>
    public float Carry { get; init; } = 0.7f;

    /// <summary>How firmly the hands are closed while standing ready, from 0 to 1.</summary>
    public float Grip { get; init; } = 1;
}
