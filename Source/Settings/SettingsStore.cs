namespace Markwardt.CombatSim;

/// <summary>Keeps the settings in a file.</summary>
internal interface ISettingsStore
{
    /// <summary>The current settings.</summary>
    GameSettingsData Current { get; }

    /// <summary>Changes the settings and writes them to the file.</summary>
    /// <param name="settings">The new settings.</param>
    void Save(GameSettingsData settings);
}

/// <inheritdoc cref="ISettingsStore" />
internal sealed class SettingsStore : ISettingsStore
{
    /// <summary>Reads the settings, falling back to the defaults when there are none or they cannot be read.</summary>
    public SettingsStore()
        => Current = Load();

    private readonly string path = "user://settings.json";
    private readonly JsonSerializerOptions options = new() { WriteIndented = true };

    /// <inheritdoc />
    public GameSettingsData Current { get; private set; }

    /// <inheritdoc />
    public void Save(GameSettingsData settings)
    {
        if (settings == Current)
        {
            return;
        }

        Current = settings;
        using FileAccess? file = FileAccess.Open(path, FileAccess.ModeFlags.Write);
        file?.StoreString(JsonSerializer.Serialize(settings, options));
    }

    private GameSettingsData Load()
    {
        if (!FileAccess.FileExists(path))
        {
            return new GameSettingsData();
        }

        try
        {
            GameSettingsData loaded = JsonSerializer.Deserialize<GameSettingsData>(FileAccess.GetFileAsString(path)) ?? new GameSettingsData();
            return loaded with { Loadout = loaded.Loadout.Sanitize() };
        }
        catch (JsonException)
        {
            return new GameSettingsData();
        }
    }
}
