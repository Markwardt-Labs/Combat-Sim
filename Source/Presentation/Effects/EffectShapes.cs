namespace Markwardt.CombatSim;

/// <summary>Builds the meshes the effects need that are no plain card, box or ball: a blade of wind, the body of a dragon, a whirlwind, rock, and a hammer of light.</summary>
internal sealed class EffectShapes
{
    /// <summary>Builds a blade of wind that flies toward -Z: a flat crescent and an upright one that share their front edge, so that it shows from every side.</summary>
    /// <returns>The mesh, about 1.8 wide, with the place across the blade and from the edge backward as its coordinates.</returns>
    public ArrayMesh Crescent()
    {
        SurfaceTool tool = new();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        int steps = 24;
        float reach = Mathf.DegToRad(62);

        for (int step = 0; step < steps; step++)
        {
            (Vector3 Edge, Vector3 Inward, float Body, float Share) from = CrescentAt(step / (float)steps, reach);
            (Vector3 Edge, Vector3 Inward, float Body, float Share) to = CrescentAt((step + 1) / (float)steps, reach);
            Sheet(tool, from.Edge, to.Edge, from.Edge + (from.Inward * from.Body), to.Edge + (to.Inward * to.Body), from.Share, to.Share);

            foreach (float side in (float[])[-1, 1])
            {
                Vector3 fromFin = from.Edge + (from.Inward * from.Body * 0.45f) + new Vector3(0, side * from.Body * 0.42f, 0);
                Vector3 toFin = to.Edge + (to.Inward * to.Body * 0.45f) + new Vector3(0, side * to.Body * 0.42f, 0);
                Sheet(tool, from.Edge, to.Edge, fromFin, toFin, from.Share, to.Share);
            }
        }

        return tool.Commit();
    }

    /// <summary>Builds the body of a dragon that flies toward -Z: a tube with a skull, a neck and a long tail, a crest along its back and two horns.</summary>
    /// <param name="length">How long the body is.</param>
    /// <param name="girth">How thick it is at its thickest.</param>
    /// <returns>The mesh, with the place around and along the body as its first coordinates and the crest marked in its second ones.</returns>
    public ArrayMesh Serpent(float length, float girth)
    {
        SurfaceTool tool = new();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        int rings = 56;
        int sides = 10;

        for (int ring = 0; ring < rings; ring++)
        {
            float from = ring / (float)rings;
            float to = (ring + 1) / (float)rings;

            for (int side = 0; side < sides; side++)
            {
                float left = side / (float)sides;
                float right = (side + 1) / (float)sides;
                Skin(tool, SerpentAt(from, left, length, girth), SerpentAt(to, left, length, girth), SerpentAt(from, right, length, girth), SerpentAt(to, right, length, girth), new Vector2(left, from), new Vector2(right, to));
            }

            if (from is >= 0.06f and < 0.94f)
            {
                Crest(tool, new Vector3(0, Girth(from) * girth * 0.9f, from * length), new Vector3(0, Girth(to) * girth * 0.9f, to * length), new Vector3(0, girth * (0.5f + (1.6f * MathF.Sqrt(1 - from))), 0), new Vector3(0, girth * (0.5f + (1.6f * MathF.Sqrt(1 - to))), 0), from, to);
            }
        }

        foreach (float side in (float[])[-1, 1])
        {
            Vector3 root = new(side * girth * 0.55f, girth * 0.7f, length * 0.05f);
            Vector3 point = new(side * girth * 1.5f, girth * 2.4f, length * 0.2f);
            Vector3 wide = new(0, girth * 0.5f, length * 0.02f);

            for (int step = 0; step < 4; step++)
            {
                float from = step / 4f;
                float to = (step + 1) / 4f;
                Crest(tool, root.Lerp(point, from), root.Lerp(point, to), wide * (1 - from), wide * (1 - to), Mathf.Lerp(0.05f, 0.2f, from), Mathf.Lerp(0.05f, 0.2f, to));
            }
        }

        return tool.Commit();
    }

