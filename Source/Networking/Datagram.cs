namespace Markwardt.CombatSim;

/// <summary>A received packet of bytes.</summary>
/// <param name="From">Who sent it.</param>
/// <param name="Data">The bytes.</param>
internal readonly record struct Datagram(IPEndPoint From, ReadOnlyMemory<byte> Data);
