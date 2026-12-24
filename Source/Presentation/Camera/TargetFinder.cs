namespace Markwardt.CombatSim;

/// <summary>
/// Chooses who an attack goes for, so that the player only has to push toward an enemy instead of aiming: whoever is nearest in the
/// direction of movement, or else simply nearest.
/// </summary>
internal sealed class TargetFinder
{
    private readonly float strikeRange = 9;
    private readonly float shotRange = 38;

    /// <summary>Chooses a target for close combat.</summary>
    /// <param name="from">Where the player's fighter is.</param>
    /// <param name="wish">Where the player wants to go, or zero.</param>
    /// <param name="facing">Where the fighter faces.</param>
    /// <param name="others">Everyone else.</param>
    /// <returns>The target, or null.</returns>
    public ShownFighter? ForStrike(Vector3 from, Vector3 wish, float facing, IEnumerable<ShownFighter> others)
    {
        bool isPushing = wish.LengthSquared() > 0.05f;
        float yaw = isPushing ? Heading.Of(wish) : facing;
        return Best(others, other =>
        {
            Vector3 offset = Heading.Flat(other.Position - from);
            float distance = offset.Length();
            float angle = MathF.Abs(Heading.Wrap(Heading.Of(offset) - yaw));
            return distance > strikeRange || (isPushing && angle > 1.1f) ? null : distance + (angle * (isPushing ? 4 : 1.2f));
        });
    }

    /// <summary>Chooses a target for something thrown, shot or cast: whoever is closest to the middle of the picture.</summary>
    /// <param name="from">Where the player's fighter is.</param>
    /// <param name="look">The direction of the camera.</param>
    /// <param name="arena">The map, whose walls hide people.</param>
    /// <param name="others">Everyone else.</param>
    /// <returns>The target, or null.</returns>
    public ShownFighter? ForShot(Vector3 from, Vector3 look, Arena arena, IEnumerable<ShownFighter> others)
        => Best(others, other =>
        {
            Vector3 offset = other.Position - from;
            float distance = offset.Length();
            float angle = MathF.Abs(Heading.Wrap(Heading.Of(offset) - Heading.Of(look)));
            Vector3 eye = new(0, 1.3f, 0);
            return distance > shotRange || angle > 0.6f || !arena.IsClear(from + eye, other.Position + eye) ? null : (angle * 30) + (distance * 0.5f);
        });

    /// <summary>Chooses whoever comes next on one side of someone in the picture, for moving a lock on.</summary>
    /// <param name="eye">Where the camera is.</param>
    /// <param name="center">Where the one in the picture stands.</param>
    /// <param name="from">Where the player's fighter is.</param>
    /// <param name="side">The side to look on: 1 for the right, -1 for the left.</param>
    /// <param name="range">How far from the player's fighter someone may be.</param>
    /// <param name="others">Everyone else.</param>
    /// <returns>The target, or null when nobody is on that side.</returns>
    public ShownFighter? Beside(Vector3 eye, Vector3 center, Vector3 from, int side, float range, IEnumerable<ShownFighter> others)
    {
        float toward = Heading.Of(center - eye);
        return Best(others, other =>
        {
            // A turn to the right lowers the yaw, so the right side is the one of the smaller angles.
            float angle = -side * Heading.Wrap(Heading.Of(other.Position - eye) - toward);
            return other.Position.DistanceTo(from) > range || angle < 0.02f || angle > 2 ? null : angle;
        });
    }

    private ShownFighter? Best(IEnumerable<ShownFighter> others, Func<ShownFighter, float?> judge)
    {
        ShownFighter? best = null;
        float lowest = float.MaxValue;

        foreach (ShownFighter other in others)
        {
            if (!other.IsOwn && other.State.IsAlive && judge(other) is { } score && score < lowest)
            {
                lowest = score;
                best = other;
            }
        }

        return best;
    }
}
