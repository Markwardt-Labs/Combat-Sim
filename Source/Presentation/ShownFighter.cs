namespace Markwardt.CombatSim;

/// <summary>A fighter as it is to be shown in one frame.</summary>
/// <param name="Id">The entity id.</param>
/// <param name="State">Its state.</param>
/// <param name="Position">Where to show it, between ticks.</param>
/// <param name="Yaw">Where it faces, between ticks.</param>
/// <param name="Tick">The time it is shown at.</param>
/// <param name="IsOwn">Whether it is the player's.</param>
internal readonly record struct ShownFighter(int Id, FighterState State, Vector3 Position, float Yaw, double Tick, bool IsOwn)
{
    /// <summary>How long the current action has been going on, in ticks.</summary>
    public float Elapsed => MathF.Max(0, (float)(Tick - State.ActionTick));
}
