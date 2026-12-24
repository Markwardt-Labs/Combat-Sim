namespace Markwardt.CombatSim;

/// <summary>The open map every fight happens on. It is built from a seed alone, so host and clients only share that.</summary>
internal sealed class Arena
{
    /// <summary>The radius of the playable circle.</summary>
    public static readonly float Radius = 78;

    /// <summary>The radius of a fighter's body.</summary>
    public static readonly float BodyRadius = 0.42f;

    /// <summary>The height of a fighter's body.</summary>
    public static readonly float BodyHeight = 1.8f;

    /// <summary>The highest edge that can be walked up.</summary>
    public static readonly float StepHeight = 0.5f;

    /// <summary>Builds the map of a seed.</summary>
    /// <param name="seed">The seed.</param>
    public Arena(uint seed)
    {
        Seed = seed;
        terrain = new Terrain(seed);
        ArenaBuilder builder = new(terrain, seed);
        props = [.. builder.Build()];
        Spawns = builder.Spawns;
        Pickups = builder.Pickups;
        Decor = builder.Decor;
    }

    private readonly Terrain terrain;
    private readonly Prop[] props;

    /// <summary>The seed the map was built from.</summary>
    public uint Seed { get; }

    /// <summary>All solid scenery.</summary>
    public IReadOnlyList<Prop> Props => props;

    /// <summary>Where fighters enter.</summary>
    public IReadOnlyList<Vector3> Spawns { get; }

    /// <summary>Where orbs appear.</summary>
    public IReadOnlyList<PickupSpot> Pickups { get; }

    /// <summary>What is only there to be seen.</summary>
    public IReadOnlyList<Decor> Decor { get; }

    /// <summary>Gets the height of the bare ground, without scenery.</summary>
    /// <param name="x">World X.</param>
    /// <param name="z">World Z.</param>
    /// <returns>The height.</returns>
    public float TerrainHeight(float x, float z)
        => terrain.Height(x, z);

    /// <summary>Gets what a body would stand on: the ground, or the top of scenery it can step onto.</summary>
    /// <param name="position">The position of the feet.</param>
    /// <returns>The height.</returns>
    public float Floor(Vector3 position)
    {
        float height = terrain.Height(position.X, position.Z);

        foreach (Prop prop in props)
        {
            if (prop.Top > height && prop.Top <= position.Y + StepHeight && Near(prop, position, 0) && prop.Covers(position, 0.15f))
            {
                height = prop.Top;
            }
        }

        return height;
    }

    /// <summary>Pushes a body out of scenery and back inside the map.</summary>
    /// <param name="position">The position of the feet, which is corrected.</param>
    /// <param name="velocity">The velocity, which loses its part into whatever was hit.</param>
    /// <param name="wall">The direction away from the last piece of scenery touched, or zero.</param>
    /// <returns>The speed at which the body ran into something.</returns>
    public float Collide(ref Vector3 position, ref Vector3 velocity, out Vector3 wall)
    {
        float impact = 0;
        wall = Vector3.Zero;

        foreach (Prop prop in props)
        {
            if (prop.Top <= position.Y + StepHeight || prop.Position.Y >= position.Y + BodyHeight || !Near(prop, position, BodyRadius))
            {
                continue;
            }

            Vector3 push = PushOut(prop, position);

            if (push != Vector3.Zero)
            {
                position += push;
                wall = push.Normalized();
                impact = MathF.Max(impact, Stop(ref velocity, push.Normalized()));
            }
        }

        Vector3 flat = Heading.Flat(position);

        if (flat.Length() > Radius)
        {
            Vector3 inward = -flat.Normalized();
            position += inward * (flat.Length() - Radius);
            impact = MathF.Max(impact, Stop(ref velocity, inward));
        }

        return impact;
    }

    /// <summary>Finds how far a ray travels before it meets the ground or scenery.</summary>
    /// <param name="from">The start.</param>
    /// <param name="direction">The unit direction.</param>
    /// <param name="length">The longest distance.</param>
    /// <returns>The distance to the first thing met, or <paramref name="length"/>.</returns>
    public float Cast(Vector3 from, Vector3 direction, float length)
    {
        float nearest = length;

        foreach (Prop prop in props)
        {
            Vector3 toProp = Heading.Flat(prop.Position - from);
            float along = Math.Clamp(toProp.Dot(direction), 0, nearest);

            if (Heading.Flat(toProp - (direction * along)).Length() <= prop.Reach + 0.1f || toProp.Length() <= prop.Reach)
            {
                nearest = MathF.Min(nearest, CastProp(prop, from, direction, nearest));
            }
        }

        return CastTerrain(from, direction, nearest);
    }

