namespace Markwardt.CombatSim;

/// <summary>The numbers the shared situational moves of a weapon are derived from.</summary>
/// <param name="Key">The prefix of its move keys.</param>
/// <param name="Damage">Damage of a plain light hit.</param>
/// <param name="Range">Reach in meters.</param>
/// <param name="Windup">Ticks before a plain light hit lands.</param>
/// <param name="Blunt">Whether it is swung as fists and feet.</param>
internal sealed record WeaponProfile(string Key, float Damage, float Range, int Windup, bool Blunt = false);
