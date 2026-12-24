namespace Markwardt.CombatSim;

/// <summary>
/// Everything that grows in an arena: a tree, a stand of bamboo or a boulder for each prop of that kind, ground cover wherever the
/// forest floor shows, and the woods on the hills around it. Only the props are solid: the rest stands where nobody walks or is too
/// small to be in the way.
/// </summary>
internal sealed partial class Vegetation : Node3D
{
    /// <summary>The render layer of everything with leaves, which the rain falls through: only what is on the first layer stops it.</summary>
    public static readonly uint Layer = 2;

    /// <summary>Plants an arena.</summary>
    /// <param name="arena">The arena.</param>
    /// <param name="assets">Where the models come from.</param>
    /// <param name="painter">What covers the ground where.</param>
    /// <param name="terrain">The shape of the ground as it is drawn, hills included.</param>
    /// <param name="quality">How much the picture may cost.</param>
    public Vegetation(Arena arena, IAssetLibrary assets, GroundPainter painter, TerrainShape terrain, GraphicsQuality quality)
    {
        this.arena = arena;
        this.assets = assets;
        this.painter = painter;
        this.terrain = terrain;
        this.quality = quality;
        random = new Random(unchecked((int)arena.Seed));

        foreach (Prop prop in arena.Props)
        {
            for (int z = (int)MathF.Floor((prop.Position.Z - prop.Reach - 3) / cell); z <= (int)MathF.Floor((prop.Position.Z + prop.Reach + 3) / cell); z++)
            {
                for (int x = (int)MathF.Floor((prop.Position.X - prop.Reach - 3) / cell); x <= (int)MathF.Floor((prop.Position.X + prop.Reach + 3) / cell); x++)
                {
                    if (!nearby.TryGetValue((x, z), out List<Prop>? list))
                    {
                        nearby.Add((x, z), list = []);
                    }

                    list.Add(prop);
                }
            }
        }

        float reach = Arena.Radius + 14;
        float grassStep = quality switch { GraphicsQuality.Low => 1.9f, GraphicsQuality.Medium => 1.4f, _ => 1.1f };
        steps.Add(() =>
        {
            foreach (Prop prop in arena.Props)
            {
                Plant(prop);
            }
        });
        steps.Add(() => Scatter(grasses, grassStep, reach, 0.38f, 0.6f, 1.5f, 0.35f, false, 0.5f));
        steps.Add(() => Scatter(ferns, quality >= GraphicsQuality.High ? 4.6f : 6, reach, 0.5f, 0.8f, 1.5f, 0.6f, false, 0.36f));
        steps.Add(() => Scatter(shrubs, 5.5f, reach, 0.5f, 1.2f, 2.2f, 0.4f, false, 0.4f));
        steps.Add(() => Scatter(stones, 9.5f, reach, 0.3f, 0.14f, 0.4f, 1.2f, true, 0));
        steps.Add(() => Scatter(stumps, 23, reach, 0.6f, 0.7f, 1.2f, 1.6f, true, 0));
        steps.Add(GrowWoods);
    }

    private readonly Arena arena;
    private readonly IAssetLibrary assets;
    private readonly GroundPainter painter;
    private readonly TerrainShape terrain;
    private readonly GraphicsQuality quality;
    private readonly Random random;
    private readonly Dictionary<(int X, int Z), List<Prop>> nearby = [];
    private readonly List<Action> steps = [];
    private readonly float chunk = 26;
    private readonly float cell = 8;
    private readonly string[] oaks = ["Nature/Oak1", "Nature/Oak2"];
    private readonly string[] cedars = ["Nature/Cedar1", "Nature/Cedar2"];
    private readonly string[] cherries = ["Nature/Cherry1", "Nature/Maple1", "Nature/Cherry2", "Nature/Cherry1"];
    private readonly string[] bamboos = ["Nature/Bamboo1", "Nature/Bamboo2"];
    private readonly string[] boulders = ["Nature/Rock03", "Nature/Rock04", "Nature/Rock06", "Nature/Rock11", "Nature/Rock12", "Nature/Rock13", "Nature/Rock08"];
    private readonly string[] stones = ["Nature/Rock07", "Nature/Rock08", "Nature/Rock09", "Nature/Rock10", "Nature/Rock12", "Nature/Rock01", "Nature/Rock05"];
    private readonly string[] ferns = ["Nature/Fern1", "Nature/Fern2", "Nature/Fern3", "Nature/Fern4"];
    private readonly string[] grasses = ["Nature/Grass1", "Nature/Grass2"];
    private readonly string[] shrubs = ["Nature/Shrub1", "Nature/Shrub2"];
    private readonly string[] stumps = ["Nature/Stump1", "Nature/Stump2"];

