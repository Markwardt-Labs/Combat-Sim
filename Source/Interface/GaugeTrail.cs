namespace Markwardt.CombatSim;

/// <summary>Remembers how full a gauge was a moment ago: after a loss it holds still for a moment, then follows the gauge down.</summary>
internal sealed class GaugeTrail
{
    private readonly float holdTime = 0.45f;
    private readonly float fallRate = 0.55f;
    private float last;
    private float hold;

    /// <summary>How full the gauge was a moment ago, from 0 to 1.</summary>
    public float Share { get; private set; }

    /// <summary>Takes note of how full the gauge is now.</summary>
    /// <param name="share">How full it is, from 0 to 1.</param>
    /// <param name="delta">The seconds since the last call.</param>
    /// <returns>How full it was a moment ago.</returns>
    public float Follow(float share, float delta)
    {
        // Every new loss makes it wait again, so that a string of hits shows as one piece.
        if (share < last - 0.001f)
        {
            hold = holdTime;
        }

        last = share;

        if (share >= Share)
        {
            Share = share;
        }
        else if (hold > 0)
        {
            hold -= delta;
        }
        else
        {
            Share = MathF.Max(share, Share - (fallRate * delta));
        }

        return Share;
    }
}
