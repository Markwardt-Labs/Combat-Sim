namespace Markwardt.CombatSim;

/// <summary>Knows how each weapon is carried.</summary>
internal sealed class WeaponRack
{
    private readonly Dictionary<WeaponKind, HeldWeapon> held = new()
    {
        [WeaponKind.Longsword] = new HeldWeapon { Main = "Weapons/Longsword", Reach = 1.3f, Second = 0.11f, Stance = "UAL1/Sword_Idle", Rise = 0.7f, Guard = new Vector3(-0.1f, 1.02f, 0.3f), GuardPoint = new Vector3(0.08f, 0.5f, 1) },
        [WeaponKind.SwordAndShield] = new HeldWeapon { Main = "Weapons/ArmingSword", Off = "Weapons/KiteShield", HasShield = true, Reach = 0.9f, Stance = "UAL2/Idle_Shield", Carry = 0.85f, Guard = new Vector3(-0.32f, 1, 0.16f), GuardPoint = new Vector3(0.12f, 0.5f, 1) },
        [WeaponKind.Greataxe] = new HeldWeapon { Main = "Weapons/Greataxe", Reach = 1.05f, Edge = 0.72f, Second = 0.3f, Stance = "UAL1/Sword_Idle", Rise = 0.6f, Guard = new Vector3(-0.05f, 1.12f, 0.35f), GuardPoint = new Vector3(-0.59f, 0.59f, 0.54f), GuardEdge = new Vector3(0, -0.5f, 1) },
        [WeaponKind.Longbow] = new HeldWeapon { Main = "Weapons/Longbow", Reach = 0.3f, Turn = new Vector3(90, 180, 0), Stance = "UAL1/Pistol_Idle", Rise = 0.5f, Carry = 0.3f, Guard = new Vector3(-0.3f, 1.05f, 0.28f), GuardPoint = new Vector3(0, 0.1f, -1) },
        [WeaponKind.ArcaneStaff] = new HeldWeapon { Main = "Weapons/ArcaneStaff", Reach = 1.46f, Edge = 0.85f, Slide = 0.55f, Stance = "UAL1/Idle", Carry = 0.8f, Guard = new Vector3(-0.33f, 1.08f, 0.24f), GuardPoint = new Vector3(0.04f, 1, 0.14f), GuardEdge = Vector3.Forward },
        [WeaponKind.Katana] = new HeldWeapon { Main = "Weapons/Katana", Worn = "Weapons/Saya", Reach = 0.92f, Second = 0.135f, Stance = "UAL1/Pistol_Idle", Rise = 0.3f, Guard = new Vector3(-0.06f, 1, 0.32f), GuardPoint = new Vector3(0.05f, 0.38f, 1) },
        [WeaponKind.Naginata] = new HeldWeapon { Main = "Weapons/Naginata", Reach = 1.75f, Edge = 0.7f, Slide = 0.3f, Second = 0.25f, Stance = "UAL2/Idle_Shield", Rise = 0.3f, Guard = new Vector3(0.1f, 1.02f, 0.36f), GuardPoint = new Vector3(-0.12f, 0.1f, 1) },
        [WeaponKind.Fists] = new HeldWeapon { Reach = 0.2f, Stance = "UAL1/Punch_Jab", Still = 0, Carry = 0.35f, Grip = 0.9f },
        [WeaponKind.BoStaff] = new HeldWeapon { Main = "Weapons/BoStaff", Reach = 1.05f, Edge = 0.5f, Second = 0.44f, Stance = "UAL1/Sword_Idle", Rise = 0.8f, Guard = new Vector3(0, 1.05f, 0.42f), GuardPoint = new Vector3(-0.46f, 0.23f, 0.86f) },
        [WeaponKind.WarFans] = new HeldWeapon { Main = "Weapons/WarFan", Off = "Weapons/WarFan", Reach = 0.49f, Edge = 0.2f, Stance = "UAL1/Spell_Simple_Idle", Rise = 0.3f, Carry = 0.6f, Guard = new Vector3(-0.26f, 1.18f, 0.3f), GuardPoint = new Vector3(-0.1f, 0.9f, 0.45f), GuardEdge = new Vector3(-1, 0, 0.2f) }
    };

    /// <summary>Gets how a weapon is carried.</summary>
    /// <param name="weapon">The weapon.</param>
    /// <returns>Its models, grips and stance.</returns>
    public HeldWeapon Find(WeaponKind weapon)
        => held[weapon];
}
