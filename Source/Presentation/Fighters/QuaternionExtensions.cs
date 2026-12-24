namespace Markwardt.CombatSim;

/// <summary>What poses need of rotations beyond what the engine gives.</summary>
internal static class QuaternionExtensions
{
    extension(Quaternion rotation)
    {
        /// <summary>
        /// Moves toward another rotation along the short way. Unlike the engine's own it takes rotations that are not exactly of
        /// unit length, which sampled ones never are.
        /// </summary>
        /// <param name="target">The rotation to move toward.</param>
        /// <param name="weight">How far, from 0 to 1.</param>
        /// <returns>The rotation in between, of unit length.</returns>
        public Quaternion Mix(Quaternion target, float weight)
        {
            float sign = rotation.Dot(target) < 0 ? -1 : 1;
            Quaternion mixed = new(
                rotation.X + (((target.X * sign) - rotation.X) * weight),
                rotation.Y + (((target.Y * sign) - rotation.Y) * weight),
                rotation.Z + (((target.Z * sign) - rotation.Z) * weight),
                rotation.W + (((target.W * sign) - rotation.W) * weight));
            float length = mixed.Length();
            return length < 0.000001f ? Quaternion.Identity : mixed / length;
        }
    }
}