    /// <summary>What is left to do before everything stands, to be done one step per frame so that no frame takes long.</summary>
    public IReadOnlyList<Action> Steps => steps;

    private void Plant(Prop prop)
    {
        int pick = random.Next(1000);
        float yaw = (float)(random.NextDouble() * Math.Tau);
        switch (prop.Kind)
        {
            case PropKind.Oak:
                Stand(oaks[pick % oaks.Length], prop, prop.HalfWidth / 0.45f, yaw);
                break;
            case PropKind.Cedar:
                Stand(cedars[pick % cedars.Length], prop, prop.HalfWidth / 0.6f, yaw);
                break;
            case PropKind.CherryTree:
                Stand(cherries[pick % cherries.Length], prop, prop.HalfWidth / 0.4f, yaw);
                break;
            case PropKind.Bamboo:
                Stand(bamboos[pick % bamboos.Length], prop, prop.HalfWidth / 0.55f, yaw);
                break;
            case PropKind.Rock:
                Rest(boulders[pick % boulders.Length], prop, yaw);
                break;
            default:
                break;
        }
    }

    // A plant stands on the ground at the middle of its prop, as thick as the prop is wide.
    private void Stand(string model, Prop prop, float scale, float yaw)
    {
        if (!assets.HasModel(model))
        {
            return;
        }

        float ground = arena.TerrainHeight(prop.Position.X, prop.Position.Z);
        Transform3D place = new(new Basis(Vector3.Up, yaw).Scaled(Vector3.One * scale), new Vector3(prop.Position.X, ground, prop.Position.Z));
        MeshInstance3D instance = assets.Model(model);
        instance.Transform = place;
        instance.Layers = Layer;
        instance.SetInstanceShaderParameter("ground", ground);
        AddChild(instance);

        // From afar its light twin stands in for it: the same plant with its thin wood left out and fewer, larger cards.
        if (assets.HasModel(model + "Low"))
        {
            float swap = quality switch { GraphicsQuality.Low => 24, GraphicsQuality.Medium => 34, GraphicsQuality.High => 46, _ => 64 };
            MeshInstance3D twin = assets.Model(model + "Low");
            twin.Transform = place;
            twin.Layers = Layer;
            twin.SetInstanceShaderParameter("ground", ground);
            instance.VisibilityRangeEnd = swap;
            instance.VisibilityRangeEndMargin = 3;
            twin.VisibilityRangeBegin = swap;
            twin.VisibilityRangeBeginMargin = 3;
            AddChild(twin);
        }
    }

    // A boulder fills the cylinder of its prop: as wide, and about as high, so that whoever stands on the prop stands on the rock.
    private void Rest(string model, Prop prop, float yaw)
    {
        if (!assets.HasModel(model))
        {
            return;
        }

        MeshInstance3D instance = assets.Model(model);
        Aabb box = instance.Mesh.GetAabb();
        float wide = prop.HalfWidth * 2.1f / ((box.Size.X + box.Size.Z) / 2);
        float high = Math.Clamp((prop.Height - 0.2f) / (box.End.Y * wide), 0.85f, 1.6f) * wide;
        float ground = arena.TerrainHeight(prop.Position.X, prop.Position.Z);
        Vector3 middle = box.GetCenter();
        Basis turn = new Basis(Vector3.Up, yaw).Scaled(new Vector3(wide, high, wide));
        instance.Transform = new Transform3D(turn, new Vector3(prop.Position.X, prop.Top - (box.End.Y * high), prop.Position.Z) - (turn * new Vector3(middle.X, 0, middle.Z)));
        instance.SetInstanceShaderParameter("ground", ground);
        AddChild(instance);
    }

    // Ground cover wherever the forest floor shows: a spot is tried in every cell of a grid, a little off its middle, and what is kept is drawn in batches by patch of ground so that far patches are skipped.
    private void Scatter(string[] models, float step, float reach, float least, float small, float large, float clearance, bool sinks, float patches)
    {
        if (!models.All(assets.HasModel))
        {
            return;
        }

        Dictionary<(int X, int Z, string Model), List<Transform3D>> batches = [];

        for (float z = -reach; z < reach; z += step)
        {
            for (float x = -reach; x < reach; x += step)
            {
                Vector3 spot = new(x + ((float)random.NextDouble() * step), 0, z + ((float)random.NextDouble() * step));
                float chance = (float)random.NextDouble();
                float size = Mathf.Lerp(small, large, (float)random.NextDouble() * (float)random.NextDouble());
                float yaw = (float)(random.NextDouble() * Math.Tau);
                string model = models[random.Next(models.Length)];
                if (spot.Length() > reach)
                {
                    continue;
                }

                Color cover = painter.Look(spot.X, spot.Z);
                float open = 1 - MathF.Max(MathF.Max(cover.R, cover.B), MathF.Max(cover.A, cover.G * 0.8f));
                if (open < least || chance > open || painter.Variation(spot.X, spot.Z) < patches || IsTaken(spot, clearance * size))
                {
                    continue;
                }

                spot.Y = arena.TerrainHeight(spot.X, spot.Z) - (sinks ? 0.05f * size : 0);
                (int, int, string) key = ((int)MathF.Floor(spot.X / chunk), (int)MathF.Floor(spot.Z / chunk), model);
                if (!batches.TryGetValue(key, out List<Transform3D>? spots))
                {
                    batches.Add(key, spots = []);
                }

                spots.Add(new Transform3D(new Basis(Vector3.Up, yaw).Scaled(Vector3.One * size), spot));
            }
        }

        foreach (((int _, int _, string model), List<Transform3D> spots) in batches)
        {
            AddChild(new MultiMeshInstance3D
            {
                Multimesh = Batch(model, spots),
                Layers = sinks ? 1 : Layer,
                CastShadow = sinks ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off,
                VisibilityRangeEnd = sinks ? 0 : 64 + chunk
            });
        }
    }

