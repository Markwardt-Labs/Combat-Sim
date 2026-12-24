namespace Markwardt.CombatSim;

/// <summary>What is added to the animation of a strike by posing limbs directly, for what no animation has.</summary>
internal enum SwingOverlay
{
    /// <summary>Nothing is added.</summary>
    None,

    /// <summary>The weapon is drawn back and driven straight ahead.</summary>
    Thrust,

    /// <summary>A leg comes up and snaps out ahead.</summary>
    Kick,

    /// <summary>A leg is held out ahead through the air.</summary>
    FlyingKick,

    /// <summary>Both arms go up, as to call something down.</summary>
    Raise,

    /// <summary>The weapon is driven down into the ground.</summary>
    Plunge
}
