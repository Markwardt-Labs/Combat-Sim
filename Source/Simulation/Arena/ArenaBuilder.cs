namespace Markwardt.CombatSim;

/// <summary>
/// Lays out the map: a stone circle in the middle, a ruined castle and village to the west, a shrine and gardens to the east,
/// and woods between them.
/// </summary>
/// <param name="terrain">The ground to build on.</param>
/// <param name="seed">The seed of the map.</param>
internal sealed class ArenaBuilder(Terrain terrain, uint seed)
{
    private readonly List<Prop> props = [];
    private readonly List<Vector3> spawns = [];
    private readonly List<PickupSpot> pickups = [];
    private uint random = seed | 1;

    /// <summary>Where fighters enter.</summary>
    public IReadOnlyList<Vector3> Spawns => spawns;

    /// <summary>Where orbs appear.</summary>
    public IReadOnlyList<PickupSpot> Pickups => pickups;

    /// <summary>Lays everything out.</summary>
    /// <returns>The solid scenery.</returns>
    public IReadOnlyList<Prop> Build()
    {
        BuildCircle();
        BuildCastle(new Vector3(-42, 0, 4));
        BuildVillage(new Vector3(-30, 0, -38));
        BuildShrine(new Vector3(42, 0, -4));
        BuildGarden(new Vector3(30, 0, 38));
        PlaceSpawns();
        PlacePickups();
        Scatter(PropKind.Oak, 34, -1, 0.45f, 6);
        Scatter(PropKind.CherryTree, 16, 1, 0.4f, 5);
        Scatter(PropKind.Bamboo, 26, 1, 0.55f, 6);
        Scatter(PropKind.Rock, 26, 0, 1.1f, 1.7f);
        return props;
    }

    private void BuildCircle()
    {
        for (int index = 0; index < 8; index++)
        {
            float angle = (index + 0.5f) * MathF.Tau / 8;
            Round(PropKind.Pillar, Heading.Forward(angle) * 13, 0.6f, index % 3 == 0 ? 1.3f : 3.4f);
        }
    }

    private void BuildCastle(Vector3 center)
    {
        float ground = Highest(center, 15);

        foreach ((float x, float z) in ((float, float)[])[(-14, -14), (14, -14), (-14, 14), (14, 14)])
        {
            Round(PropKind.CastleTower, center + new Vector3(x, 0, z), 2.4f, 9);
        }

        foreach (float side in (float[])[-1, 1])
        {
            Box(PropKind.CastleWall, center + new Vector3(0, 0, 14 * side), 11.8f, 0.7f, 5, 0);
            Box(PropKind.CastleWall, center + new Vector3(14, 0, 8 * side), 0.7f, 4, 5, 0);
        }

        Box(PropKind.CastleWall, center + new Vector3(-14, 0, 0), 0.7f, 11.8f, 5, 0);
        Raised(PropKind.StonePlatform, center + new Vector3(-6, 0, 0), 4.5f, 5, ground + 1.4f);
        Raised(PropKind.StonePlatform, center + new Vector3(-0.8f, 0, 0), 0.7f, 2.5f, ground + 0.95f);
        Raised(PropKind.StonePlatform, center + new Vector3(0.6f, 0, 0), 0.7f, 2.5f, ground + 0.5f);
        Round(PropKind.Pillar, center + new Vector3(4, 0, -7), 0.6f, 3.6f);
        Round(PropKind.Pillar, center + new Vector3(4, 0, 7), 0.6f, 2);
        Box(PropKind.Crate, center + new Vector3(9, 0, -10), 0.6f, 0.6f, 1.2f, 0.3f);
        Box(PropKind.Crate, center + new Vector3(10.4f, 0, -9.2f), 0.6f, 0.6f, 1.2f, 0.9f);
    }

    private void BuildVillage(Vector3 center)
    {
        Box(PropKind.Cottage, center + new Vector3(-6, 0, 3), 3, 4, 4, 0.2f);
        Box(PropKind.Cottage, center + new Vector3(7, 0, -4), 4, 3, 4, -0.15f);
        Box(PropKind.Cottage, center + new Vector3(5, 0, 8), 3, 3, 4, 0.5f);

        for (int index = 0; index < 5; index++)
        {
            Box(PropKind.Crate, center + new Vector3(Range(-3, 3), 0, Range(-7, 7)), 0.55f, 0.55f, 1.1f, Range(0, 1.5f));
        }
    }

    private void BuildShrine(Vector3 center)
    {
        float ground = Highest(center, 9);
        Raised(PropKind.ShrinePlatform, center, 7, 7, ground + 1.3f);
        Raised(PropKind.ShrinePlatform, center + new Vector3(-7.7f, 0, 0), 0.7f, 2.5f, ground + 0.88f);
        Raised(PropKind.ShrinePlatform, center + new Vector3(-9.1f, 0, 0), 0.7f, 2.5f, ground + 0.45f);

        foreach ((float x, float z) in ((float, float)[])[(-5, -5), (5, -5), (-5, 5), (5, 5)])
        {
            props.Add(new Prop { Kind = PropKind.ShrineColumn, Position = At(center + new Vector3(x, 0, z), ground + 1.3f), HalfWidth = 0.35f, Height = 4.2f });
        }

        for (int gate = 0; gate < 3; gate++)
        {
            foreach (float side in (float[])[-1, 1])
            {
                Round(PropKind.ToriiPost, center + new Vector3(-13 - (gate * 5), 0, 2.4f * side), 0.28f, 4.6f);
                Round(PropKind.Lantern, center + new Vector3(-15.5f - (gate * 5), 0, 3.6f * side), 0.35f, 1.5f);
            }
        }
    }

