namespace Markwardt.CombatSim;

/// <summary>
/// Tells a quick sideways pull of the mouse or push of the stick from looking around, which is how a lock moves on to the next
/// enemy without a button of its own.
/// </summary>
internal sealed class FlickReader
{
    private readonly float needed = 1.2f;
    private readonly float memory = 0.1f;
    private readonly float rest = 0.25f;
    private readonly float pushed = 0.8f;
    private readonly float released = 0.5f;
    private float pulled;
    private float wait;
    private bool isHeld;

    /// <summary>Takes in a move of the mouse.</summary>
    /// <param name="turn">How far it would turn the camera, in radians and right positive, so that the speed the player has set counts and not the mouse.</param>
    public void Pull(float turn)
        => pulled += turn;

    /// <summary>Tells whether the player flicked since the last call.</summary>
    /// <param name="stick">How far the stick is pushed sideways, from -1 to 1.</param>
    /// <param name="delta">The seconds since the last call.</param>
    /// <returns>1 for a flick to the right, -1 for one to the left, 0 for none.</returns>
    public int Read(float stick, float delta)
    {
        int side = 0;
        wait = MathF.Max(0, wait - delta);

        if (MathF.Abs(stick) < released)
        {
            isHeld = false;
        }
        else if (MathF.Abs(stick) > pushed && !isHeld)
        {
            isHeld = true;
            side = MathF.Sign(stick);
        }

        if (side == 0 && wait <= 0 && MathF.Abs(pulled) > needed)
        {
            side = MathF.Sign(pulled);
        }

        if (side != 0)
        {
            pulled = 0;
            wait = rest;
        }

        // Only a pull that comes all at once adds up: what the mouse did a moment ago is soon forgotten.
        pulled *= MathF.Exp(-delta / memory);
        return side;
    }
}
