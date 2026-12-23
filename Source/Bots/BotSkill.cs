namespace Markwardt.CombatSim;

/// <summary>How well a bot plays.</summary>
/// <param name="Reaction">Ticks before it answers what it sees.</param>
/// <param name="Defence">The chance that it answers an attack at all.</param>
/// <param name="Aggression">The chance per decision to attack.</param>
internal sealed record BotSkill(int Reaction, float Defence, float Aggression);
