namespace Markwardt.CombatSim;

/// <summary>What a fighter is doing.</summary>
internal enum FighterAction
{
    /// <summary>Free to move and act.</summary>
    None,

    /// <summary>Performing a move, which <see cref="FighterState.MoveId"/> names.</summary>
    Move,

    /// <summary>Guarding.</summary>
    Block,

    /// <summary>Dodging.</summary>
    Dodge,

    /// <summary>Changing weapons.</summary>
    Swap,

    /// <summary>Reeling from a hit.</summary>
    Stagger,

    /// <summary>Reeling from being parried.</summary>
    Parried,

    /// <summary>Reeling with a broken guard.</summary>
    GuardBroken,

    /// <summary>Thrown through the air.</summary>
    Launched,

    /// <summary>Lying on the ground.</summary>
    Knockdown,

    /// <summary>Getting up, untouchable.</summary>
    GetUp,

    /// <summary>Holding someone.</summary>
    Grabbing,

    /// <summary>Held by someone.</summary>
    Grabbed,

    /// <summary>Running up or along a wall.</summary>
    WallRun,

    /// <summary>Falling head first with someone caught in the air.</summary>
    Dropping,

    /// <summary>Waiting to respawn.</summary>
    Dead
}
