namespace Markwardt.CombatSim;

/// <summary>
/// How a skeleton stands at rest, which is what a pose has to be measured against. Every skeleton is imported onto Godot's humanoid
/// profile, so that all of them rest in the same T-pose with the same axes and one clip fits any body. The body faces +Z here.
/// </summary>
internal sealed class BodyFrame
{
    /// <summary>The number of driven bones.</summary>
    public static readonly int Count = Enum.GetValues<BodyBone>().Length;

    private static readonly int[] parentTable =
    [
        -1, (int)BodyBone.Hips, (int)BodyBone.Spine, (int)BodyBone.Chest, (int)BodyBone.UpperChest, (int)BodyBone.Neck,
        (int)BodyBone.UpperChest, (int)BodyBone.LeftShoulder, (int)BodyBone.LeftUpperArm, (int)BodyBone.LeftLowerArm,
        (int)BodyBone.UpperChest, (int)BodyBone.RightShoulder, (int)BodyBone.RightUpperArm, (int)BodyBone.RightLowerArm,
        (int)BodyBone.Hips, (int)BodyBone.LeftUpperLeg, (int)BodyBone.LeftLowerLeg, (int)BodyBone.LeftFoot,
        (int)BodyBone.Hips, (int)BodyBone.RightUpperLeg, (int)BodyBone.RightLowerLeg, (int)BodyBone.RightFoot
    ];

    /// <summary>Gets the bone another one hangs from.</summary>
    /// <param name="bone">The bone.</param>
    /// <returns>The parent among the driven bones, or -1 for the hips.</returns>
    public static int Parent(int bone)
        => parentTable[bone];

    /// <summary>Reads the rest pose of a skeleton.</summary>
    /// <param name="skeleton">The skeleton, already imported onto the humanoid profile.</param>
    public BodyFrame(Skeleton3D skeleton)
    {
        Scale = skeleton.MotionScale;
        string[] names = Enum.GetNames<BodyBone>();

        for (int bone = 0; bone < Count; bone++)
        {
            int index = skeleton.FindBone(names[bone]);
            Indices[bone] = index;

            if (index < 0)
            {
                Local[bone] = Quaternion.Identity;
                Global[bone] = Parent(bone) < 0 ? Quaternion.Identity : Global[Parent(bone)];
                Places[bone] = Parent(bone) < 0 ? Vector3.Zero : Places[Parent(bone)];
                continue;
            }

            Transform3D rest = skeleton.GetBoneGlobalRest(index);
            Local[bone] = skeleton.GetBoneRest(index).Basis.GetRotationQuaternion();
            Global[bone] = rest.Basis.GetRotationQuaternion();
            Places[bone] = rest.Origin;
        }
    }

    /// <summary>Which bone of the skeleton each driven bone is, or -1 for one the skeleton lacks.</summary>
    public int[] Indices { get; } = new int[Count];

    /// <summary>The rest rotation of each bone against its parent.</summary>
    public Quaternion[] Local { get; } = new Quaternion[Count];

    /// <summary>The rest rotation of each bone against the skeleton.</summary>
    public Quaternion[] Global { get; } = new Quaternion[Count];

    /// <summary>Where each bone starts at rest, against the skeleton.</summary>
    public Vector3[] Places { get; } = new Vector3[Count];

    /// <summary>The height of the hips at rest, which the hips track of every clip is measured in.</summary>
    public float Scale { get; }

    /// <summary>Gets the length of a bone at rest.</summary>
    /// <param name="bone">The bone.</param>
    /// <param name="child">The bone that hangs from it.</param>
    /// <returns>The distance between their joints.</returns>
    public float Length(BodyBone bone, BodyBone child)
        => Places[(int)bone].DistanceTo(Places[(int)child]);
}
