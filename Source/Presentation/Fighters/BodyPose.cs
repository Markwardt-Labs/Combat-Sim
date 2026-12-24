namespace Markwardt.CombatSim;

/// <summary>
/// A pose of a body: the rotation of every driven bone against its parent, where the hips are, and how the body as a whole is turned.
/// It is changed in place, since one is made for every fighter in every frame.
/// </summary>
internal sealed class BodyPose
{
    /// <summary>The rotation of each bone against its parent.</summary>
    public Quaternion[] Rotations { get; } = new Quaternion[BodyFrame.Count];

    /// <summary>Where the hips are, in heights of the hips at rest.</summary>
    public Vector3 Hips { get; set; } = Vector3.Up;

    /// <summary>How far the whole body is turned around its upright axis, in radians.</summary>
    public float Turn { get; set; }

    /// <summary>How the whole body is tipped around its middle, as in a fall or a throw.</summary>
    public Quaternion Tilt { get; set; } = Quaternion.Identity;

    /// <summary>How far the whole body is raised, in meters.</summary>
    public float Lift { get; set; }

    /// <summary>How firmly the hands are closed, from 0 for open to 1 for a fist.</summary>
    public float Grip { get; set; } = 1;

    /// <summary>How much the second hand holds on to the weapon, from 0 to 1.</summary>
    public float Hold { get; set; } = 1;

    /// <summary>
    /// Where the right hand is to be, against the body: +X is left, +Y is up and +Z is ahead, in meters for a body whose hips rest
    /// 0.92 high.
    /// </summary>
    public Vector3 Reach { get; set; }

    /// <summary>How much the right hand goes there rather than where the bones have it, from 0 to 1.</summary>
    public float Reaching { get; set; }

    /// <summary>Where the weapon is to point, against the body.</summary>
    public Vector3 Point { get; set; } = Vector3.Back;

    /// <summary>Where the edge of the weapon is to face, against the body.</summary>
    public Vector3 Facing { get; set; } = Vector3.Down;

    /// <summary>How much the weapon points there rather than where the hand has it, from 0 to 1.</summary>
    public float Pointing { get; set; }

    /// <summary>Takes over another pose.</summary>
    /// <param name="other">The pose to copy.</param>
    public void Copy(BodyPose other)
    {
        Array.Copy(other.Rotations, Rotations, Rotations.Length);
        Hips = other.Hips;
        Turn = other.Turn;
        Tilt = other.Tilt;
        Lift = other.Lift;
        Grip = other.Grip;
        Hold = other.Hold;
        Reach = other.Reach;
        Reaching = other.Reaching;
        Point = other.Point;
        Facing = other.Facing;
        Pointing = other.Pointing;
    }

    /// <summary>Drops everything but the bones and the hips, as before anything was added to an animation.</summary>
    public void Clear()
    {
        Turn = 0;
        Tilt = Quaternion.Identity;
        Lift = 0;
        Grip = 1;
        Hold = 1;
        Reaching = 0;
        Pointing = 0;
    }

    /// <summary>Moves toward another pose.</summary>
    /// <param name="target">The pose to move toward.</param>
    /// <param name="weight">How far, from 0 for not at all to 1 for all the way.</param>
    public void Blend(BodyPose target, float weight)
    {
        if (weight <= 0)
        {
            return;
        }

        if (weight >= 1)
        {
            Copy(target);
            return;
        }

        for (int bone = 0; bone < Rotations.Length; bone++)
        {
            Rotations[bone] = Rotations[bone].Mix(target.Rotations[bone], weight);
        }

        Hips = Hips.Lerp(target.Hips, weight);
        Turn = Mathf.LerpAngle(Turn, target.Turn, weight);
        Tilt = Tilt.Mix(target.Tilt, weight);
        Lift = Mathf.Lerp(Lift, target.Lift, weight);
        Grip = Mathf.Lerp(Grip, target.Grip, weight);
        Hold = Mathf.Lerp(Hold, target.Hold, weight);

        // A goal that is not in use has no say in where the other one is.
        Reach = Reaching <= 0 ? target.Reach : target.Reaching <= 0 ? Reach : Reach.Lerp(target.Reach, weight);
        Reaching = Mathf.Lerp(Reaching, target.Reaching, weight);
        Point = Pointing <= 0 ? target.Point : target.Pointing <= 0 ? Point : Point.Lerp(target.Point, weight);
        Facing = Pointing <= 0 ? target.Facing : target.Pointing <= 0 ? Facing : Facing.Lerp(target.Facing, weight);
        Pointing = Mathf.Lerp(Pointing, target.Pointing, weight);
    }

