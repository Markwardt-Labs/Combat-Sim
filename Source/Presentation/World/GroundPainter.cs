namespace Markwardt.CombatSim;

/// <summary>Decides what covers the ground at every spot of an arena: paving around what was built, trodden paths between the landmarks, mud in the hollows and forest floor everywhere else.</summary>
/// <param name="arena">The arena whose ground is painted.</param>
internal sealed class GroundPainter(Arena arena)
{
    /// <summary>Half the side in meters of the square that <see cref="Paint"/> covers.</summary>
    public static readonly float Extent = 105;

    private readonly int size = 512;
    private byte[]? painted;
    /// <summary>Tells how the ground is covered at a spot.</summary>
    /// <param name="x">The spot from west to east.</param>
    /// <param name="z">The spot from north to south.</param>
    /// <returns>The share of trodden dirt (red), mud (green), cobbles (blue) and stone tiles (alpha); what is left over is forest floor.</returns>
    public Color At(float x, float z)
    {
        Vector2 spot = new(x, z);
        float rough = Noise(x * 0.23f, z * 0.23f) - 0.5f;
        float broad = Noise((x * 0.045f) + 31, (z * 0.045f) - 17);
        float distance = spot.Length() + (rough * 2.4f);
        float dirt = Band(distance, 19, 3) * 0.9f;
        float tiles = Band(distance, 14.6f, 1.2f);
        float cobble = 0;
        foreach (Yard yard in ArenaBuilder.Yards)
        {
            float laid = Square(spot, yard.Center, yard.HalfWidth, yard.HalfDepth, yard.Cover == LaneCover.Dirt ? rough * 2 : rough);
            switch (yard.Cover)
            {
                case LaneCover.Dirt:
                    dirt = MathF.Max(dirt, laid * 0.85f);
                    break;
                case LaneCover.Cobble:
                    cobble = MathF.Max(cobble, laid);
                    break;
                default:
                    tiles = MathF.Max(tiles, laid);
                    break;
            }
        }

        foreach (Lane lane in ArenaBuilder.Lanes)
        {
            float worn = Band(lane.Distance(spot) + (rough * 1.6f), lane.Width / 2, 1.3f);
            switch (lane.Cover)
            {
                case LaneCover.Dirt:
                    dirt = MathF.Max(dirt, worn);
                    break;
                case LaneCover.Cobble:
                    cobble = MathF.Max(cobble, worn);
                    break;
                default:
                    tiles = MathF.Max(tiles, worn);
                    break;
            }
        }

        float height = arena.TerrainHeight(x, z);
        float mud = MathF.Max(Band(height + (broad * 0.8f), -1.1f, 0.6f), dirt * Band(0.62f - broad, 0, 0.12f) * 0.8f);
        dirt *= 1 - MathF.Max(cobble, tiles);
        mud *= 1 - MathF.Max(cobble, tiles);
        return new Color(dirt, mud, cobble, tiles);
    }

    /// <summary>Tells how the ground varies from place to place in broad patches, for whatever should not be spread evenly.</summary>
    /// <param name="x">The spot from west to east.</param>
    /// <param name="z">The spot from north to south.</param>
    /// <returns>A value from 0 to 1 that changes slowly across the ground.</returns>
    public float Variation(float x, float z)
        => (Noise((x * 0.085f) - 11, (z * 0.085f) + 23) * 0.7f) + (Noise((x * 0.31f) + 5, (z * 0.31f) - 9) * 0.3f);

    /// <summary>Paints the whole arena, once. This touches nothing of the engine, so it may run on any thread.</summary>
    public void Paint()
        => painted ??= Fill();

    /// <summary>Makes a picture of the painted arena, painting it first where that has not happened.</summary>
    /// <returns>A picture of <see cref="At"/> over the square of <see cref="Extent"/>.</returns>
    public Image Picture()
        => Image.CreateFromData(size, size, false, Image.Format.Rgba8, painted ??= Fill());

    /// <summary>Reads how the ground is covered at a spot from what <see cref="Paint"/> painted, which is much quicker than <see cref="At"/>.</summary>
    /// <param name="x">The spot from west to east.</param>
    /// <param name="z">The spot from north to south.</param>
    /// <returns>The shares as <see cref="At"/> gives them, or forest floor alone beyond the picture or before it is painted.</returns>
    public Color Look(float x, float z)
    {
        int column = (int)(((x / (2 * Extent)) + 0.5f) * size);
        int row = (int)(((z / (2 * Extent)) + 0.5f) * size);
        if (painted is null || column < 0 || row < 0 || column >= size || row >= size)
        {
            return new Color(0, 0, 0, 0);
        }

        int index = ((row * size) + column) * 4;
        return new Color(painted[index] / 255f, painted[index + 1] / 255f, painted[index + 2] / 255f, painted[index + 3] / 255f);
    }

    private float Square(Vector2 spot, Vector2 middle, float halfWidth, float halfDepth, float rough)
        => Band(MathF.Max(MathF.Abs(spot.X - middle.X) - halfWidth, MathF.Abs(spot.Y - middle.Y) - halfDepth) + (rough * 2), 0, 1.4f);

    private float Band(float value, float edge, float blur)
        => 1 - Mathf.SmoothStep(edge - blur, edge + blur, value);

    private float Noise(float x, float z)
    {
        float cellX = MathF.Floor(x);
        float cellZ = MathF.Floor(z);
        float alongX = Mathf.SmoothStep(0, 1, x - cellX);
        float alongZ = Mathf.SmoothStep(0, 1, z - cellZ);
        float near = Mathf.Lerp(Lattice((int)cellX, (int)cellZ), Lattice((int)cellX + 1, (int)cellZ), alongX);
        float far = Mathf.Lerp(Lattice((int)cellX, (int)cellZ + 1), Lattice((int)cellX + 1, (int)cellZ + 1), alongX);
        return Mathf.Lerp(near, far, alongZ);
    }

    private float Lattice(int x, int z)
    {
        unchecked
        {
            uint hash = arena.Seed ^ ((uint)x * 0x9E3779B1u) ^ ((uint)z * 0x85EBCA77u);
            hash = (hash ^ (hash >> 15)) * 0x2C1B3C6Du;
            hash = (hash ^ (hash >> 12)) * 0x297A2D39u;
            return (hash ^ (hash >> 15)) / 4294967296f;
        }
    }

    private byte[] Fill()
    {
        byte[] pixels = new byte[size * size * 4];
        for (int row = 0; row < size; row++)
        {
            for (int column = 0; column < size; column++)
            {
                Color cover = At((((column + 0.5f) / size) - 0.5f) * 2 * Extent, (((row + 0.5f) / size) - 0.5f) * 2 * Extent);
                int index = ((row * size) + column) * 4;
                pixels[index] = (byte)Math.Clamp(MathF.Round(cover.R * 255), 0, 255);
                pixels[index + 1] = (byte)Math.Clamp(MathF.Round(cover.G * 255), 0, 255);
                pixels[index + 2] = (byte)Math.Clamp(MathF.Round(cover.B * 255), 0, 255);
                pixels[index + 3] = (byte)Math.Clamp(MathF.Round(cover.A * 255), 0, 255);
            }
        }

        return pixels;
    }
}
