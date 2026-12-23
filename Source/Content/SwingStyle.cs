namespace Markwardt.CombatSim;

/// <summary>The animation family of a move.</summary>
internal enum SwingStyle
{
    /// <summary>A horizontal cut from right to left.</summary>
    SlashLeft,

    /// <summary>A horizontal cut from left to right.</summary>
    SlashRight,

    /// <summary>A cut from above.</summary>
    Overhead,

    /// <summary>A rising cut.</summary>
    Uppercut,

    /// <summary>A straight stab.</summary>
    Thrust,

    /// <summary>A full turn.</summary>
    Spin,

    /// <summary>A right fist.</summary>
    PunchRight,

    /// <summary>A left fist.</summary>
    PunchLeft,

    /// <summary>A front kick.</summary>
    Kick,

    /// <summary>A flying kick.</summary>
    FlyingKick,

    /// <summary>Both arms pushed forward to cast.</summary>
    Cast,

    /// <summary>One arm raised to call something down.</summary>
    Raise,

    /// <summary>A bow drawn and loosed.</summary>
    Shoot,

    /// <summary>A shield held out in front.</summary>
    Bash,

    /// <summary>A reach with both hands.</summary>
    Grab,

    /// <summary>A low guard waiting to counter.</summary>
    Stance,

    /// <summary>A weapon driven down while falling.</summary>
    Plunge
}
