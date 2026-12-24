namespace Markwardt.CombatSim;

/// <summary>Bends a limb of two bones so that its end reaches a point, which no stored animation can do for a point known only now.</summary>
internal sealed class ArmSolver
{
    /// <summary>Bends a limb toward a point. The side it bends to stays the one it bends to already.</summary>
    /// <param name="skeleton">The skeleton, with the pose to start from.</param>
    /// <param name="upper">The bone at the body.</param>
    /// <param name="lower">The bone that hangs from it.</param>
    /// <param name="end">The bone at the end, which is to be at the point.</param>
    /// <param name="target">The point, against the skeleton.</param>
    /// <param name="weight">How far to go there, from 0 to 1.</param>
    public void Reach(Skeleton3D skeleton, int upper, int lower, int end, Vector3 target, float weight)
    {
        if (weight <= 0 || upper < 0 || lower < 0 || end < 0)
        {
            return;
        }

        Transform3D first = skeleton.GetBoneGlobalPose(upper);
        Transform3D second = skeleton.GetBoneGlobalPose(lower);
        Vector3 start = first.Origin;
        Vector3 joint = second.Origin;
        Vector3 tip = skeleton.GetBoneGlobalPose(end).Origin;
        float near = start.DistanceTo(joint);
        float far = joint.DistanceTo(tip);
        Vector3 toward = target - start;
        float distance = Math.Clamp(toward.Length(), MathF.Abs(near - far) + 0.01f, near + far - 0.004f);

        if (toward.LengthSquared() < 0.0001f || near < 0.001f || far < 0.001f)
        {
            return;
        }

        Vector3 direction = toward.Normalized();
        Vector3 bend = joint - start - (direction * (joint - start).Dot(direction));
        bend = bend.LengthSquared() < 0.000001f ? direction.Cross(Vector3.Right).Normalized() : bend.Normalized();
        float along = ((near * near) - (far * far) + (distance * distance)) / (2 * distance);
        float aside = MathF.Sqrt(MathF.Max(0, (near * near) - (along * along)));
        Vector3 bent = start + (direction * along) + (bend * aside);
        Vector3 reached = start + (direction * distance);

        Quaternion turnFirst = new((joint - start).Normalized(), (bent - start).Normalized());
        Quaternion turnSecond = new((turnFirst.Normalized() * (tip - joint).Normalized()).Normalized(), (reached - bent).Normalized());
        Quaternion globalFirst = (turnFirst * first.Basis.GetRotationQuaternion()).Normalized();
        Quaternion globalSecond = (turnSecond * turnFirst * second.Basis.GetRotationQuaternion()).Normalized();
        int parent = skeleton.GetBoneParent(upper);
        Quaternion above = parent < 0 ? Quaternion.Identity : skeleton.GetBoneGlobalPose(parent).Basis.GetRotationQuaternion();

        skeleton.SetBonePoseRotation(upper, skeleton.GetBonePoseRotation(upper).Mix((above.Inverse() * globalFirst).Normalized(), Math.Min(1, weight)));
        skeleton.SetBonePoseRotation(lower, skeleton.GetBonePoseRotation(lower).Mix((globalFirst.Inverse() * globalSecond).Normalized(), Math.Min(1, weight)));
    }

    /// <summary>Turns a bone so that it has a rotation against the skeleton.</summary>
    /// <param name="skeleton">The skeleton.</param>
    /// <param name="bone">The bone.</param>
    /// <param name="rotation">The rotation against the skeleton.</param>
    /// <param name="weight">How far to go there, from 0 to 1.</param>
    public void Turn(Skeleton3D skeleton, int bone, Quaternion rotation, float weight)
    {
        if (weight <= 0 || bone < 0)
        {
            return;
        }

        int parent = skeleton.GetBoneParent(bone);
        Quaternion above = parent < 0 ? Quaternion.Identity : skeleton.GetBoneGlobalPose(parent).Basis.GetRotationQuaternion();
        skeleton.SetBonePoseRotation(bone, skeleton.GetBonePoseRotation(bone).Mix((above.Inverse() * rotation).Normalized(), Math.Min(1, weight)));
    }
}
