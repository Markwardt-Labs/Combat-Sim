namespace Markwardt.CombatSim;

/// <summary>What a player brings into a life.</summary>
/// <param name="Class">The class.</param>
/// <param name="Primary">The weapon in hand at first.</param>
/// <param name="Secondary">The weapon to switch to.</param>
internal readonly record struct Loadout(ClassKind Class, WeaponKind Primary, WeaponKind Secondary)
{
    /// <summary>Replaces values that do not exist, for loadouts off the network or from an old settings file.</summary>
    /// <returns>A legal loadout.</returns>
    public Loadout Sanitize()
        => new(
            Enum.IsDefined(Class) ? Class : ClassKind.Knight,
            Enum.IsDefined(Primary) ? Primary : WeaponKind.Longsword,
            Enum.IsDefined(Secondary) ? Secondary : WeaponKind.Longbow);
}
