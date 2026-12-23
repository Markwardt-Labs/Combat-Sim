namespace Markwardt.CombatSim;

/// <summary>Placeholder sounds, synthesized once when the game starts so that no audio files are needed.</summary>
internal interface ISoundBank
{
    /// <summary>Gets a sound.</summary>
    /// <param name="kind">Which.</param>
    /// <returns>The sound.</returns>
    AudioStreamWav Get(SoundKind kind);
}

/// <inheritdoc cref="ISoundBank" />
internal sealed class SoundBank : ISoundBank
{
    private readonly int rate = 22050;
    private readonly Random random = new(11);
    private readonly Dictionary<SoundKind, AudioStreamWav> sounds;

    /// <summary>Synthesizes every sound.</summary>
    public SoundBank()
        => sounds = new Dictionary<SoundKind, AudioStreamWav>
        {
            [SoundKind.Swing] = Make(0.16f, time => Noise() * Hump(time, 0.16f) * 0.35f, 0.25f),
            [SoundKind.HeavySwing] = Make(0.28f, time => Noise() * Hump(time, 0.28f) * 0.5f, 0.12f),
            [SoundKind.Hit] = Make(0.16f, time => ((Noise() * 0.7f) + Tone(time, 160 - (500 * time))) * Fade(time, 24) * 0.7f, 0.5f),
            [SoundKind.HeavyHit] = Make(0.34f, time => ((Noise() * 0.6f) + (Tone(time, 95 - (150 * time)) * 1.2f)) * Fade(time, 11) * 0.85f, 0.35f),
            [SoundKind.Block] = Make(0.2f, time => (Tone(time, 640) + (Tone(time, 1130) * 0.6f) + (Noise() * 0.4f)) * Fade(time, 22) * 0.35f, 0.8f),
            [SoundKind.Parry] = Make(0.6f, time => (Tone(time, 1480) + (Tone(time, 2217) * 0.7f) + (Tone(time, 3310) * 0.4f) + (Noise() * Fade(time, 60))) * Fade(time, 7) * 0.33f, 1),
            [SoundKind.GuardBreak] = Make(0.5f, time => ((Noise() * 0.8f) + Tone(time, 320 - (500 * time))) * Fade(time, 7) * 0.6f, 0.6f),
            [SoundKind.Dodge] = Make(0.18f, time => Noise() * Hump(time, 0.18f) * 0.22f, 0.4f),
            [SoundKind.Magic] = Make(0.42f, time => (Tone(time, 420 + (900 * time)) + (Tone(time, 634 + (1300 * time)) * 0.5f)) * Hump(time, 0.42f) * 0.3f, 1),
            [SoundKind.Shoot] = Make(0.14f, time => ((Noise() * 0.5f) + Tone(time, 260 + (1200 * time))) * Fade(time, 28) * 0.35f, 0.7f),
            [SoundKind.Blast] = Make(0.8f, time => ((Noise() * 0.9f) + Tone(time, 70 - (40 * time))) * Fade(time, 5) * 0.85f, 0.15f),
            [SoundKind.Thunder] = Make(0.7f, time => Noise() * Fade(time, 6) * (0.6f + (0.4f * MathF.Sin(time * 140))) * 0.8f, 0.55f),
            [SoundKind.Grab] = Make(0.2f, time => ((Noise() * 0.5f) + Tone(time, 120)) * Fade(time, 16) * 0.6f, 0.2f),
            [SoundKind.Death] = Make(0.9f, time => (Tone(time, 210 - (150 * time)) + (Tone(time, 105 - (70 * time)) * 0.8f)) * Fade(time, 4) * 0.55f, 0.6f),
            [SoundKind.Pickup] = Make(0.34f, time => (Tone(time, time < 0.1f ? 660 : 990) + (Tone(time, time < 0.1f ? 1320 : 1980) * 0.3f)) * Fade(time, 8) * 0.3f, 1),
            [SoundKind.Click] = Make(0.05f, time => Tone(time, 520) * Fade(time, 70) * 0.35f, 1)
        };

    /// <inheritdoc />
    public AudioStreamWav Get(SoundKind kind)
        => sounds[kind];

    // The last argument is a low pass filter: one lets everything through, small values only a dull rumble.
    private AudioStreamWav Make(float seconds, Func<float, float> wave, float brightness)
    {
        int count = (int)(seconds * rate);
        byte[] data = new byte[count * 2];
        float smooth = 0;

        for (int index = 0; index < count; index++)
        {
            smooth += (wave((float)index / rate) - smooth) * brightness;
            float ending = MathF.Min(1, (count - index) / 200f);
            short sample = (short)(Math.Clamp(smooth * ending, -1, 1) * short.MaxValue);
            BitConverter.TryWriteBytes(data.AsSpan(index * 2), sample);
        }

        return new AudioStreamWav { Data = data, Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = rate };
    }

    private float Noise()
        => (random.NextSingle() * 2) - 1;

    private float Tone(float time, float frequency)
        => MathF.Sin(time * frequency * MathF.Tau);

    private float Fade(float time, float speed)
        => MathF.Exp(-time * speed);

    private float Hump(float time, float length)
        => MathF.Sin(MathF.PI * Math.Clamp(time / length, 0, 1));
}
