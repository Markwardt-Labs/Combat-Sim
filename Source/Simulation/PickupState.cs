namespace Markwardt.CombatSim;

/// <summary>An orb on the map.</summary>
internal sealed class PickupState
{
    /// <summary>The number of integers an orb takes.</summary>
    public static readonly int FieldCount = 6;

    /// <summary>Reads an orb from its integers.</summary>
    /// <param name="values">The integers.</param>
    /// <returns>The orb.</returns>
    public static PickupState Read(int[] values)
    {
        PickupState state = new();
        state.Pass(new FieldStream(values, true));
        return state;
    }

    /// <summary>What it restores.</summary>
    public PickupKind Kind { get; set; }

    /// <summary>Where it floats.</summary>
    public Vector3 Position { get; set; }

    /// <summary>When it can be taken again.</summary>
    public int ReadyTick { get; set; }

    /// <summary>Whether it is essence left by someone who died, which stays only for a while.</summary>
    public bool IsEssence { get; set; }

    /// <summary>Writes the orb as integers.</summary>
    /// <returns>The integers.</returns>
    public int[] Write()
    {
        int[] values = new int[FieldCount];
        Pass(new FieldStream(values, false));
        return values;
    }

    private void Pass(FieldStream stream)
    {
        ReadyTick = stream.Whole(ReadyTick);
        Kind = (PickupKind)stream.Whole((int)Kind);
        Position = stream.Vector(Position, 256);
        IsEssence = stream.Truth(IsEssence);
    }
}
