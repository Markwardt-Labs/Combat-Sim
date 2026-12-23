namespace Markwardt.CombatSim;

/// <summary>Who plays a fighter.</summary>
/// <param name="Name">The player's name.</param>
/// <param name="IsBot">Whether the computer plays it.</param>
internal readonly record struct RosterName(string Name, bool IsBot);
