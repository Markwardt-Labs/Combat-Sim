namespace Markwardt.CombatSim;

/// <summary>What the motor needs to know about another fighter.</summary>
/// <param name="Position">The position of the feet.</param>
/// <param name="Yaw">Where the body faces.</param>
/// <param name="IsExposed">Whether the fighter is weak and reeling, and so open to an execution.</param>
/// <param name="Drift">How it moved over the ground lately, in meters per second, for whoever has to reckon where it is by now.</param>
internal readonly record struct BodyInfo(Vector3 Position, float Yaw, bool IsExposed = false, Vector3 Drift = default)
{
    /// <summary>Describes a fighter.</summary>
    /// <param name="state">The fighter.</param>
    /// <param name="content">The game content.</param>
    /// <returns>The description.</returns>
    public static BodyInfo Of(FighterState state, IGameContent content)
        => new(
            state.Position,
            state.Yaw,
            state.Action is FighterAction.Stagger or FighterAction.Parried or FighterAction.GuardBroken && state.Health <= content.Classes[(int)state.Class].Health * 0.25f);

    /// <summary>Reckons where the fighter is a while later if it goes on as it went.</summary>
    /// <param name="seconds">How much later.</param>
    /// <returns>The description at that time.</returns>
    public BodyInfo After(float seconds)
        => this with { Position = Position + (Drift * seconds) };
}
