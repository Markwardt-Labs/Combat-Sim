namespace Markwardt.CombatSim;

/// <summary>Rolling ground made of value noise, flat in the middle of the map and rising into a rim at its edge.</summary>
/// <param name="seed">The seed of the map.</param>
internal sealed class Terrain(uint seed)
{
    /// <summary>Gets the height of the bare ground.</summary>
    /// <param name="x">World X.</param>
    /// <param name="z">World Z.</param>
    /// <returns>The height.</returns>
    public float Height(float x, float z)
    {
        float distance = MathF.Sqrt((x * x) + (z * z));
        float hills = (Noise(x / 34f, z / 34f) * 4.2f) + (Noise((x / 13f) + 50, (z / 13f) - 20) * 0.7f) - 1.4f;
        float open = Smooth(Math.Clamp((distance - 16) / 26, 0, 1));
        float rim = Smooth(Math.Clamp((distance - Arena.Radius + 8) / 26, 0, 1)) * 16;
        return (hills * open) + rim;
    }

    private float Noise(float x, float z)
    {
        float cellX = MathF.Floor(x);
        float cellZ = MathF.Floor(z);
        float alongX = Smooth(x - cellX);
        float alongZ = Smooth(z - cellZ);
        int column = (int)cellX;
        int row = (int)cellZ;
        float near = Mathf.Lerp(Lattice(column, row), Lattice(column + 1, row), alongX);
        float far = Mathf.Lerp(Lattice(column, row + 1), Lattice(column + 1, row + 1), alongX);
        return Mathf.Lerp(near, far, alongZ);
    }

    private float Lattice(int x, int z)
    {
        unchecked
        {
            uint hash = seed ^ ((uint)x * 0x9E3779B1u) ^ ((uint)z * 0x85EBCA77u);
            hash = (hash ^ (hash >> 15)) * 0x2C1B3C6Du;
            hash = (hash ^ (hash >> 12)) * 0x297A2D39u;
            hash ^= hash >> 15;
            return hash / 4294967296f;
        }
    }

    private float Smooth(float value)
        => value * value * (3 - (2 * value));
}
