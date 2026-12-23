namespace Markwardt.CombatSim;

/// <summary>The stage of a client's connection.</summary>
internal enum ClientStatus
{
    /// <summary>Asking to join.</summary>
    Connecting,

    /// <summary>In the game.</summary>
    Playing,

    /// <summary>Over, for the reason in <see cref="GameClient.CloseReason"/>.</summary>
    Closed
}