    private void BuildGarden(Vector3 center)
    {
        Box(PropKind.GardenWall, center + new Vector3(0, 0, -9), 9, 0.35f, 2.6f, 0);
        Box(PropKind.GardenWall, center + new Vector3(-9, 0, -4), 0.35f, 4.6f, 2.6f, 0);
        Box(PropKind.GardenWall, center + new Vector3(10, 0, 3), 0.35f, 6, 2.6f, 0);
        Raised(PropKind.StonePlatform, center + new Vector3(2, 0, 2), 2.5f, 2.5f, Highest(center + new Vector3(2, 0, 2), 3) + 0.45f);
        Round(PropKind.CherryTree, center + new Vector3(-4, 0, 5), 0.45f, 5.5f);
        Round(PropKind.Lantern, center + new Vector3(6, 0, -5), 0.35f, 1.5f);
        Round(PropKind.Lantern, center + new Vector3(-5, 0, -5), 0.35f, 1.5f);
    }

    private void PlaceSpawns()
    {
        for (int index = 0; index < 16; index++)
        {
            float angle = (index + 0.25f) * MathF.Tau / 16;

            for (float distance = index % 2 == 0 ? 30 : 56; ; distance += 1.5f)
            {
                Vector3 spot = Heading.Forward(angle) * distance;

                if (IsFree(spot, 2) || distance > Arena.Radius - 4)
                {
                    spawns.Add(At(spot, terrain.Height(spot.X, spot.Z)));
                    break;
                }
            }
        }
    }

    private void PlacePickups()
    {
        AddPickup(PickupKind.Fury, Vector3.Zero);
        AddPickup(PickupKind.Health, new Vector3(-48, 0, 4));
        AddPickup(PickupKind.Health, new Vector3(42, 0, -4));
        AddPickup(PickupKind.Mana, new Vector3(-30, 0, -36));
        AddPickup(PickupKind.Mana, new Vector3(32, 0, 40));
        AddPickup(PickupKind.Health, new Vector3(2, 0, 50));
        AddPickup(PickupKind.Mana, new Vector3(-2, 0, -52));
    }

    private void AddPickup(PickupKind kind, Vector3 spot)
    {
        float height = terrain.Height(spot.X, spot.Z);

        foreach (Prop prop in props.Where(prop => prop.Covers(spot)))
        {
            height = MathF.Max(height, prop.Top);
        }

        pickups.Add(new PickupSpot(kind, At(spot, height)));
    }

    private void Scatter(PropKind kind, int count, int side, float radius, float height)
    {
        int tries = 0;

        for (int placed = 0; placed < count && tries < count * 30; tries++)
        {
            Vector3 spot = Heading.Forward(Range(0, MathF.Tau)) * (MathF.Sqrt(Range(0, 1)) * (Arena.Radius - 2));

            if (spot.X * side < 0 || spot.Length() < 19 || !IsFree(spot, 2.2f) || spawns.Any(spawn => Heading.Flat(spawn - spot).Length() < 3) || pickups.Any(pickup => Heading.Flat(pickup.Position - spot).Length() < 3))
            {
                continue;
            }

            float scale = Range(0.8f, 1.3f);
            Round(kind, spot, radius * scale, height * scale);
            placed++;
        }
    }

    private bool IsFree(Vector3 spot, float margin)
        => !props.Any(prop => prop.Covers(new Vector3(spot.X, prop.Position.Y, spot.Z), margin));

    private void Round(PropKind kind, Vector3 spot, float radius, float height)
        => props.Add(new Prop { Kind = kind, Position = At(spot, terrain.Height(spot.X, spot.Z) - 0.2f), HalfWidth = radius, Height = height + 0.2f });

    private void Box(PropKind kind, Vector3 spot, float halfWidth, float halfDepth, float height, float yaw)
    {
        float low = Lowest(spot, MathF.Max(halfWidth, halfDepth));
        float middle = terrain.Height(spot.X, spot.Z);
        props.Add(new Prop { Kind = kind, Position = At(spot, low - 0.3f), HalfWidth = halfWidth, HalfDepth = halfDepth, Height = middle + height - low + 0.3f, Yaw = yaw });
    }

    private void Raised(PropKind kind, Vector3 spot, float halfWidth, float halfDepth, float top)
    {
        float low = Lowest(spot, MathF.Max(halfWidth, halfDepth)) - 0.5f;
        props.Add(new Prop { Kind = kind, Position = At(spot, low), HalfWidth = halfWidth, HalfDepth = halfDepth, Height = top - low });
    }

    private float Highest(Vector3 center, float reach)
        => Sample(center, reach).Max();

    private float Lowest(Vector3 center, float reach)
        => Sample(center, reach).Min();

    private IEnumerable<float> Sample(Vector3 center, float reach)
        => Enumerable.Range(0, 25).Select(index => terrain.Height(center.X + (((index % 5) - 2) * reach / 2), center.Z + (((index / 5) - 2) * reach / 2)));

    private Vector3 At(Vector3 spot, float height)
        => new(spot.X, height, spot.Z);

    private float Range(float low, float high)
    {
        random ^= random << 13;
        random ^= random >> 17;
        random ^= random << 5;
        return low + ((high - low) * (random % 65536) / 65536f);
    }
}
