namespace Markwardt.CombatSim;

/// <summary>A solid piece of scenery: an upright cylinder, or a box turned about the vertical.</summary>
internal sealed record Prop
{
    /// <summary>What it is.</summary>
    public required PropKind Kind { get; init; }

    /// <summary>The middle of its foot.</summary>
    public required Vector3 Position { get; init; }

    /// <summary>Half its width, or the radius of a cylinder.</summary>
    public required float HalfWidth { get; init; }

    /// <summary>Half its depth, or zero for a cylinder.</summary>
    public float HalfDepth { get; init; }

    /// <summary>Its height.</summary>
    public required float Height { get; init; }

    /// <summary>Its turn about the vertical.</summary>
    public float Yaw { get; init; }

    /// <summary>Whether it is a cylinder.</summary>
    public bool IsRound => HalfDepth <= 0;

    /// <summary>The height of its top.</summary>
    public float Top => Position.Y + Height;

    /// <summary>The radius of the circle around its foot.</summary>
    public float Reach => IsRound ? HalfWidth : MathF.Sqrt((HalfWidth * HalfWidth) + (HalfDepth * HalfDepth));

    /// <summary>Turns a world position into the prop's own axes.</summary>
    /// <param name="position">The world position.</param>
    /// <returns>The position relative to the foot, with X along the width and Z along the depth.</returns>
    public Vector3 ToLocal(Vector3 position)
    {
        Vector3 offset = position - Position;
        return new Vector3(offset.Dot(Heading.Right(Yaw)), offset.Y, -offset.Dot(Heading.Forward(Yaw)));
    }

    /// <summary>Turns a direction in the prop's own axes into a world direction.</summary>
    /// <param name="local">The local direction.</param>
    /// <returns>The world direction.</returns>
    public Vector3 ToWorld(Vector3 local)
        => (Heading.Right(Yaw) * local.X) + new Vector3(0, local.Y, 0) - (Heading.Forward(Yaw) * local.Z);

    /// <summary>Gets whether a point seen from above lies on the prop.</summary>
    /// <param name="position">The world position.</param>
    /// <param name="margin">Extra room around the prop.</param>
    /// <returns>Whether it does.</returns>
    public bool Covers(Vector3 position, float margin = 0)
    {
        Vector3 local = ToLocal(position);
        return IsRound
            ? (local.X * local.X) + (local.Z * local.Z) <= (HalfWidth + margin) * (HalfWidth + margin)
            : MathF.Abs(local.X) <= HalfWidth + margin && MathF.Abs(local.Z) <= HalfDepth + margin;
    }
}