    /// <summary>Builds the funnel of a whirlwind: narrow at the ground, wide at the top, one unit high and one in radius.</summary>
    /// <returns>The mesh, with the place around the funnel and the height as its coordinates.</returns>
    public ArrayMesh Funnel()
    {
        SurfaceTool tool = new();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        int rings = 14;
        int sides = 28;

        for (int ring = 0; ring < rings; ring++)
        {
            float from = ring / (float)rings;
            float to = (ring + 1) / (float)rings;

            for (int side = 0; side < sides; side++)
            {
                float left = side / (float)sides;
                float right = (side + 1) / (float)sides;
                Skin(tool, FunnelAt(from, left), FunnelAt(to, left), FunnelAt(from, right), FunnelAt(to, right), new Vector2(left, from), new Vector2(right, to));
            }
        }

        return tool.Commit();
    }

    /// <summary>Builds a lump of rock with flat faces, about one unit in radius.</summary>
    /// <param name="seed">What tells one lump from another.</param>
    /// <returns>The mesh.</returns>
    public ArrayMesh Rock(float seed)
    {
        SurfaceTool tool = new();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        tool.SetSmoothGroup(uint.MaxValue);
        int rings = 7;
        int sides = 10;

        for (int ring = 0; ring < rings; ring++)
        {
            for (int side = 0; side < sides; side++)
            {
                Vector3 a = RockAt(ring, side, rings, sides, seed);
                Vector3 b = RockAt(ring + 1, side, rings, sides, seed);
                Vector3 c = RockAt(ring, side + 1, rings, sides, seed);
                Vector3 d = RockAt(ring + 1, side + 1, rings, sides, seed);
                Face(tool, a, b, c, a + b + c);
                Face(tool, c, b, d, b + c + d);
            }
        }

        tool.GenerateNormals();
        return tool.Commit();
    }

    /// <summary>Builds a crooked spike of rock that stands on the ground: one unit high, its foot about a third of that wide.</summary>
    /// <param name="seed">What tells one spike from another.</param>
    /// <returns>The mesh, with its foot a little below its origin.</returns>
    public ArrayMesh Spike(float seed)
    {
        SurfaceTool tool = new();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        tool.SetSmoothGroup(uint.MaxValue);
        int sides = 6;
        Vector3 point = new(Chance(seed) - 0.5f, 1, Chance(seed + 1) - 0.5f);
        point = new Vector3(point.X * 0.3f, 1, point.Z * 0.3f);

        for (int side = 0; side < sides; side++)
        {
            Vector3 foot = SpikeAt(side, sides, 0, seed);
            Vector3 nextFoot = SpikeAt(side + 1, sides, 0, seed);
            Vector3 waist = SpikeAt(side, sides, 1, seed);
            Vector3 nextWaist = SpikeAt(side + 1, sides, 1, seed);
            Vector3 outward = (foot + nextFoot) with { Y = 0 };
            Face(tool, foot, waist, nextFoot, outward);
            Face(tool, nextFoot, waist, nextWaist, outward);
            Face(tool, waist, point, nextWaist, outward);
        }

        tool.GenerateNormals();
        return tool.Commit();
    }

    /// <summary>Builds a war hammer that hangs head down: the face of its head at the origin and the shaft rising from it.</summary>
    /// <returns>The mesh, in which every face has the whole range of both coordinates, so that a shader can draw its edges.</returns>
    public ArrayMesh Hammer()
    {
        SurfaceTool tool = new();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        Block(tool, new Vector3(0, 0.45f, 0), new Vector3(2.1f, 0.8f, 0.8f));
        Block(tool, new Vector3(-1.05f, 0.45f, 0), new Vector3(0.22f, 1.04f, 1.04f));
        Block(tool, new Vector3(1.05f, 0.45f, 0), new Vector3(0.22f, 1.04f, 1.04f));
        Block(tool, new Vector3(0, 0.45f, 0), new Vector3(0.4f, 0.96f, 0.96f));
        Block(tool, new Vector3(0, 2.55f, 0), new Vector3(0.16f, 3.4f, 0.16f));
        Block(tool, new Vector3(0, 4.35f, 0), new Vector3(0.3f, 0.3f, 0.3f));
        return tool.Commit();
    }

