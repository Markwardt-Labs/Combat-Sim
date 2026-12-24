namespace Markwardt.CombatSim;

/// <summary>The animations fighters are shown with.</summary>
internal interface IClipLibrary
{
    /// <summary>Gets an animation.</summary>
    /// <param name="name">The file and the animation in it, such as <c>UAL1/Idle</c>.</param>
    /// <returns>The animation, which is empty and standing when there is none by that name.</returns>
    BodyClip Clip(string name);
}

/// <summary>
/// Reads the animation files under <c>Assets/Animations</c> and samples what is asked for. The files are imported onto the humanoid
/// profile, so their tracks are named after its bones. Where the body goes is up to the fight, so the path of the root is left
/// out and whatever the hips travel within a clip is taken out of it.
/// </summary>
internal sealed class ClipLibrary : IClipLibrary
{
    private readonly string root = "res://Assets/Animations/";
    private readonly float rate = 30;
    private readonly float drift = 0.1f;
    private readonly Vector3 stance = new(0, 0, -0.1f);
    private readonly Dictionary<string, BodyClip> clips = [];
    private readonly Dictionary<string, (AnimationLibrary Animations, Quaternion[] Rests)> files = [];

    /// <inheritdoc />
    public BodyClip Clip(string name)
    {
        if (!clips.TryGetValue(name, out BodyClip? clip))
        {
            clip = Bake(name);
            clips.Add(name, clip);
        }

        return clip;
    }

    private BodyClip Bake(string name)
    {
        string[] parts = name.Split('/');
        (AnimationLibrary animations, Quaternion[] rest) = Open(parts[0]);

        if (parts.Length < 2 || !animations.HasAnimation(parts[1]))
        {
            GD.PushWarning($"There is no animation '{name}'.");
            return new BodyClip(name, 1, true, rate, [.. rest, .. rest], [Vector3.Up, Vector3.Up]);
        }

        Animation animation = animations.GetAnimation(parts[1]);
        string[] bones = Enum.GetNames<BodyBone>();
        int[] tracks = [.. bones.Select(bone => animation.FindTrack($"%GeneralSkeleton:{bone}", Animation.TrackType.Rotation3D))];
        int place = animation.FindTrack("%GeneralSkeleton:Hips", Animation.TrackType.Position3D);
        bool loops = animation.LoopMode != Animation.LoopModeEnum.None;
        float length = (float)animation.Length;
        int samples = Math.Max(2, (int)MathF.Ceiling(length * rate) + 1);
        Quaternion[] rotations = new Quaternion[samples * BodyFrame.Count];
        Vector3[] hips = new Vector3[samples];

        for (int sample = 0; sample < samples; sample++)
        {
            double time = Math.Min(length, sample / rate);

            for (int bone = 0; bone < BodyFrame.Count; bone++)
            {
                rotations[(sample * BodyFrame.Count) + bone] = tracks[bone] < 0 ? rest[bone] : animation.RotationTrackInterpolate(tracks[bone], time).Normalized();
            }

            hips[sample] = place < 0 ? Vector3.Up : animation.PositionTrackInterpolate(place, time);
        }

        if (!loops)
        {
            Settle(hips);
        }

        return new BodyClip(name, length, loops, rate, rotations, hips);
    }

    // Takes the travel out of the hips and keeps the quick sway: what is left of each sample is how far it is from a smoothed path, set back to where the hips are when standing.
    private void Settle(Vector3[] hips)
    {
        int reach = (int)MathF.Ceiling(drift * rate * 3);
        Vector3[] path = new Vector3[hips.Length];

        for (int sample = 0; sample < hips.Length; sample++)
        {
            Vector3 sum = Vector3.Zero;
            float total = 0;

            for (int offset = -reach; offset <= reach; offset++)
            {
                float distance = offset / (drift * rate);
                float weight = MathF.Exp(-0.5f * distance * distance);
                sum += hips[Math.Clamp(sample + offset, 0, hips.Length - 1)] * weight;
                total += weight;
            }

            path[sample] = sum / total;
        }

        for (int sample = 0; sample < hips.Length; sample++)
        {
            hips[sample] = new Vector3(hips[sample].X - path[sample].X, hips[sample].Y, hips[sample].Z - path[sample].Z) + stance;
        }
    }

    private (AnimationLibrary Animations, Quaternion[] Rests) Open(string file)
    {
        if (!files.TryGetValue(file, out (AnimationLibrary Animations, Quaternion[] Rests) opened))
        {
            Node scene = ResourceLoader.Load<PackedScene>($"{root}{file}.glb").Instantiate();
            AnimationPlayer player = scene.FindChildren("*", nameof(AnimationPlayer), true, false).OfType<AnimationPlayer>().First();
            Skeleton3D skeleton = scene.FindChildren("*", nameof(Skeleton3D), true, false).OfType<Skeleton3D>().First();
            opened = (player.GetAnimationLibrary(player.GetAnimationLibraryList()[0]), new BodyFrame(skeleton).Local);
            scene.Free();
            files.Add(file, opened);
        }

        return opened;
    }
}
