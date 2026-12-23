namespace Markwardt.CombatSim;

/// <summary>
/// The joints of a fighter in degrees. Positive X raises a limb forward and bends an elbow, negative X bends a knee and leans the
/// body forward, positive Y turns left, and positive Z spreads the right arm.
/// </summary>
internal sealed record Pose
{
    /// <summary>How far the hips are moved, in meters.</summary>
    public Vector3 Offset { get; init; }

    /// <summary>The hips, which carry everything else.</summary>
    public Vector3 Hips { get; init; }

    /// <summary>The chest.</summary>
    public Vector3 Torso { get; init; }

    /// <summary>The head.</summary>
    public Vector3 Head { get; init; }

    /// <summary>The right shoulder.</summary>
    public Vector3 ArmRight { get; init; }

    /// <summary>The bend of the right elbow.</summary>
    public float ElbowRight { get; init; }

    /// <summary>The right wrist, which holds the weapon.</summary>
    public Vector3 HandRight { get; init; }

    /// <summary>The left shoulder.</summary>
    public Vector3 ArmLeft { get; init; }

    /// <summary>The bend of the left elbow.</summary>
    public float ElbowLeft { get; init; }

    /// <summary>The left wrist.</summary>
    public Vector3 HandLeft { get; init; }

    /// <summary>The right hip joint.</summary>
    public Vector3 LegRight { get; init; }

    /// <summary>The bend of the right knee.</summary>
    public float KneeRight { get; init; }

    /// <summary>The left hip joint.</summary>
    public Vector3 LegLeft { get; init; }

    /// <summary>The bend of the left knee.</summary>
    public float KneeLeft { get; init; }

    /// <summary>Mixes this pose with another.</summary>
    /// <param name="other">The other pose.</param>
    /// <param name="weight">The share of the other pose.</param>
    /// <returns>The mixed pose.</returns>
    public Pose Blend(Pose other, float weight)
        => new()
        {
            Offset = Offset.Lerp(other.Offset, weight),
            Hips = Hips.Lerp(other.Hips, weight),
            Torso = Torso.Lerp(other.Torso, weight),
            Head = Head.Lerp(other.Head, weight),
            ArmRight = ArmRight.Lerp(other.ArmRight, weight),
            ElbowRight = Mathf.Lerp(ElbowRight, other.ElbowRight, weight),
            HandRight = HandRight.Lerp(other.HandRight, weight),
            ArmLeft = ArmLeft.Lerp(other.ArmLeft, weight),
            ElbowLeft = Mathf.Lerp(ElbowLeft, other.ElbowLeft, weight),
            HandLeft = HandLeft.Lerp(other.HandLeft, weight),
            LegRight = LegRight.Lerp(other.LegRight, weight),
            KneeRight = Mathf.Lerp(KneeRight, other.KneeRight, weight),
            LegLeft = LegLeft.Lerp(other.LegLeft, weight),
            KneeLeft = Mathf.Lerp(KneeLeft, other.KneeLeft, weight)
        };

    /// <summary>Keeps this pose's upper body on another pose's legs.</summary>
    /// <param name="lower">The pose to take the legs from.</param>
    /// <returns>The combined pose.</returns>
    public Pose OnLegsOf(Pose lower)
        => this with
        {
            Offset = lower.Offset,
            LegRight = lower.LegRight,
            KneeRight = lower.KneeRight,
            LegLeft = lower.LegLeft,
            KneeLeft = lower.KneeLeft
        };
}