    /// <summary>Builds a low plinth of eight sides with a step, for something to rest or hover on.</summary>
    /// <param name="radius">How far its foot reaches.</param>
    /// <param name="height">How high it stands.</param>
    /// <returns>The mesh, with its foot at the origin and coordinates in meters.</returns>
    public ArrayMesh Plinth(float radius, float height)
    {
        SurfaceTool tool = new();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        tool.SetSmoothGroup(uint.MaxValue);
        int sides = 8;
        (float Radius, float Height)[] profile = [(radius, -0.2f), (radius, height * 0.42f), (radius * 0.86f, height * 0.5f), (radius * 0.86f, height * 0.92f), (radius * 0.78f, height), (radius * 0.5f, height), (radius * 0.44f, height * 0.9f), (0, height * 0.9f)];

        for (int side = 0; side < sides; side++)
        {
            float from = (side + 0.5f) * MathF.Tau / sides;
            float to = (side + 1.5f) * MathF.Tau / sides;
            Vector3 outward = new(MathF.Cos((from + to) / 2), 0.2f, MathF.Sin((from + to) / 2));
            float run = 0;

            for (int step = 0; step < profile.Length - 1; step++)
            {
                (float Radius, float Height) low = profile[step];
                (float Radius, float Height) high = profile[step + 1];
                float length = new Vector2(high.Radius - low.Radius, high.Height - low.Height).Length();
                Vector3 hint = high.Height - low.Height > MathF.Abs(high.Radius - low.Radius) ? outward : high.Radius < low.Radius ? Vector3.Up : outward - Vector3.Up;
                Vector3 a = Around(low.Radius, low.Height, from);
                Vector3 b = Around(high.Radius, high.Height, from);
                Vector3 c = Around(low.Radius, low.Height, to);
                Vector3 d = Around(high.Radius, high.Height, to);
                float width = a.DistanceTo(c);
                Wall(tool, a, b, c, hint, new Vector2(side * 0.5f, run), new Vector2(side * 0.5f, run + length), new Vector2((side * 0.5f) + width, run));
                Wall(tool, c, b, d, hint, new Vector2((side * 0.5f) + width, run), new Vector2(side * 0.5f, run + length), new Vector2((side * 0.5f) + b.DistanceTo(d), run + length));
                run += length;
            }
        }

        tool.GenerateNormals();
        tool.GenerateTangents();
        return tool.Commit();
    }

    private (Vector3 Edge, Vector3 Inward, float Body, float Share) CrescentAt(float share, float reach)
    {
        float angle = Mathf.Lerp(-reach, reach, share);
        Vector3 outward = new(MathF.Sin(angle), 0, -MathF.Cos(angle));
        return (outward + new Vector3(0, 0, 0.7f), -outward, 0.46f * MathF.Pow(MathF.Cos(angle / reach * MathF.PI / 2), 0.8f), share);
    }

    private void Sheet(SurfaceTool tool, Vector3 fromEdge, Vector3 toEdge, Vector3 fromBack, Vector3 toBack, float from, float to)
    {
        Corner(tool, fromEdge, new Vector2(from, 0));
        Corner(tool, toEdge, new Vector2(to, 0));
        Corner(tool, fromBack, new Vector2(from, 1));
        Corner(tool, toEdge, new Vector2(to, 0));
        Corner(tool, toBack, new Vector2(to, 1));
        Corner(tool, fromBack, new Vector2(from, 1));
    }

    private void Corner(SurfaceTool tool, Vector3 place, Vector2 coordinate)
    {
        tool.SetUV(coordinate);
        tool.AddVertex(place);
    }

