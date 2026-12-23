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
