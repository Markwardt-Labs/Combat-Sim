namespace Markwardt.CombatSim;

/// <summary>Shows the map: ground, sky, light and scenery out of simple shapes.</summary>
internal sealed partial class ArenaView : Node3D
{
    private readonly Arena arena;
    private readonly ModelKit kit;

    /// <summary>Builds the picture of a map.</summary>
    /// <param name="arena">The map.</param>
    /// <param name="kit">The shapes.</param>
    public ArenaView(Arena arena, ModelKit kit)
    {
        this.arena = arena;
        this.kit = kit;
        AddLight();
        AddGround();

        foreach (Prop prop in arena.Props)
        {
            AddProp(prop);
        }

        AddLintels();
    }

    private void AddLight()
    {
        AddChild(new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-42, -35, 0),
            LightColor = new Color(1, 0.92f, 0.78f),
            LightEnergy = 1.25f,
            ShadowEnabled = true,
            DirectionalShadowMaxDistance = 90
        });
        AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Sky,
                Sky = new Sky
                {
                    SkyMaterial = new ProceduralSkyMaterial
                    {
                        SkyTopColor = new Color(0.22f, 0.36f, 0.6f),
                        SkyHorizonColor = new Color(0.86f, 0.72f, 0.6f),
                        GroundHorizonColor = new Color(0.7f, 0.6f, 0.52f),
                        GroundBottomColor = new Color(0.25f, 0.22f, 0.2f)
                    }
                },
                AmbientLightSource = Godot.Environment.AmbientSource.Sky,
                AmbientLightEnergy = 0.8f,
                TonemapMode = Godot.Environment.ToneMapper.Filmic,
                GlowEnabled = true,
                GlowIntensity = 0.6f,
                FogEnabled = true,
                FogLightColor = new Color(0.78f, 0.7f, 0.64f),
                FogDensity = 0.0035f,
                FogSkyAffect = 0.2f
            }
        });
    }

    private void AddGround()
    {
        int cells = 150;
        float size = 1.4f;
        SurfaceTool surface = new();
        surface.Begin(Mesh.PrimitiveType.Triangles);

        for (int row = 0; row <= cells; row++)
        {
            for (int column = 0; column <= cells; column++)
            {
                float x = (column - (cells / 2)) * size;
                float z = (row - (cells / 2)) * size;
                surface.SetColor(GroundColor(x, z));
                surface.AddVertex(new Vector3(x, arena.TerrainHeight(x, z), z));
            }
        }

        for (int row = 0; row < cells; row++)
        {
            for (int column = 0; column < cells; column++)
            {
                int corner = (row * (cells + 1)) + column;

                foreach (int index in (int[])[corner, corner + 1, corner + cells + 1, corner + 1, corner + cells + 2, corner + cells + 1])
                {
                    surface.AddIndex(index);
                }
            }
        }

        surface.GenerateNormals();
        AddChild(new MeshInstance3D
        {
            Mesh = surface.Commit(),
            MaterialOverride = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = 1 }
        });
    }

    private Color GroundColor(float x, float z)
    {
        float distance = MathF.Sqrt((x * x) + (z * z));
        float speckle = MathF.Abs(MathF.Sin((x * 12.9f) + (z * 78.2f)) * 43758.5f % 1) * 0.06f;
        Color west = new(0.33f, 0.43f, 0.22f);
        Color east = new(0.42f, 0.5f, 0.26f);
        Color grass = west.Lerp(east, Math.Clamp((x / 60) + 0.5f, 0, 1));
        Color stone = new(0.55f, 0.52f, 0.47f);
        Color rim = new(0.45f, 0.42f, 0.4f);
        Color color = distance < 15 ? stone.Lerp(grass, Math.Clamp((distance - 12) / 3, 0, 1)) : grass.Lerp(rim, Math.Clamp((distance - Arena.Radius + 6) / 10, 0, 1));
        return color.Lightened(speckle);
    }

    private void AddProp(Prop prop)
    {
        Node3D place = new() { Position = prop.Position, Rotation = new Vector3(0, prop.Yaw, 0) };
        AddChild(place);
        Vector3 size = new(prop.HalfWidth * 2, prop.Height, prop.HalfDepth * 2);
        Vector3 middle = new(0, prop.Height / 2, 0);
        Color stone = new(0.58f, 0.57f, 0.55f);

        switch (prop.Kind)
        {
            case PropKind.CastleWall:
                kit.Box(place, size, middle, kit.Material(stone));
                AddBattlements(place, prop);
                break;

            case PropKind.CastleTower:
                kit.Cylinder(place, prop.HalfWidth, prop.HalfWidth * 0.95f, prop.Height, middle, kit.Material(stone.Darkened(0.08f)), default, 20);
                kit.Cylinder(place, prop.HalfWidth * 1.15f, prop.HalfWidth * 1.15f, 0.8f, new Vector3(0, prop.Height, 0), kit.Material(stone), default, 20);
                kit.Cylinder(place, prop.HalfWidth * 1.2f, 0, 3, new Vector3(0, prop.Height + 1.9f, 0), kit.Material(new Color(0.25f, 0.32f, 0.5f)), default, 20);
                break;

            case PropKind.StonePlatform:
                kit.Box(place, size, middle, kit.Material(stone.Lightened(0.1f)));
                break;

            case PropKind.Pillar:
                kit.Cylinder(place, prop.HalfWidth, prop.HalfWidth * 0.88f, prop.Height, middle, kit.Material(stone.Lightened(0.15f)));
                kit.Box(place, new Vector3(prop.HalfWidth * 2.3f, 0.3f, prop.HalfWidth * 2.3f), new Vector3(0, 0.3f, 0), kit.Material(stone));
                break;

            case PropKind.Cottage:
                kit.Box(place, size, middle, kit.Material(new Color(0.86f, 0.8f, 0.68f)));
                AddBeams(place, prop);
                AddRoof(place, prop, new Color(0.52f, 0.3f, 0.18f), 2.2f, 0.4f);
                break;

            case PropKind.Crate:
                kit.Box(place, size, middle, kit.Material(new Color(0.55f, 0.38f, 0.2f)));
                kit.Box(place, size * new Vector3(1.04f, 0.1f, 1.04f), new Vector3(0, prop.Height - 0.1f, 0), kit.Material(new Color(0.36f, 0.24f, 0.13f)));
                break;

            case PropKind.Oak or PropKind.CherryTree:
                AddTree(place, prop);
                break;

            case PropKind.Rock:
                kit.Ball(place, 1, new Vector3(0, prop.Height * 0.45f, 0), kit.Material(stone.Darkened(0.15f)), new Vector3(prop.HalfWidth * 1.05f, prop.Height * 0.6f, prop.HalfWidth * 1.05f));
                break;

            case PropKind.ToriiPost:
                kit.Cylinder(place, prop.HalfWidth, prop.HalfWidth * 0.85f, prop.Height, middle, kit.Material(new Color(0.78f, 0.2f, 0.12f)));
                kit.Cylinder(place, prop.HalfWidth * 1.3f, prop.HalfWidth * 1.3f, 0.5f, new Vector3(0, 0.3f, 0), kit.Material(new Color(0.15f, 0.14f, 0.14f)));
                break;

            case PropKind.ShrinePlatform:
                kit.Box(place, size, middle, kit.Material(new Color(0.5f, 0.36f, 0.24f)));
                kit.Box(place, new Vector3(size.X * 1.02f, 0.12f, size.Z * 1.02f), new Vector3(0, prop.Height - 0.055f, 0), kit.Material(new Color(0.68f, 0.52f, 0.36f)));
                break;

            case PropKind.ShrineColumn:
                kit.Cylinder(place, prop.HalfWidth, prop.HalfWidth, prop.Height, middle, kit.Material(new Color(0.72f, 0.16f, 0.1f)));
                break;

            case PropKind.Lantern:
                kit.Cylinder(place, prop.HalfWidth * 0.5f, prop.HalfWidth * 0.45f, prop.Height * 0.7f, new Vector3(0, prop.Height * 0.35f, 0), kit.Material(stone));
                kit.Box(place, new Vector3(0.5f, 0.35f, 0.5f), new Vector3(0, prop.Height * 0.8f, 0), kit.Material(new Color(1, 0.75f, 0.35f), 1.6f));
                kit.Cylinder(place, 0.5f, 0.05f, 0.3f, new Vector3(0, prop.Height, 0), kit.Material(stone), new Vector3(0, 45, 0), 4);
                break;

            case PropKind.Bamboo:
                AddBamboo(place, prop);
                break;

            case PropKind.GardenWall:
                kit.Box(place, size, middle, kit.Material(new Color(0.93f, 0.91f, 0.86f)));
                AddRoof(place, prop, new Color(0.2f, 0.22f, 0.26f), 0.45f, 0.35f);
                break;
        }
    }

    private void AddBattlements(Node3D place, Prop prop)
    {
        bool isWide = prop.HalfWidth > prop.HalfDepth;
        float half = MathF.Max(prop.HalfWidth, prop.HalfDepth);

        for (float along = -half + 0.6f; along < half; along += 1.7f)
        {
            Vector3 spot = isWide ? new Vector3(along, prop.Height + 0.35f, 0) : new Vector3(0, prop.Height + 0.35f, along);
            kit.Box(place, new Vector3(isWide ? 0.9f : prop.HalfWidth * 2, 0.7f, isWide ? prop.HalfDepth * 2 : 0.9f), spot, kit.Material(new Color(0.5f, 0.49f, 0.47f)));
        }
    }

    private void AddBeams(Node3D place, Prop prop)
    {
        Material beam = kit.Material(new Color(0.32f, 0.2f, 0.12f));

        foreach (float height in (float[])[0.6f, prop.Height * 0.55f, prop.Height - 0.1f])
        {
            kit.Box(place, new Vector3((prop.HalfWidth * 2) + 0.12f, 0.2f, (prop.HalfDepth * 2) + 0.12f), new Vector3(0, height, 0), beam);
        }

        kit.Box(place, new Vector3(1, 2, 0.1f), new Vector3(0, prop.Height - 2.6f, -prop.HalfDepth - 0.06f), beam);
    }

    private void AddRoof(Node3D place, Prop prop, Color color, float height, float overhang)
    {
        MeshInstance3D roof = new()
        {
            Mesh = new PrismMesh { Size = new Vector3((prop.HalfWidth + overhang) * 2, height, (prop.HalfDepth + overhang) * 2) },
            MaterialOverride = kit.Material(color),
            Position = new Vector3(0, prop.Height + (height / 2), 0)
        };

        // The ridge follows the longer side.
        if (prop.HalfWidth > prop.HalfDepth)
        {
            ((PrismMesh)roof.Mesh).Size = new Vector3((prop.HalfDepth + overhang) * 2, height, (prop.HalfWidth + overhang) * 2);
            roof.RotationDegrees = new Vector3(0, 90, 0);
        }

        place.AddChild(roof);
    }

    private void AddTree(Node3D place, Prop prop)
    {
        bool isCherry = prop.Kind == PropKind.CherryTree;
        Color leaves = isCherry ? new Color(0.96f, 0.68f, 0.78f) : new Color(0.24f, 0.42f, 0.18f);
        Material crown = kit.Material(leaves);
        float height = prop.Height;
        kit.Cylinder(place, prop.HalfWidth, prop.HalfWidth * 0.6f, height * 0.75f, new Vector3(0, height * 0.37f, 0), kit.Material(new Color(0.35f, 0.25f, 0.18f)));
        kit.Ball(place, height * 0.3f, new Vector3(0, height * 0.88f, 0), crown, new Vector3(1.15f, 0.8f, 1.15f));
        kit.Ball(place, height * 0.22f, new Vector3(height * 0.22f, height * 0.75f, 0.2f), crown);
        kit.Ball(place, height * 0.2f, new Vector3(-height * 0.2f, height * 0.72f, height * 0.12f), crown);
    }

    private void AddBamboo(Node3D place, Prop prop)
    {
        Material stalk = kit.Material(new Color(0.45f, 0.62f, 0.26f));
        Material leaf = kit.Material(new Color(0.36f, 0.56f, 0.22f));

        for (int index = 0; index < 6; index++)
        {
            Vector3 foot = Heading.Forward(index * 2.4f) * (prop.HalfWidth * (0.3f + (0.12f * index)));
            float height = prop.Height * (0.8f + (0.07f * index));
            kit.Cylinder(place, 0.07f, 0.05f, height, foot + new Vector3(0, height / 2, 0), stalk, new Vector3(index - 3, 0, (index % 3) - 1), 7);
            kit.Ball(place, 0.55f, foot + new Vector3(0, height * 0.92f, 0), leaf, new Vector3(1, 1.3f, 1));
        }
    }

    // Crossbeams of the gates and the shrine roof are out of reach, so they exist only in the picture.
    private void AddLintels()
    {
        Prop[] posts = [.. arena.Props.Where(prop => prop.Kind == PropKind.ToriiPost)];
        Material red = kit.Material(new Color(0.78f, 0.2f, 0.12f));
        Material black = kit.Material(new Color(0.15f, 0.14f, 0.14f));

        for (int index = 0; index + 1 < posts.Length; index += 2)
        {
            Vector3 middle = (posts[index].Position + posts[index + 1].Position) / 2;
            float top = MathF.Min(posts[index].Top, posts[index + 1].Top);
            kit.Box(this, new Vector3(0.4f, 0.35f, 7.2f), new Vector3(middle.X, top + 0.05f, middle.Z), red);
            kit.Box(this, new Vector3(0.55f, 0.18f, 7.8f), new Vector3(middle.X, top + 0.3f, middle.Z), black);
            kit.Box(this, new Vector3(0.28f, 0.28f, 5.8f), new Vector3(middle.X, top - 0.9f, middle.Z), red);
        }

        Prop[] columns = [.. arena.Props.Where(prop => prop.Kind == PropKind.ShrineColumn)];

        if (columns.Length == 0)
        {
            return;
        }

        Vector3 center = columns.Aggregate(Vector3.Zero, (sum, column) => sum + column.Position) / columns.Length;
        float eaves = columns[0].Top;
        Material tiles = kit.Material(new Color(0.18f, 0.24f, 0.28f));
        kit.Box(this, new Vector3(11, 0.4f, 11), new Vector3(center.X, eaves + 0.1f, center.Z), red);
        kit.Cylinder(this, 10.8f, 3.4f, 2.6f, new Vector3(center.X, eaves + 1.6f, center.Z), tiles, new Vector3(0, 45, 0), 4);
        kit.Cylinder(this, 4.4f, 0.4f, 2.2f, new Vector3(center.X, eaves + 4, center.Z), tiles, new Vector3(0, 45, 0), 4);
    }
}