    /// <summary>Moves some bones toward another pose and leaves the rest as they are.</summary>
    /// <param name="target">The pose to move toward.</param>
    /// <param name="weight">How far, from 0 to 1.</param>
    /// <param name="bones">The bones to move.</param>
    public void Blend(BodyPose target, float weight, IReadOnlyList<BodyBone> bones)
    {
        if (weight <= 0)
        {
            return;
        }

        foreach (BodyBone bone in bones)
        {
            Rotations[(int)bone] = Rotations[(int)bone].Mix(target.Rotations[(int)bone], Math.Min(1, weight));
        }
    }

    /// <summary>Gets the rotation of a bone against the body.</summary>
    /// <param name="bone">The bone.</param>
    /// <returns>The rotation, with those of all bones it hangs from.</returns>
    public Quaternion Global(BodyBone bone)
    {
        Quaternion rotation = Rotations[(int)bone];

        for (int parent = BodyFrame.Parent((int)bone); parent >= 0; parent = BodyFrame.Parent(parent))
        {
            rotation = Rotations[parent] * rotation;
        }

        return rotation.Normalized();
    }

    /// <summary>Sets the rotation of a bone against the body. What hangs from it turns along.</summary>
    /// <param name="bone">The bone.</param>
    /// <param name="rotation">The rotation against the body.</param>
    /// <param name="weight">How far to go there, from 0 to 1.</param>
    public void SetGlobal(BodyBone bone, Quaternion rotation, float weight = 1)
    {
        if (weight <= 0)
        {
            return;
        }

        int parent = BodyFrame.Parent((int)bone);
        Quaternion local = parent < 0 ? rotation : (Global((BodyBone)parent).Inverse() * rotation).Normalized();
        Rotations[(int)bone] = weight >= 1 ? local : Rotations[(int)bone].Mix(local, weight);
    }

    /// <summary>Points a bone along a direction, with as little twist as possible against how it rests.</summary>
    /// <param name="frame">The rest pose.</param>
    /// <param name="bone">The bone.</param>
    /// <param name="child">The bone at its far end, which says where it points at rest.</param>
    /// <param name="direction">Where it should point, against the body: +X is left, +Y is up, +Z is ahead.</param>
    /// <param name="weight">How far to go there, from 0 to 1.</param>
    public void Aim(BodyFrame frame, BodyBone bone, BodyBone child, Vector3 direction, float weight = 1)
    {
        Vector3 rest = (frame.Places[(int)child] - frame.Places[(int)bone]).Normalized();
        SetGlobal(bone, new Quaternion(rest, direction.Normalized()) * frame.Global[(int)bone], weight);
    }

    /// <summary>Turns the hips around the upright axis and the chest back by a share of it, as when running sideways.</summary>
    /// <param name="angle">The turn of the hips in radians.</param>
    /// <param name="counter">How much of it the upper body undoes, from 0 to 1.</param>
    public void Twist(float angle, float counter)
    {
        Quaternion turn = new(Vector3.Up, angle);
        Quaternion chest = Global(BodyBone.Chest);
        Quaternion spine = Global(BodyBone.Spine);
        Quaternion back = new(Vector3.Up, -angle * counter * 0.5f);
        Rotations[(int)BodyBone.Hips] = turn * Rotations[(int)BodyBone.Hips];
        Hips = turn * Hips;
        SetGlobal(BodyBone.Spine, back * turn * spine);
        SetGlobal(BodyBone.Chest, back * back * turn * chest);
    }
}