    // A skull, a neck, a body that thins toward the tail.
    private float Girth(float along)
        => along < 0.02f ? Mathf.Lerp(0.3f, 0.75f, along / 0.02f)
            : along < 0.07f ? Mathf.Lerp(0.75f, 1.2f, Mathf.SmoothStep(0.02f, 0.07f, along))
            : along < 0.14f ? Mathf.Lerp(1.2f, 0.8f, Mathf.SmoothStep(0.07f, 0.14f, along))
            : along < 0.3f ? Mathf.Lerp(0.8f, 1, Mathf.SmoothStep(0.14f, 0.3f, along))
            : Mathf.Lerp(1, 0.04f, MathF.Pow((along - 0.3f) / 0.7f, 1.3f));

    private (Vector3 Place, Vector3 Normal) SerpentAt(float along, float around, float length, float girth)
    {
        float angle = around * MathF.Tau;
        Vector3 outward = new(MathF.Cos(angle), MathF.Sin(angle), 0);
        return ((outward * (Girth(along) * girth)) + new Vector3(0, 0, along * length), outward);
    }

    private (Vector3 Place, Vector3 Normal) FunnelAt(float up, float around)
    {
        float angle = around * MathF.Tau;
        float radius = 0.16f + (0.84f * MathF.Pow(up, 1.5f));
        Vector3 outward = new(MathF.Cos(angle), 0, MathF.Sin(angle));
        return ((outward * radius) + new Vector3(0, up, 0), (outward - new Vector3(0, 0.5f, 0)).Normalized());
    }

    private void Skin(SurfaceTool tool, (Vector3 Place, Vector3 Normal) a, (Vector3 Place, Vector3 Normal) b, (Vector3 Place, Vector3 Normal) c, (Vector3 Place, Vector3 Normal) d, Vector2 from, Vector2 to)
    {
        Point(tool, a, from, Vector2.Zero);
        Point(tool, b, new Vector2(from.X, to.Y), Vector2.Zero);
        Point(tool, c, new Vector2(to.X, from.Y), Vector2.Zero);
        Point(tool, c, new Vector2(to.X, from.Y), Vector2.Zero);
        Point(tool, b, new Vector2(from.X, to.Y), Vector2.Zero);
        Point(tool, d, to, Vector2.Zero);
    }

    private void Crest(SurfaceTool tool, Vector3 from, Vector3 to, Vector3 fromRise, Vector3 toRise, float fromAlong, float toAlong)
    {
        Vector3 normal = Vector3.Right;
        Point(tool, (from, normal), new Vector2(0.25f, fromAlong), new Vector2(1, 0));
        Point(tool, (to, normal), new Vector2(0.25f, toAlong), new Vector2(1, 0));
        Point(tool, (from + fromRise, normal), new Vector2(0.25f, fromAlong), new Vector2(1, 1));
        Point(tool, (to, normal), new Vector2(0.25f, toAlong), new Vector2(1, 0));
        Point(tool, (to + toRise, normal), new Vector2(0.25f, toAlong), new Vector2(1, 1));
        Point(tool, (from + fromRise, normal), new Vector2(0.25f, fromAlong), new Vector2(1, 1));
    }

    private void Point(SurfaceTool tool, (Vector3 Place, Vector3 Normal) point, Vector2 coordinate, Vector2 mark)
    {
        tool.SetNormal(point.Normal);
        tool.SetUV(coordinate);
        tool.SetUV2(mark);
        tool.AddVertex(point.Place);
    }

