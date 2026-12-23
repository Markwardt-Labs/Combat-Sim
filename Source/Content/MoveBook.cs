namespace Markwardt.CombatSim;

/// <summary>Collects moves while content is built, numbering them in order.</summary>
internal sealed class MoveBook
{
    private readonly List<MoveDefinition> moves = [];
    private readonly Dictionary<string, MoveDefinition> byKey = [];

    /// <summary>The moves so far, by id.</summary>
    public IReadOnlyList<MoveDefinition> Moves => moves;

    /// <summary>Adds a move under a key.</summary>
    /// <param name="key">The unique key.</param>
    /// <param name="move">The move.</param>
    /// <returns>The move with its id and key.</returns>
    public MoveDefinition Add(string key, MoveDefinition move)
    {
        MoveDefinition numbered = move with { Id = moves.Count, Key = key };
        byKey.Add(key, numbered);
        moves.Add(numbered);
        return numbered;
    }

    /// <summary>Finds a move.</summary>
    /// <param name="key">Its key.</param>
    /// <returns>The move.</returns>
    /// <exception cref="KeyNotFoundException">No move has the key.</exception>
    public MoveDefinition Find(string key)
        => byKey.TryGetValue(key, out MoveDefinition? move) ? move : throw new KeyNotFoundException($"There is no move '{key}'.");
}
