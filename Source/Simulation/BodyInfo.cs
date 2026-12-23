namespace Markwardt.CombatSim;

/// <summary>What the motor needs to know about another fighter.</summary>
/// <param name="Position">The position of the feet.</param>
/// <param name="Yaw">Where the body faces.</param>
/// <param name="IsExposed">Whether the fighter is weak and reeling, and so open to an execution.</param>
internal readonly record struct BodyInfo(Vector3 Position, float Yaw, bool IsExposed = false)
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
}
