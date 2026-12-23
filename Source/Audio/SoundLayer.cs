namespace Markwardt.CombatSim;

/// <summary>Plays sounds in the world.</summary>
/// <param name="bank">The sounds.</param>
internal sealed partial class SoundLayer(ISoundBank bank) : Node3D
{
    private readonly List<AudioStreamPlayer3D> players = [];
    private readonly int voices = 28;
    private int next;

    /// <inheritdoc />
    public override void _Ready()
    {
        for (int index = 0; index < voices; index++)
        {
            AudioStreamPlayer3D player = new() { UnitSize = 9, MaxDistance = 70, AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance };
            players.Add(player);
            AddChild(player);
        }
    }

    /// <summary>Plays a sound, never twice quite the same.</summary>
    /// <param name="kind">The sound.</param>
    /// <param name="place">Where.</param>
    /// <param name="volume">Its loudness in decibels.</param>
    public void Play(SoundKind kind, Vector3 place, float volume = 0)
    {
        AudioStreamPlayer3D player = players[next];
        next = (next + 1) % players.Count;
        player.Stream = bank.Get(kind);
        player.Position = place;
        player.VolumeDb = volume;
        player.PitchScale = 0.92f + (GD.Randf() * 0.16f);
        player.Play();
    }
}
