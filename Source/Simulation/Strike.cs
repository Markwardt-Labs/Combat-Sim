namespace Markwardt.CombatSim;

/// <summary>One strike on its way to a victim.</summary>
/// <param name="Attacker">Who struck, or null when they are gone.</param>
/// <param name="Hit">What the strike does.</param>
/// <param name="Origin">Where it came from.</param>
/// <param name="Power">A factor on its damage.</param>
/// <param name="IsMelee">Whether the attacker is near enough to be parried in person.</param>
internal readonly record struct Strike(Fighter? Attacker, HitDefinition Hit, Vector3 Origin, float Power, bool IsMelee);
