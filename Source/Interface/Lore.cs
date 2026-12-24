namespace Markwardt.CombatSim;

/// <summary>
/// Words about the content that the content itself does not hold: where a class comes from, what a move is good for, what an
/// effect does, and hints for the loading screen. Everything about moves is read from their numbers, so new ones need no words.
/// </summary>
internal sealed class Lore
{
    /// <summary>Short hints on how to fight.</summary>
    public IReadOnlyList<string> Tips { get; } =
    [
        "A block raised just before the blow is a parry. The attacker reels, and you may riposte.",
        "A heavy after one light launches. After two or more it finishes the string.",
        "A grab goes through a block. Press grab at once to break free of one.",
        "A heavy attack on a reeling enemy with a quarter of their health or less ends it.",
        "Switching weapons cuts a move short, so a combo can go on with the other one.",
        "Running into a wall while jumping runs along it. Another jump leaps off.",
        "A dodge that slips through a blow opens the same riposte as a parry.",
        "Blocking costs stamina, and an empty bar breaks the guard.",
        "Fighting fills the fury bar. A full one pays for the ultimate.",
        "The red gourd restores health, the blue crystal mana, the brazier fury. So do the flames the fallen leave.",
        "Repeated hits on the same victim do less and less. Launch them, or change the string.",
        "A lock keeps one enemy in view. Flick the look aside to move it on to the next one.",
        "Hold the first heavy attack to charge it.",
        "Walls hurt whoever is thrown into them."
    ];

    /// <summary>Tells whether a class comes from the east rather than the west.</summary>
    /// <param name="kind">The class.</param>
    /// <returns>Whether it is eastern.</returns>
    public bool IsEastern(ClassKind kind)
        => kind is ClassKind.Samurai or ClassKind.MartialArtist or ClassKind.Sorcerer;

    /// <summary>Names the part of the world a class comes from.</summary>
    /// <param name="kind">The class.</param>
    /// <returns>The name.</returns>
    public string Realm(ClassKind kind)
        => IsEastern(kind) ? "The far east" : "The western kingdoms";

    /// <summary>Says in a word or two what kind of thing a move is.</summary>
    /// <param name="move">The move.</param>
    /// <returns>The words.</returns>
    public string Kind(MoveDefinition move)
        => move switch
        {
            { Teleport: not null } => "Teleport",
            { CounterMove: not null } => "Counter",
            { Zones.Count: > 0 } => "Area",
            { Projectiles.Count: > 0, Hits.Count: 0 } => "Projectile",
            { Hits.Count: 0 } when move.Boons.Any(boon => boon.Heal > 0) => "Healing",
            { Hits.Count: 0, Boons.Count: > 0 } => "Boon",
            { Hits.Count: > 0 } when move.Hits.Any(hit => hit.Reaction == Reaction.Launch) => "Launcher",
            { Hits.Count: > 0 } when move.Hits.Any(hit => hit.Reaction == Reaction.Knockdown) => "Knockdown",
            { Hits.Count: > 0 } => "Strike",
            _ => "Technique"
        };

    /// <summary>Says what a move costs and how long it takes to come back.</summary>
    /// <param name="move">The move.</param>
    /// <returns>The words, or nothing when it is free.</returns>
    public string Cost(MoveDefinition move)
    {
        List<string> parts = [];

        if (move.Mana > 0)
        {
            parts.Add($"{move.Mana:0} mana");
        }

        if (move.Stamina > 0)
        {
            parts.Add($"{move.Stamina:0} stamina");
        }

        if (move.Cooldown > 0)
        {
            parts.Add($"{move.Cooldown / (float)SimTime.TicksPerSecond:0.#} s");
        }

        return string.Join(", ", parts);
    }

    /// <summary>Lists what sets a class apart, beyond its gauges.</summary>
    /// <param name="kind">The class.</param>
    /// <returns>A line for each trait.</returns>
    public IReadOnlyList<string> Traits(ClassDefinition kind)
    {
        List<string> traits = [];

        if (kind.GuardCost < 0.99f)
        {
            traits.Add($"Blocking costs {(1 - kind.GuardCost) * 100:0}% less stamina");
        }

        if (kind.GuardCost > 1.01f)
        {
            traits.Add($"Blocking costs {(kind.GuardCost - 1) * 100:0}% more stamina");
        }

        if (kind.ThrowPower > 1.01f)
        {
            traits.Add($"Throws hurt {(kind.ThrowPower - 1) * 100:0}% more");
        }

        return traits;
    }

    /// <summary>Names a lasting effect as the one who has it would.</summary>
    /// <param name="status">The effect.</param>
    /// <returns>The name.</returns>
    public string Name(StatusKind status)
        => status switch
        {
            StatusKind.Burn => "Burning",
            StatusKind.Chill => "Chilled",
            _ => status.ToString()
        };

    /// <summary>Says what a lasting effect does.</summary>
    /// <param name="status">The effect.</param>
    /// <returns>The words.</returns>
    public string About(StatusKind status)
        => status switch
        {
            StatusKind.Rage => "More damage, no flinching from light hits",
            StatusKind.Haste => "Faster feet, stamina returns sooner",
            StatusKind.Aegis => "Much less damage taken",
            StatusKind.Regeneration => "Health returns over time",
            StatusKind.Burn => "Health burns away",
            StatusKind.Chill => "Slower movement",
            _ => ""
        };
}
