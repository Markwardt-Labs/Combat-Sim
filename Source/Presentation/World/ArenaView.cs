namespace Markwardt.CombatSim;

/// <summary>
/// Shows an arena: the weather, the ground, and a model for everything that stands on it. Only the weather is there at once. The
/// ground is worked out on another thread and the rest is put up over the frames after that, a part in each, so that no frame takes
/// long: a client that stalls for seconds stops talking to its host, which then drops it.
/// </summary>
internal sealed partial class ArenaView : Node3D
{
    /// <summary>Builds the picture of an arena.</summary>
    /// <param name="arena">The arena to show.</param>
    /// <param name="assets">Where models and materials come from.</param>
    /// <param name="quality">How much the picture may cost.</param>
    public ArenaView(Arena arena, IAssetLibrary assets, GraphicsQuality quality)
    {
        this.arena = arena;
        this.assets = assets;
        this.quality = quality;
        atmosphere = new Atmosphere(assets, quality);
        AddChild(atmosphere);
        painter = new GroundPainter(arena);
        shape = new TerrainShape(arena);
        ground = Task.Run(() =>
        {
            painter.Paint();
            return shape.Build();
        });
    }

    private readonly Arena arena;
    private readonly IAssetLibrary assets;
    private readonly GraphicsQuality quality;
    private readonly Atmosphere atmosphere;
    private readonly GroundPainter painter;
    private readonly TerrainShape shape;
    private readonly Queue<Action> steps = new();
    private Task<TerrainSurface>? ground;

    // Where the models of the gate and of the hall carry what hangs from them, as their scripts measured it.
    private readonly Vector3[] gateStreamers = [new(-1.75f, 3.02f, 0.33f), new(-0.6f, 2.89f, 0.35f), new(0.6f, 2.89f, 0.35f), new(1.75f, 3.02f, 0.33f)];
    private readonly Vector3[] hallStreamers = [new(-5, 2.77f, 2.6f), new(-5, 2.58f, 0.9f), new(-5, 2.58f, -0.9f), new(-5, 2.77f, -2.6f)];
    private readonly Vector3[] hallTassels = [new(-5, 2.67f, 1.75f), new(-5, 2.55f, 0), new(-5, 2.67f, -1.75f)];
    private readonly Vector3[] hallLanterns =
    [
        new(-5.6f, 4.81f, 1.25f), new(-5.6f, 4.81f, -1.25f), new(-5.6f, 4.81f, 3.75f), new(-5.6f, 4.81f, -3.75f),
        new(-7.05f, 5.36f, 7.05f), new(-7.05f, 5.36f, -7.05f), new(7.05f, 5.36f, 7.05f), new(7.05f, 5.36f, -7.05f)
    ];

