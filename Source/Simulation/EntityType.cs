namespace Markwardt.CombatSim;

/// <summary>The kinds of things in a <see cref="WorldFrame"/>.</summary>
internal enum EntityType
{
    /// <summary>A <see cref="FighterState"/>.</summary>
    Fighter,

    /// <summary>A <see cref="ProjectileState"/>.</summary>
    Projectile,

    /// <summary>A <see cref="ZoneState"/>.</summary>
    Zone,

    /// <summary>A <see cref="PickupState"/>.</summary>
    Pickup
}