    /// <summary>Gets whether nothing solid is between two points.</summary>
    /// <param name="from">One point.</param>
    /// <param name="to">The other point.</param>
    /// <returns>Whether the line is clear.</returns>
    public bool IsClear(Vector3 from, Vector3 to)
    {
        Vector3 line = to - from;
        float length = line.Length();
        return length < 0.01f || Cast(from, line / length, length) >= length - 0.01f;
    }

    private bool Near(Prop prop, Vector3 position, float margin)
    {
        float x = position.X - prop.Position.X;
        float z = position.Z - prop.Position.Z;
        float reach = prop.Reach + margin + 0.2f;
        return (x * x) + (z * z) <= reach * reach;
    }

    private Vector3 PushOut(Prop prop, Vector3 position)
    {
        Vector3 local = prop.ToLocal(position);

        if (prop.IsRound)
        {
            float distance = MathF.Sqrt((local.X * local.X) + (local.Z * local.Z));
            float overlap = prop.HalfWidth + BodyRadius - distance;
            Vector3 away = distance > 0.001f ? new Vector3(local.X, 0, local.Z) / distance : Vector3.Right;
            return overlap > 0 ? prop.ToWorld(away * overlap) : Vector3.Zero;
        }

        float nearestX = Math.Clamp(local.X, -prop.HalfWidth, prop.HalfWidth);
        float nearestZ = Math.Clamp(local.Z, -prop.HalfDepth, prop.HalfDepth);
        Vector3 offset = new(local.X - nearestX, 0, local.Z - nearestZ);
        float gap = offset.Length();

        if (gap > 0.001f)
        {
            return gap < BodyRadius ? prop.ToWorld(offset / gap * (BodyRadius - gap)) : Vector3.Zero;
        }

        float outX = prop.HalfWidth + BodyRadius - MathF.Abs(local.X);
        float outZ = prop.HalfDepth + BodyRadius - MathF.Abs(local.Z);
        return outX < outZ
            ? prop.ToWorld(new Vector3(local.X < 0 ? -outX : outX, 0, 0))
            : prop.ToWorld(new Vector3(0, 0, local.Z < 0 ? -outZ : outZ));
    }

    private float Stop(ref Vector3 velocity, Vector3 normal)
    {
        float into = -velocity.Dot(normal);

        if (into <= 0)
        {
            return 0;
        }

        velocity += normal * into;
        return into;
    }

    private float CastProp(Prop prop, Vector3 from, Vector3 direction, float length)
    {
        Vector3 start = prop.ToLocal(from);
        Vector3 along = prop.ToLocal(prop.Position + direction);
        float enter = 0;
        float leave = length;

        if (!Slab(start.Y, along.Y, 0, prop.Height, ref enter, ref leave))
        {
            return length;
        }

        if (!prop.IsRound)
        {
            return Slab(start.X, along.X, -prop.HalfWidth, prop.HalfWidth, ref enter, ref leave)
                && Slab(start.Z, along.Z, -prop.HalfDepth, prop.HalfDepth, ref enter, ref leave) ? enter : length;
        }

        float a = (along.X * along.X) + (along.Z * along.Z);
        float b = (start.X * along.X) + (start.Z * along.Z);
        float c = (start.X * start.X) + (start.Z * start.Z) - (prop.HalfWidth * prop.HalfWidth);

        if (a < 0.000001f)
        {
            return c <= 0 ? enter : length;
        }

        float root = (b * b) - (a * c);

        if (root < 0)
        {
            return length;
        }

        root = MathF.Sqrt(root);
        enter = MathF.Max(enter, (-b - root) / a);
        leave = MathF.Min(leave, (-b + root) / a);
        return enter <= leave ? enter : length;
    }

    private bool Slab(float start, float along, float low, float high, ref float enter, ref float leave)
    {
        if (MathF.Abs(along) < 0.000001f)
        {
            return start >= low && start <= high;
        }

        float first = (low - start) / along;
        float second = (high - start) / along;
        enter = MathF.Max(enter, MathF.Min(first, second));
        leave = MathF.Min(leave, MathF.Max(first, second));
        return enter <= leave;
    }

    private float CastTerrain(Vector3 from, Vector3 direction, float length)
    {
        float step = 0.5f;
        float previous = 0;

        for (float distance = MathF.Min(step, length); ; distance = MathF.Min(distance + step, length))
        {
            Vector3 point = from + (direction * distance);

            if (point.Y < terrain.Height(point.X, point.Z))
            {
                return Refine(from, direction, previous, distance);
            }

            if (distance >= length)
            {
                return length;
            }

            previous = distance;
        }
    }

    private float Refine(Vector3 from, Vector3 direction, float above, float below)
    {
        for (int step = 0; step < 6; step++)
        {
            float middle = (above + below) / 2;
            Vector3 point = from + (direction * middle);

            if (point.Y < terrain.Height(point.X, point.Z))
            {
                below = middle;
            }
            else
            {
                above = middle;
            }
        }

        return above;
    }
}
