namespace Markwardt.CombatSim;

/// <summary>An animation of a body, sampled at a steady rate so that any moment of it can be read without the engine's player.</summary>
/// <param name="name">The name it was asked for by.</param>
/// <param name="length">How long it is in seconds.</param>
/// <param name="loops">Whether its end runs into its start.</param>
/// <param name="rate">How many samples it has per second.</param>
/// <param name="rotations">The rotation of every bone in every sample, sample after sample.</param>
/// <param name="hips">Where the hips are in every sample, in heights of the hips at rest.</param>
internal sealed class BodyClip(string name, float length, bool loops, float rate, Quaternion[] rotations, Vector3[] hips)
{
    /// <summary>The name it was asked for by.</summary>
    public string Name => name;

    /// <summary>How long it is in seconds.</summary>
    public float Length => length;

    /// <summary>Whether its end runs into its start.</summary>
    public bool Loops => loops;

    /// <summary>Reads the pose at a moment.</summary>
    /// <param name="time">The moment in seconds. It wraps around in a loop and stops at either end otherwise.</param>
    /// <param name="pose">The pose to write to. Only the bones and the hips are written.</param>
    public void Sample(float time, BodyPose pose)
    {
        int last = hips.Length - 1;
        float at = loops ? Mathf.PosMod(time, length) * rate : Math.Clamp(time, 0, length) * rate;
        int first = Math.Min((int)at, last);
        int second = first >= last ? (loops ? 0 : last) : first + 1;
        float share = Math.Clamp(at - first, 0, 1);
        int a = first * BodyFrame.Count;
        int b = second * BodyFrame.Count;

        for (int bone = 0; bone < BodyFrame.Count; bone++)
        {
            pose.Rotations[bone] = rotations[a + bone].Mix(rotations[b + bone], share);
        }

        pose.Hips = hips[first].Lerp(hips[second], share);
    }
}
