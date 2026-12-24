namespace Markwardt.CombatSim;

/// <summary>What is remembered between sessions.</summary>
internal sealed record GameSettingsData
{
    /// <summary>The player's name.</summary>
    public string Name { get; init; } = "Wanderer";

    /// <summary>What the player fights with.</summary>
    public Loadout Loadout { get; init; } = new(ClassKind.Samurai, WeaponKind.Katana, WeaponKind.Naginata);

    /// <summary>The address last joined.</summary>
    public string Address { get; init; } = "127.0.0.1";

    /// <summary>The port last used.</summary>
    public int Port { get; init; } = NetConfig.DefaultPort;

    /// <summary>The bots last hosted with.</summary>
    public int Bots { get; init; } = 5;

    /// <summary>A factor on the mouse speed.</summary>
    public float Sensitivity { get; init; } = 1;

    /// <summary>Whether a quick sideways flick of the mouse or stick moves a lock on to the next enemy.</summary>
    public bool FlickLock { get; init; } = true;

    /// <summary>The loudness from 0 to 1.</summary>
    public float Volume { get; init; } = 0.7f;

    /// <summary>Whether the game fills the screen.</summary>
    public bool Fullscreen { get; init; }

    /// <summary>How much the picture may cost to draw.</summary>
    public GraphicsQuality Quality { get; init; } = GraphicsQuality.High;
}