    private Vector3 RockAt(int ring, int side, int rings, int sides, float seed)
    {
        float tilt = ring * MathF.PI / rings;
        float turn = side % sides * MathF.Tau / sides;
        Vector3 outward = new(MathF.Sin(tilt) * MathF.Cos(turn), MathF.Cos(tilt), MathF.Sin(tilt) * MathF.Sin(turn));
        float lump = (0.2f * MathF.Sin((outward.X * 3.1f) + seed) * MathF.Sin((outward.Y * 2.7f) + (seed * 1.7f)))
            + (0.14f * MathF.Sin((outward.Z * 4.3f) + (outward.X * 2.1f) + (seed * 0.6f)))
            + (0.1f * (Chance((ring * 31) + (side % sides * 7) + seed) - 0.5f) * MathF.Sin(tilt));
        return outward * (0.85f + lump);
    }

    private Vector3 SpikeAt(int side, int sides, int level, float seed)
    {
        float turn = side % sides * MathF.Tau / sides;
        float wide = (level == 0 ? 0.19f : 0.12f) * (0.75f + (0.5f * Chance((side % sides * 13) + (level * 5) + seed)));
        return new Vector3(MathF.Cos(turn) * wide, level == 0 ? -0.15f : 0.4f + (0.2f * Chance(seed + (side % sides))), MathF.Sin(turn) * wide);
    }

    private float Chance(float seed)
    {
        float wave = MathF.Sin((seed * 12.9898f) + 4.1414f) * 43758.5453f;
        return wave - MathF.Floor(wave);
    }

    // The engine takes the side from which the corners run clockwise as the front.
    private void Face(SurfaceTool tool, Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
    {
        if (IsFlat(a, b, c))
        {
            return;
        }

        bool isTurned = (c - a).Cross(b - a).Dot(outward) < 0;
        tool.AddVertex(a);
        tool.AddVertex(isTurned ? c : b);
        tool.AddVertex(isTurned ? b : c);
    }

    private void Wall(SurfaceTool tool, Vector3 a, Vector3 b, Vector3 c, Vector3 outward, Vector2 atA, Vector2 atB, Vector2 atC)
    {
        if (IsFlat(a, b, c))
        {
            return;
        }

        bool isTurned = (c - a).Cross(b - a).Dot(outward) < 0;
        tool.SetUV(atA);
        tool.AddVertex(a);
        tool.SetUV(isTurned ? atC : atB);
        tool.AddVertex(isTurned ? c : b);
        tool.SetUV(isTurned ? atB : atC);
        tool.AddVertex(isTurned ? b : c);
    }

    // A corner that falls onto another leaves a face without an area, which has no normal.
    private bool IsFlat(Vector3 a, Vector3 b, Vector3 c)
        => (c - a).Cross(b - a).LengthSquared() < 0.0000000001f;

    private Vector3 Around(float radius, float height, float angle)
        => new(MathF.Cos(angle) * radius, height, MathF.Sin(angle) * radius);

    private void Block(SurfaceTool tool, Vector3 middle, Vector3 size)
    {
        Vector3 half = size / 2;

        foreach ((Vector3 Out, Vector3 Right, Vector3 Up) face in ((Vector3, Vector3, Vector3)[])[(Vector3.Right, Vector3.Back, Vector3.Up), (Vector3.Left, Vector3.Forward, Vector3.Up), (Vector3.Up, Vector3.Right, Vector3.Back), (Vector3.Down, Vector3.Right, Vector3.Forward), (Vector3.Back, Vector3.Left, Vector3.Up), (Vector3.Forward, Vector3.Right, Vector3.Up)])
        {
            Vector3 center = middle + (face.Out * half);
            Vector3 right = face.Right * half;
            Vector3 up = face.Up * half;
            (Vector3 Place, Vector2 Coordinate)[] corners = [(center - right - up, new Vector2(0, 1)), (center - right + up, new Vector2(0, 0)), (center + right + up, new Vector2(1, 0)), (center + right - up, new Vector2(1, 1))];

            foreach (int corner in (int[])[0, 1, 2, 0, 2, 3])
            {
                tool.SetNormal(face.Out);
                tool.SetUV(corners[corner].Coordinate);
                tool.AddVertex(corners[corner].Place);
            }
        }
    }
}
