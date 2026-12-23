namespace Markwardt.CombatSim;

/// <summary>
/// Makes and checks the tokens a joining player has to return, which proves that it can receive at the address it claims
/// without the host having to remember anything about it.
/// </summary>
internal sealed class JoinGate
{
    private readonly byte[] secret = RandomNumberGenerator.GetBytes(32);

    /// <summary>Makes the token of an address.</summary>
    /// <param name="address">The address.</param>
    /// <returns>The token, never zero.</returns>
    public ulong Issue(IPEndPoint address)
    {
        byte[] hash = HMACSHA256.HashData(secret, Encoding.UTF8.GetBytes(address.ToString()));
        return BitConverter.ToUInt64(hash) | 1;
    }

    /// <summary>Makes a session secret.</summary>
    /// <returns>A random number, never zero.</returns>
    public uint NewSession()
        => BitConverter.ToUInt32(RandomNumberGenerator.GetBytes(4)) | 1;
}
