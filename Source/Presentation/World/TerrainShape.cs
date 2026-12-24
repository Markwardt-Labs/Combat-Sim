namespace Markwardt.CombatSim;

/// <summary>The shape of the ground as it is drawn: the height of the arena where fighters can walk, rising into hills beyond.</summary>
/// <param name="arena">The arena whose ground it is.</param>
internal sealed class TerrainShape(Arena arena)
{
    private readonly float fine = 100;
    private readonly float far = 460;

    /// <summary>Tells how high the ground is drawn at a spot.</summary>
    /// <param name="x">The spot from west to east.</param>
    /// <param name="z">The spot from north to south.</param>
    /// <returns>The height.</returns>
    public float Height(float x, float z)
    {
        float distance = MathF.Sqrt((x * x) + (z * z));
        float beyond = Mathf.SmoothStep(0, 1, Math.Clamp((distance - 104) / 300, 0, 1));
        float ridges = MathF.Sin((x * 0.011f) + 1.3f) * MathF.Cos((z * 0.013f) - 0.4f);
        return arena.TerrainHeight(x, z) + (beyond * (70 + (ridges * 45)));
    }

    /// <summary>Builds the surface: a grid that is fine where fighters walk and coarse far away. This touches nothing of the engine, so it may run on any thread.</summary>
    /// <returns>The surface.</returns>
    public TerrainSurface Build()
    {
        List<float> lines = [];
        for (float line = -fine; line <= fine; line += 1)
        {
            lines.Add(line);
        }

        for (float step = 2, line = fine + 2; line < far; step *= 1.45f, line += step)
        {
            lines.Add(line);
            lines.Insert(0, -line);
        }

        int count = lines.Count;
        Vector3[] vertices = new Vector3[count * count];
        Vector2[] uvs = new Vector2[count * count];
        for (int row = 0; row < count; row++)
        {
            for (int column = 0; column < count; column++)
            {
                float x = lines[column];
                float z = lines[row];
                vertices[(row * count) + column] = new Vector3(x, Height(x, z), z);
                uvs[(row * count) + column] = new Vector2(x, z);
            }
        }

        Vector3[] normals = new Vector3[vertices.Length];
        float[] tangents = new float[vertices.Length * 4];
        for (int row = 0; row < count; row++)
        {
            for (int column = 0; column < count; column++)
            {
                int corner = (row * count) + column;
                Vector3 west = vertices[(row * count) + Math.Max(column - 1, 0)];
                Vector3 east = vertices[(row * count) + Math.Min(column + 1, count - 1)];
                Vector3 north = vertices[(Math.Max(row - 1, 0) * count) + column];
                Vector3 south = vertices[(Math.Min(row + 1, count - 1) * count) + column];
                float slopeEast = (east.Y - west.Y) / (east.X - west.X);
                float slopeSouth = (south.Y - north.Y) / (south.Z - north.Z);
                Vector3 along = new Vector3(1, slopeEast, 0).Normalized();
                normals[corner] = new Vector3(-slopeEast, 1, -slopeSouth).Normalized();
                tangents[corner * 4] = along.X;
                tangents[(corner * 4) + 1] = along.Y;
                tangents[(corner * 4) + 3] = 1;
            }
        }

        int[] indices = new int[(count - 1) * (count - 1) * 6];
        int next = 0;
        for (int row = 0; row < count - 1; row++)
        {
            for (int column = 0; column < count - 1; column++)
            {
                int corner = (row * count) + column;
                foreach (int index in (int[])[corner, corner + 1, corner + count, corner + 1, corner + count + 1, corner + count])
                {
                    indices[next++] = index;
                }
            }
        }

        return new TerrainSurface { Vertices = vertices, Normals = normals, Tangents = tangents, Uvs = uvs, Indices = indices };
    }
}
