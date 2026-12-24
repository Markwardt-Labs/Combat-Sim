namespace Markwardt.CombatSim;

/// <summary>Gives out what is under <c>Assets/</c> by name: materials, models, textures and shaders.</summary>
internal interface IAssetLibrary
{
    /// <summary>A tiling noise picture for shaders that need variation.</summary>
    Texture2D Noise { get; }

    /// <summary>Gets a material of <c>Assets/Materials/*.json</c>.</summary>
    /// <param name="name">The name of the material.</param>
    /// <returns>The material, shared by everything that uses it.</returns>
    Material Material(string name);

    /// <summary>Gets whether a file exists.</summary>
    /// <param name="path">The path under <c>Assets</c>, with its extension.</param>
    /// <returns>Whether it can be loaded.</returns>
    bool Has(string path);

    /// <summary>Tells whether a model exists.</summary>
    /// <param name="name">The path of the model under <c>Assets/Models</c> without its ending, such as <c>East/Torii</c>.</param>
    /// <returns>Whether there is such a model.</returns>
    bool HasModel(string name);

    /// <summary>Gets the mesh of a model, with every material replaced by the one of that name.</summary>
    /// <param name="name">The path of the model under <c>Assets/Models</c> without its ending.</param>
    /// <returns>The mesh, shared by everything that uses it.</returns>
    Mesh Mesh(string name);

    /// <summary>Makes a node that shows a model.</summary>
    /// <param name="name">The path of the model under <c>Assets/Models</c> without its ending.</param>
    /// <returns>A new node with the mesh of the model.</returns>
    MeshInstance3D Model(string name);

    /// <summary>Makes a copy of a whole model scene (a skeleton with its meshes), with every material replaced by the one of that name.</summary>
    /// <param name="path">The path of the scene under <c>Assets</c> with its ending.</param>
    /// <returns>The root of the new copy.</returns>
    Node3D Scene(string path);

    /// <summary>Gets a texture.</summary>
    /// <param name="path">The path of the picture under <c>Assets</c> with its ending.</param>
    /// <returns>The texture.</returns>
    Texture2D Texture(string path);

    /// <summary>Gets a shader.</summary>
    /// <param name="name">The name of the shader under <c>Assets/Shaders</c> without its ending.</param>
    /// <returns>The shader.</returns>
    Shader Shader(string name);
}

/// <inheritdoc cref="IAssetLibrary" />
internal sealed class AssetLibrary : IAssetLibrary
{
    private readonly string root = "res://Assets/";
    private readonly JsonSerializerOptions reading = new() { PropertyNameCaseInsensitive = true };
    private readonly Dictionary<string, Material> materials = [];
    private readonly Dictionary<string, Mesh> meshes = [];
    private readonly Dictionary<string, Shader> shaders = [];
    private readonly HashSet<Mesh> dressed = [];
    private Dictionary<string, MaterialDefinition>? definitions;
    private Texture2D? noise;

    /// <inheritdoc />
    public Texture2D Noise => noise ??= MakeNoise();

    /// <inheritdoc />
    public Material Material(string name)
    {
        if (!materials.TryGetValue(name, out Material? material))
        {
            definitions ??= ReadDefinitions();
            if (!definitions.TryGetValue(name, out MaterialDefinition? definition))
            {
                GD.PushWarning($"There is no material '{name}'.");
                definition = new MaterialDefinition { Tint = "8a8a8a" };
            }

            material = Build(definition);
            material.ResourceName = name;
            materials.Add(name, material);
        }

        return material;
    }

    /// <inheritdoc />
    public bool Has(string path)
        => ResourceLoader.Exists(root + path);

    /// <inheritdoc />
    public bool HasModel(string name)
        => ResourceLoader.Exists($"{root}Models/{name}.glb");

    /// <inheritdoc />
    public Mesh Mesh(string name)
    {
        if (!meshes.TryGetValue(name, out Mesh? mesh))
        {
            Node scene = ResourceLoader.Load<PackedScene>($"{root}Models/{name}.glb").Instantiate();
            mesh = Find(scene)?.Mesh ?? throw new InvalidOperationException($"The model '{name}' has no mesh.");
            scene.Free();
            Dress(mesh);
            meshes.Add(name, mesh);
        }

        return mesh;
    }

    /// <inheritdoc />
    public MeshInstance3D Model(string name)
        => new() { Mesh = Mesh(name), Name = name.Replace('/', '_') };

    /// <inheritdoc />
    public Node3D Scene(string path)
    {
        Node3D scene = ResourceLoader.Load<PackedScene>(root + path).Instantiate<Node3D>();
        foreach (Node node in scene.FindChildren("*", nameof(MeshInstance3D), true, false))
        {
            if (((MeshInstance3D)node).Mesh is { } mesh)
            {
                Dress(mesh);
            }
        }

        return scene;
    }

    /// <inheritdoc />
    public Texture2D Texture(string path)
        => ResourceLoader.Load<Texture2D>(root + path);

    /// <inheritdoc />
    public Shader Shader(string name)
    {
        if (!shaders.TryGetValue(name, out Shader? shader))
        {
            shader = ResourceLoader.Load<Shader>($"{root}Shaders/{name}.gdshader");
            shaders.Add(name, shader);
        }

        return shader;
    }