    private bool IsTaken(Vector3 spot, float margin)
    {
        if (!nearby.TryGetValue(((int)MathF.Floor(spot.X / cell), (int)MathF.Floor(spot.Z / cell)), out List<Prop>? list))
        {
            return false;
        }

        foreach (Prop prop in list)
        {
            if (prop.Covers(new Vector3(spot.X, prop.Position.Y, spot.Z), margin))
            {
                return true;
            }
        }

        return false;
    }

    // The woods beyond where fighters can go: whole trees close to the rim, and lighter ones behind them and up the hills.
    private void GrowWoods()
    {
        if (!oaks.Concat(cedars).Concat(bamboos).Select(model => model + "Low").Concat(["Nature/CedarFar", "Nature/OakFar", "Nature/BambooFar"]).All(assets.HasModel))
        {
            return;
        }

        Dictionary<(int X, int Z, string Model), List<Transform3D>> batches = [];
        float far = quality switch { GraphicsQuality.Low => 170, GraphicsQuality.Medium => 210, _ => 250 };
        float inner = Arena.Radius + 2.5f;
        float step = 7.5f;
        for (float z = -far; z < far; z += step)
        {
            for (float x = -far; x < far; x += step)
            {
                Vector3 spot = new(x + ((float)random.NextDouble() * step), 0, z + ((float)random.NextDouble() * step));
                float chance = (float)random.NextDouble();
                float size = Mathf.Lerp(0.8f, 1.35f, (float)random.NextDouble());
                float yaw = (float)(random.NextDouble() * Math.Tau);
                int pick = random.Next(100);
                float distance = spot.Length();
                bool isNear = distance < inner + 11;
                if (distance < inner || distance > far || chance > (isNear ? 0.45f : Mathf.Lerp(0.8f, 0.3f, Math.Clamp((distance - inner) / 120, 0, 1))))
                {
                    continue;
                }

                bool isEast = spot.X + ((pick % 7) - 3) * 4 > 0;
                string model = isEast
                    ? pick < 72 ? (isNear ? cedars[pick % 2] + "Low" : "Nature/CedarFar") : pick < 86 ? (isNear ? bamboos[pick % 2] + "Low" : "Nature/BambooFar") : (isNear ? oaks[pick % 2] + "Low" : "Nature/OakFar")
                    : pick < 62 ? (isNear ? oaks[pick % 2] + "Low" : "Nature/OakFar") : (isNear ? cedars[pick % 2] + "Low" : "Nature/CedarFar");
                spot.Y = terrain.Height(spot.X, spot.Z) - 0.3f;
                size *= 1 + (Math.Clamp((distance - 130) / 150, 0, 1) * 0.5f);
                (int, int, string) key = ((int)MathF.Floor(spot.X / 90), (int)MathF.Floor(spot.Z / 90), model);
                if (!batches.TryGetValue(key, out List<Transform3D>? spots))
                {
                    batches.Add(key, spots = []);
                }

                spots.Add(new Transform3D(new Basis(Vector3.Up, yaw).Scaled(Vector3.One * size), spot));
            }
        }

        foreach (((int _, int _, string model), List<Transform3D> spots) in batches)
        {
            AddChild(new MultiMeshInstance3D { Multimesh = Batch(model, spots), Layers = Layer, CastShadow = model.EndsWith("Far", StringComparison.Ordinal) ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On });
        }
    }

    private MultiMesh Batch(string model, List<Transform3D> spots)
    {
        MultiMesh batch = new() { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = assets.Mesh(model), InstanceCount = spots.Count };
        for (int index = 0; index < spots.Count; index++)
        {
            batch.SetInstanceTransform(index, spots[index]);
        }

        return batch;
    }
}
