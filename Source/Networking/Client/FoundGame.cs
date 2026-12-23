namespace Markwardt.CombatSim;

/// <summary>A game found on the local network.</summary>
/// <param name="Address">The host's address.</param>
/// <param name="Name">The game's name.</param>
/// <param name="Players">How many people play.</param>
/// <param name="Capacity">How many can.</param>
/// <param name="IsCompatible">Whether it runs the same version.</param>
internal sealed record FoundGame(IPEndPoint Address, string Name, int Players, int Capacity, bool IsCompatible);
