namespace Markwardt.CombatSim;

/// <summary>The surface of the ground as plain numbers, which any thread may work out and which becomes a mesh on the main one.</summary>
internal sealed record TerrainSurface
{
    /// <summary>Gets the corners.</summary>
    public required Vector3[] Vertices { get; init; }

    /// <summary>Gets the way up at each corner.</summary>
    public required Vector3[] Normals { get; init; }

    /// <summary>Gets the way east along the ground at each corner, four numbers for each.</summary>
    public required float[] Tangents { get; init; }

    /// <summary>Gets the place of each corner on the map, in meters.</summary>
    public required Vector2[] Uvs { get; init; }

    /// <summary>Gets the corners of the triangles.</summary>
    public required int[] Indices { get; init; }

    /// <summary>Lays the numbers out the way a mesh takes them.</summary>
    /// <returns>The arrays of one surface.</returns>
    public Godot.Collections.Array ToArrays()
    {
        Godot.Collections.Array arrays = [];
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = Vertices;
        arrays[(int)Mesh.ArrayType.Normal] = Normals;
        arrays[(int)Mesh.ArrayType.Tangent] = Tangents;
        arrays[(int)Mesh.ArrayType.TexUV] = Uvs;
        arrays[(int)Mesh.ArrayType.Index] = Indices;
        return arrays;
    }
}