    /// <summary>Whether everything stands.</summary>
    public bool IsReady => ground is null && steps.Count == 0;

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (ground is { IsCompleted: true } done)
        {
            ground = null;
            Raise(done.Result.ToArrays(), painter.Picture());
        }
        else if (steps.TryDequeue(out Action? step))
        {
            step();
        }
    }

    // Lays the ground and lines up everything that goes onto it.
    private void Raise(Godot.Collections.Array surface, Image cover)
    {
        AddChild(new TerrainView(surface, cover, assets));
        foreach (Prop[] part in arena.Props.Chunk(24))
        {
            steps.Enqueue(() =>
            {
                foreach (Prop prop in part)
                {
                    AddProp(prop);
                }
            });
        }

        steps.Enqueue(AddGates);
        steps.Enqueue(AddShrine);
        steps.Enqueue(() =>
        {
            foreach (Decor piece in arena.Decor)
            {
                AddDecor(piece);
            }
        });
        Vegetation vegetation = new(arena, assets, painter, shape, quality);
        AddChild(vegetation);
        foreach (Action step in vegetation.Steps)
        {
            steps.Enqueue(step);
        }
    }

    /// <summary>Keeps the weather around the one who looks.</summary>
    /// <param name="eye">Where the camera is.</param>
    /// <param name="delta">The seconds since the last frame.</param>
    public void Follow(Vector3 eye, float delta)
        => atmosphere.Follow(eye, delta);

    private void AddProp(Prop prop)
    {
        bool isDeep = prop.HalfDepth > prop.HalfWidth;
        float quarter = isDeep ? MathF.PI / 2 : 0;
        switch (prop.Kind)
        {
            case PropKind.CastleWall when MathF.Max(prop.HalfWidth, prop.HalfDepth) > 6:
                Place("West/CastleWallLong", prop, 5, prop.Yaw + quarter);
                break;
            case PropKind.CastleWall:
                // The short walls flank the gate, and the finished end of their model is its +X end.
                Place("West/CastleWallShort", prop, 5, prop.Position.Z > ArenaBuilder.Castle.Z ? MathF.PI / 2 : -MathF.PI / 2);
                break;
            case PropKind.CastleTower:
                Vector3 inward = ArenaBuilder.Castle - prop.Position;
                bool isRuined = prop.Position.X < ArenaBuilder.Castle.X && prop.Position.Z < ArenaBuilder.Castle.Z;
                Place(isRuined ? "West/CastleTowerRuined" : "West/CastleTower", prop, 9, MathF.Atan2(inward.X, inward.Z));
                break;
            case PropKind.StonePlatform when prop.HalfWidth > 4:
                Place("West/KeepPlatform", prop, 1.4f, 0);
                Place("West/KeepSteps", prop, 1.4f, 0, new Vector3(prop.HalfWidth, 0, 0));
                break;
            case PropKind.StonePlatform when prop.HalfWidth > 2:
                Place("East/GardenDeck", prop, 0.45f, 0);
                break;
            case PropKind.Pillar:
                float tall = prop.Height - 0.2f;
                Place(tall < 1.6f ? "West/PillarStump" : tall < 2.6f ? "West/PillarMid" : "West/PillarTall", prop, tall, prop.Position.X * 1.7f, default, tall < 2.6f ? 1 : tall / 3.5f);
                break;
            case PropKind.Cottage:
                Place(MathF.Abs(prop.HalfWidth - prop.HalfDepth) < 0.1f ? "West/CottageB" : "West/CottageA", prop, 4, prop.Yaw + (prop.HalfWidth > prop.HalfDepth ? MathF.PI / 2 : 0));
                break;
            case PropKind.Crate:
                Place("West/Crate", prop, prop.HalfWidth * 2, prop.Yaw, default, prop.HalfWidth / 0.6f);
                break;
            case PropKind.Lantern:
                Place("East/StoneLantern", prop, 1.5f, prop.Position.Z * 0.9f);
                AddGlow(new Vector3(prop.Position.X, prop.Top - 0.32f, prop.Position.Z), 2.4f, 7.5f);
                break;
            case PropKind.Barrel:
                Place("West/Barrel", prop, 1.1f, prop.Position.X * 2.3f);
                break;
            case PropKind.Brazier:
                Place("West/Brazier", prop, 1, prop.Position.Z * 1.3f);
                AddFire(new Vector3(prop.Position.X, prop.Top - 0.1f, prop.Position.Z), 1);
                break;
            case PropKind.Well:
                Place("West/Well", prop, 1, 0.3f);
                break;
            case PropKind.Cart:
                Place("West/Cart", prop, 1, prop.Yaw);
                break;
            case PropKind.Fence:
                Place("West/Fence", prop, 1.05f, prop.Yaw);
                break;
            case PropKind.WeaponRack:
                Place("West/WeaponRack", prop, 1.5f, prop.Yaw);
                break;
            case PropKind.Sacks:
                Place("West/Sacks", prop, 0.55f, prop.Yaw);
                break;
            case PropKind.OfferingBox:
                Place("East/OfferingBox", prop, 0.61f, prop.Yaw);
                break;
            case PropKind.WaterBasin:
                Place("East/WaterBasin", prop, 1, prop.Yaw);
                break;
            case PropKind.Hokora:
                Place("East/Hokora", prop, 1.65f, prop.Yaw);
                break;
            case PropKind.Jizo:
                Place("East/Jizo", prop, 0.84f, prop.Yaw);
                break;
            case PropKind.IncenseBurner:
                Place("East/IncenseBurner", prop, 1.1f, 0);
                break;
            case PropKind.BambooFence:
                Place("East/BambooFence", prop, 1.05f, prop.Yaw);
                break;
            case PropKind.GardenWall:
                float length = MathF.Max(prop.HalfWidth, prop.HalfDepth) * 2;
                Place(length > 15 ? "East/GardenWall18" : length > 10 ? "East/GardenWall12" : "East/GardenWall9", prop, 2.6f, prop.Yaw + quarter);
                break;
            case PropKind.ShrinePlatform when prop.HalfWidth > 4:
                Place("East/ShrinePlatform", prop, 1.3f, 0);
                Place("East/ShrineSteps", prop, 1.3f, 0, new Vector3(-prop.HalfWidth, 0, 0));
                break;
            case PropKind.StonePlatform or PropKind.ShrinePlatform or PropKind.ToriiPost or PropKind.ShrineColumn:
            case PropKind.Oak or PropKind.Cedar or PropKind.CherryTree or PropKind.Bamboo or PropKind.Rock:
                break;
            default:
                StandIn(prop);
                break;
        }
    }

    // A model stands with its origin where the ground was when it was made: the top of its prop less the height the model was made for.
    private void Place(string model, Prop prop, float made, float yaw, Vector3 shift = default, float scale = 1)
    {
        if (!assets.HasModel(model))
        {
            StandIn(prop);
            return;
        }

        MeshInstance3D instance = assets.Model(model);
        Basis turn = new(Vector3.Up, yaw);
        instance.Transform = new Transform3D(turn.Scaled(Vector3.One * scale), new Vector3(prop.Position.X, prop.Top - (made * scale), prop.Position.Z) + (turn * shift));
        instance.SetInstanceShaderParameter("ground", arena.TerrainHeight(prop.Position.X, prop.Position.Z));
        AddChild(instance);
    }

    // What is only there to be seen has no prop to stand in for it, so a missing model simply leaves it out.
    private void AddDecor(Decor piece)
    {
        Basis turn = new(Vector3.Up, piece.Yaw);
        switch (piece.Kind)
        {
            case DecorKind.WallTorch:
                Put("West/WallTorch", piece.Position, turn);
                AddFire(piece.Position + (turn * new Vector3(0, 0.357f, 0.385f)), 0.4f);
                break;
            case DecorKind.Banner:
                Put("West/BannerPole", piece.Position, turn);
                Put("West/BannerCloth", piece.Position + (turn * new Vector3(0, 0.376f, 1.978f)), turn);
                break;
            case DecorKind.Rubble:
                Put("West/Rubble", piece.Position, turn);
                break;
            case DecorKind.SteppingStones:
                Put("East/SteppingStones", piece.Position, turn);
                break;
            case DecorKind.Nobori:
                Put("East/Nobori", piece.Position, turn);
                Put("East/NoboriCloth", piece.Position + (turn * new Vector3(0.4f, 4.03f, 0.025f)), turn);
                break;
            default:
                HangLantern(piece.Position);
                break;
        }
    }

    private void Put(string model, Vector3 position, Basis turn)
    {
        if (!assets.HasModel(model))
        {
            return;
        }

        MeshInstance3D instance = assets.Model(model);
        instance.Transform = new Transform3D(turn, position);
        instance.SetInstanceShaderParameter("ground", arena.TerrainHeight(position.X, position.Z));
        AddChild(instance);
    }

    private void HangLantern(Vector3 position)
    {
        Put("East/PaperLantern", position, Basis.Identity);
        AddGlow(position + new Vector3(0, -0.42f, 0), 1.2f, 5);
    }

    private void AddFire(Vector3 position, float size)
        => AddChild(new Fire(assets, size, quality) { Position = position });

    private void AddGlow(Vector3 position, float energy, float range)
        => AddChild(new OmniLight3D
        {
            Position = position,
            LightColor = new Color(1, 0.7f, 0.4f),
            LightEnergy = energy,
            OmniRange = range,
            OmniAttenuation = 1.5f,
            LightVolumetricFogEnergy = 2.5f,
            DistanceFadeEnabled = true,
            DistanceFadeBegin = 55,
            DistanceFadeLength = 15
        });

    private void StandIn(Prop prop)
    {
        Mesh mesh = prop.IsRound
            ? new CylinderMesh { TopRadius = prop.HalfWidth * 0.8f, BottomRadius = prop.HalfWidth, Height = prop.Height, RadialSegments = 12 }
            : new BoxMesh { Size = new Vector3(prop.HalfWidth * 2, prop.Height, prop.HalfDepth * 2) };
        MeshInstance3D instance = new() { Mesh = mesh, MaterialOverride = assets.Material("StoneBlocks"), Position = prop.Position + new Vector3(0, prop.Height / 2, 0), Rotation = new Vector3(0, prop.Yaw, 0) };
        instance.SetInstanceShaderParameter("ground", arena.TerrainHeight(prop.Position.X, prop.Position.Z));
        AddChild(instance);
    }

    // A gate is one model for its two posts, so the posts are shown in pairs.
    private void AddGates()
    {
        Prop[] posts = [.. arena.Props.Where(prop => prop.Kind == PropKind.ToriiPost)];
        for (int index = 0; index + 1 < posts.Length; index += 2)
        {
            if (!assets.HasModel("East/Torii"))
            {
                StandIn(posts[index]);
                StandIn(posts[index + 1]);
                continue;
            }

            Vector3 across = posts[index + 1].Position - posts[index].Position;
            Vector3 middle = (posts[index].Position + posts[index + 1].Position) / 2;
            MeshInstance3D gate = assets.Model("East/Torii");
            gate.Transform = new Transform3D(new Basis(Vector3.Up, MathF.Atan2(-across.Z, across.X)), new Vector3(middle.X, MathF.Min(posts[index].Top, posts[index + 1].Top) - 4.6f, middle.Z));
            gate.SetInstanceShaderParameter("ground", arena.TerrainHeight(middle.X, middle.Z));
            AddChild(gate);

            foreach (Vector3 spot in gateStreamers)
            {
                Put("East/Shide", gate.Transform * spot, gate.Basis);
            }
        }
    }

    // The hall of the shrine is one model for its four columns.
    private void AddShrine()
    {
        Prop[] columns = [.. arena.Props.Where(prop => prop.Kind == PropKind.ShrineColumn)];
        if (columns.Length == 0)
        {
            return;
        }

        if (!assets.HasModel("East/ShrinePavilion"))
        {
            foreach (Prop column in columns)
            {
                StandIn(column);
            }

            return;
        }

        Vector3 center = columns.Aggregate(Vector3.Zero, (sum, column) => sum + column.Position) / columns.Length;
        MeshInstance3D hall = assets.Model("East/ShrinePavilion");
        hall.Position = center;
        AddChild(hall);

        foreach (Vector3 spot in hallStreamers)
        {
            Put("East/Shide", center + spot, new Basis(Vector3.Up, -MathF.PI / 2));
        }

        foreach (Vector3 spot in hallTassels)
        {
            Put("East/RopeTassel", center + spot, Basis.Identity);
        }

        foreach (Vector3 spot in hallLanterns)
        {
            HangLantern(center + spot);
        }
    }
}