    private Dictionary<string, MaterialDefinition> ReadDefinitions()
    {
        Dictionary<string, MaterialDefinition> found = [];
        foreach (string file in DirAccess.GetFilesAt($"{root}Materials").Where(file => file.EndsWith(".json", StringComparison.Ordinal)).Order())
        {
            string text = FileAccess.GetFileAsString($"{root}Materials/{file}");
            foreach ((string name, MaterialDefinition definition) in JsonSerializer.Deserialize<Dictionary<string, MaterialDefinition>>(text, reading) ?? [])
            {
                found[name] = definition;
            }
        }

        return found;
    }

    private MeshInstance3D? Find(Node node)
        => node as MeshInstance3D ?? node.GetChildren().Select(Find).FirstOrDefault(found => found is not null);

    private void Dress(Mesh mesh)
    {
        if (!dressed.Add(mesh))
        {
            return;
        }

        for (int surface = 0; surface < mesh.GetSurfaceCount(); surface++)
        {
            if (mesh.SurfaceGetMaterial(surface) is { ResourceName: { Length: > 0 } name })
            {
                mesh.SurfaceSetMaterial(surface, Material(name));
            }
        }
    }

    private Material Build(MaterialDefinition definition)
        => definition.Kind switch
        {
            "skin" => new StandardMaterial3D
            {
                AlbedoTexture = Picture(definition),
                AlbedoColor = Shade(definition),
                Roughness = 0.46f,
                MetallicSpecular = 0.4f,
                SubsurfScatterEnabled = true,
                SubsurfScatterStrength = 0.22f,
                SubsurfScatterSkinMode = true,
                RimEnabled = true,
                Rim = 0.12f,
                RimTint = 0.6f
            },
            "hair" => new StandardMaterial3D
            {
                AlbedoTexture = Picture(definition),
                AlbedoColor = Shade(definition),
                Roughness = 0.42f,
                MetallicSpecular = 0.35f,
                Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor,
                AlphaScissorThreshold = 0.32f,
                AlphaAntialiasingMode = BaseMaterial3D.AlphaAntiAliasing.AlphaToCoverage,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled
            },
            "eye" => new StandardMaterial3D { AlbedoTexture = Picture(definition), AlbedoColor = Shade(definition), Roughness = 0.12f, MetallicSpecular = 0.6f },
            "foliage" => BuildFoliage(definition),
            _ => BuildSurface(definition)
        };

    private Texture2D? Picture(MaterialDefinition definition)
        => definition.Color is { } path ? Texture(path) : null;

    private Color Shade(MaterialDefinition definition)
        => definition.Tint is { } tint ? new Color(tint) : Colors.White;

    private ShaderMaterial BuildFoliage(MaterialDefinition definition)
    {
        ShaderMaterial material = new() { Shader = Shader("Foliage") };
        material.SetShaderParameter("albedo_tex", Picture(definition) ?? throw new InvalidOperationException("Foliage needs a picture."));
        material.SetShaderParameter("tint", Shade(definition));
        material.SetShaderParameter("rough", definition.Rough);
        material.SetShaderParameter("lean", definition.Lean);
        material.SetShaderParameter("flutter", definition.Flutter);
        material.SetShaderParameter("through", definition.Through);
        material.SetShaderParameter("reach", definition.Reach);
        if (definition.Normal is { } normal)
        {
            material.SetShaderParameter("has_normal", true);
            material.SetShaderParameter("normal_tex", Texture(normal));
        }

        return material;
    }

    private ShaderMaterial BuildSurface(MaterialDefinition definition)
    {
        ShaderMaterial material = new() { Shader = Shader(definition.Sided || definition.Sway > 0 ? "SurfaceDouble" : "Surface") };
        material.SetShaderParameter("tint", definition.Tint is { } tint ? new Color(tint) : Colors.White);
        material.SetShaderParameter("rough", definition.Rough);
        material.SetShaderParameter("rough_scale", definition.RoughScale);
        material.SetShaderParameter("metal", definition.Metal ?? (definition.Set is null ? 0 : -1));
        material.SetShaderParameter("moss", definition.Moss);
        material.SetShaderParameter("climb", definition.Climb);
        material.SetShaderParameter("wet", definition.Wet);
        material.SetShaderParameter("sway", definition.Sway);
        material.SetShaderParameter("lean", definition.Lean);
        material.SetShaderParameter("noise_tex", Noise);
        if (definition.Paint is { } paint)
        {
            material.SetShaderParameter("paint", new Color(paint));
        }

        if (definition.Glow is { } glow)
        {
            material.SetShaderParameter("glow", new Color(glow));
            material.SetShaderParameter("glow_energy", definition.Energy);
        }

        if (definition.Moss > 0)
        {
            material.SetShaderParameter("moss_tex", Texture("Textures/Moss/Moss_Color.jpg"));
        }

        if (definition.Set is { } set)
        {
            material.SetShaderParameter("has_textures", true);
            material.SetShaderParameter("uv_scale", 1 / definition.Size);
            material.SetShaderParameter("albedo_tex", Texture($"Textures/{set}/{set}_Color.jpg"));
            material.SetShaderParameter("normal_tex", Texture($"Textures/{set}/{set}_Normal.jpg"));
            material.SetShaderParameter("orm_tex", Texture($"Textures/{set}/{set}_ORM.jpg"));
        }

        return material;
    }

    private ImageTexture MakeNoise()
    {
        FastNoiseLite source = new() { NoiseType = FastNoiseLite.NoiseTypeEnum.Simplex, Frequency = 0.02f, FractalOctaves = 4, Seed = 7 };
        Image image = source.GetSeamlessImage(256, 256);
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }
}
