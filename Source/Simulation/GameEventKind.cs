namespace Markwardt.CombatSim;

/// <summary>Things that happen once and are worth showing.</summary>
internal enum GameEventKind
{
    /// <summary>A clean hit; the value is the damage.</summary>
    Hit,

    /// <summary>A blocked hit; the value is the damage let through.</summary>
    Block,

    /// <summary>A parried hit.</summary>
    Parry,

    /// <summary>A guard broken.</summary>
    GuardBreak,

    /// <summary>An attack evaded at the last moment, which readies a riposte.</summary>
    PerfectDodge,

    /// <summary>An attack turned by a counter stance.</summary>
    Counter,

    /// <summary>Someone was seized.</summary>
    Grab,

    /// <summary>A grab was broken.</summary>
    GrabBreak,

    /// <summary>Someone was thrown.</summary>
    Throw,

    /// <summary>Someone thrown or launched hit something solid; the value is the damage.</summary>
    WallSplat,

    /// <summary>Someone died; the source is the killer, or zero.</summary>
    Death,

    /// <summary>Someone entered the map.</summary>
    Spawn,

    /// <summary>A projectile ended; the value is its kind.</summary>
    Impact,

    /// <summary>A zone struck; the value is its kind.</summary>
    ZoneStrike,

    /// <summary>An orb was taken; the value is its kind.</summary>
    Pickup,

    /// <summary>A line of chat.</summary>
    Chat,

    /// <summary>A player joined.</summary>
    Join,

    /// <summary>A player left.</summary>
    Leave
}
