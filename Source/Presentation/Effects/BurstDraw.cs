namespace Markwardt.CombatSim;

/// <summary>How the particles of a burst are drawn.</summary>
internal enum BurstDraw
{
    /// <summary>A streak of light with a soft rim: sparks, embers, motes.</summary>
    Mote,

    /// <summary>A streak with a full body: drops, chips of stone, shards.</summary>
    Chip,

    /// <summary>A soft torn card: mist, dust, smoke.</summary>
    Puff
}
