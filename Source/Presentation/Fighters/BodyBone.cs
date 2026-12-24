namespace Markwardt.CombatSim;

/// <summary>The bones of a body that animation drives, named as Godot's humanoid profile names them. Fingers are set by the grip.</summary>
internal enum BodyBone
{
    /// <summary>The pelvis, which carries the whole body.</summary>
    Hips,

    /// <summary>The lower back.</summary>
    Spine,

    /// <summary>The middle of the back.</summary>
    Chest,

    /// <summary>The upper back, which carries the shoulders.</summary>
    UpperChest,

    /// <summary>The neck.</summary>
    Neck,

    /// <summary>The head.</summary>
    Head,

    /// <summary>The left collarbone.</summary>
    LeftShoulder,

    /// <summary>The left upper arm.</summary>
    LeftUpperArm,

    /// <summary>The left forearm.</summary>
    LeftLowerArm,

    /// <summary>The left hand.</summary>
    LeftHand,

    /// <summary>The right collarbone.</summary>
    RightShoulder,

    /// <summary>The right upper arm.</summary>
    RightUpperArm,

    /// <summary>The right forearm.</summary>
    RightLowerArm,

    /// <summary>The right hand.</summary>
    RightHand,

    /// <summary>The left thigh.</summary>
    LeftUpperLeg,

    /// <summary>The left shin.</summary>
    LeftLowerLeg,

    /// <summary>The left foot.</summary>
    LeftFoot,

    /// <summary>The left toes.</summary>
    LeftToes,

    /// <summary>The right thigh.</summary>
    RightUpperLeg,

    /// <summary>The right shin.</summary>
    RightLowerLeg,

    /// <summary>The right foot.</summary>
    RightFoot,

    /// <summary>The right toes.</summary>
    RightToes
}
