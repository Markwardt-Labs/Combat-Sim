namespace Markwardt.CombatSim;

/// <summary>
/// The body of a fighter: the model of its class on a skeleton that takes a <see cref="BodyPose"/>, with its weapon in hand. The
/// skeleton faces +Z as the humanoid profile has it, so the model is turned around to face where the fighter does.
/// </summary>
internal sealed partial class FighterRig : Node3D
{
    /// <summary>Builds the body of a class.</summary>
    /// <param name="assets">The assets.</param>
    /// <param name="rack">How weapons are carried.</param>
    /// <param name="look">The class.</param>
    public FighterRig(IAssetLibrary assets, WeaponRack rack, ClassDefinition look)
    {
        this.assets = assets;
        this.rack = rack;
        held = rack.Find(WeaponKind.Fists);
        overlay.Shader = assets.Shader("BodyTint");
        string own = $"Characters/{look.Kind}.glb";
        model = assets.Scene(assets.Has(own) ? own : "Characters/Knight.glb");
        AddChild(model);
        skeleton = model.FindChildren("*", nameof(Skeleton3D), true, false).OfType<Skeleton3D>().First();
        Frame = new BodyFrame(skeleton);

        foreach (GeometryInstance3D skin in model.FindChildren("*", nameof(GeometryInstance3D), true, false).OfType<GeometryInstance3D>())
        {
            // A pose can carry the body far from where it rests, which is all the engine knows when it decides what is in view.
            skin.ExtraCullMargin = 1.5f;
            skin.Layers |= RenderLayers.Fighters;
            skins.Add(skin);
        }

        skeleton.AddChild(holderRight);
        skeleton.AddChild(holderLeft);
        skeleton.AddChild(holderHips);
        gripRight = Grip(BodyBone.RightHand, BodyBone.RightLowerArm);
        gripLeft = Grip(BodyBone.LeftHand, BodyBone.LeftLowerArm);
        grip = gripRight;
        strap = Against(BodyBone.LeftHand, new Basis(Vector3.Left, Vector3.Back, Vector3.Up), Frame.Places[(int)BodyBone.LeftHand] + new Vector3(-0.02f, 0.045f, 0));
        Vector3 down = new Vector3(0.12f, -0.38f, -0.92f).Normalized();
        Vector3 flat = Vector3.Right.Cross(down).Normalized();
        hip = Against(BodyBone.Hips, new Basis(down.Cross(flat), -flat, down), Frame.Places[(int)BodyBone.Hips] + new Vector3(0.17f, 0.06f, 0.03f));
        armLength = Frame.Length(BodyBone.LeftUpperArm, BodyBone.LeftLowerArm) + Frame.Length(BodyBone.LeftLowerArm, BodyBone.LeftHand);
        FindFingers("Right", fingersRight, 1);
        FindFingers("Left", fingersLeft, -1);
    }

    private readonly IAssetLibrary assets;
    private readonly WeaponRack rack;
    private readonly ArmSolver solver = new();
    private readonly Node3D model;
    private readonly Skeleton3D skeleton;
    private readonly List<GeometryInstance3D> skins = [];
    private readonly List<(int Bone, Quaternion Base, Vector3 Axis, float Open, float Closed)> fingersRight = [];
    private readonly List<(int Bone, Quaternion Base, Vector3 Axis, float Open, float Closed)> fingersLeft = [];
    private readonly BoneAttachment3D holderRight = new() { BoneName = nameof(BodyBone.RightHand) };
    private readonly BoneAttachment3D holderLeft = new() { BoneName = nameof(BodyBone.LeftHand) };
    private readonly BoneAttachment3D holderHips = new() { BoneName = nameof(BodyBone.Hips) };
    private readonly ShaderMaterial overlay = new();

    private readonly Vector3 middle = new(0, 0.95f, 0);
    private readonly float standard = 0.92f;
    private readonly Transform3D gripRight;
    private readonly Transform3D gripLeft;
    private readonly Transform3D strap;
    private readonly Transform3D hip;
    private readonly float armLength;
    private Transform3D grip;
    private HeldWeapon held;
    private WeaponKind? weapon;
    private float closedRight = -1;
    private float closedLeft = -1;
    private Color tint = Colors.Transparent;
    private float tintCore = -1;
    private float tintEdge = -1;
    private bool isTinted;

    /// <summary>How the skeleton rests.</summary>
    public BodyFrame Frame { get; }

    /// <summary>The end of the weapon in world space.</summary>
    public Vector3 Tip => Hand() * new Vector3(0, 0, -held.Reach);

    /// <summary>The start of the weapon's edge in world space.</summary>
    public Vector3 Edge => Hand() * new Vector3(0, 0, -held.Reach * held.Edge);

    /// <summary>Lays a glow over the whole body, or none at all when the color is transparent.</summary>
    /// <param name="color">The color, with how strong it is at the outline as its alpha.</param>
    /// <param name="core">How much of that reaches the middle of the body, from 0 to 1.</param>
    /// <param name="edge">How closely the glow keeps to the outline: about 2 for a broad one, 4 and more for a thin line.</param>
    public void Tint(Color color, float core, float edge)
    {
        if (tint != color)
        {
            tint = color;
            overlay.SetShaderParameter("tint", color);
        }

        if (tintCore != core)
        {
            tintCore = core;
            overlay.SetShaderParameter("core", core);
        }

        if (tintEdge != edge)
        {
            tintEdge = edge;
            overlay.SetShaderParameter("edge", edge);
        }

        if (isTinted != color.A > 0.004f)
        {
            isTinted = !isTinted;
            Cover();
        }
    }

    /// <summary>Puts a weapon into the hands.</summary>
    /// <param name="next">The weapon.</param>
    public void Hold(WeaponKind next)
    {
        if (weapon == next)
        {
            return;
        }

        weapon = next;
        held = rack.Find(next);
        grip = gripRight * new Transform3D(Basis.FromEuler(held.Turn * (MathF.PI / 180)), Vector3.Zero) * new Transform3D(Basis.Identity, new Vector3(0, 0, held.Slide));
        closedRight = -1;
        closedLeft = -1;

        foreach (Node old in holderRight.GetChildren().Concat(holderLeft.GetChildren()).Concat(holderHips.GetChildren()))
        {
            old.QueueFree();
        }

        Carry(held.Main, holderRight, grip, true);
        Carry(held.Off, holderLeft, held.HasShield ? strap : gripLeft, false);
        Carry(held.Worn, holderHips, hip, false);
        Cover();
    }

    /// <summary>Takes a pose.</summary>
    /// <param name="pose">The pose.</param>
    public void Take(BodyPose pose)
    {
        Quaternion turn = (pose.Tilt * new Quaternion(Vector3.Up, MathF.PI + pose.Turn)).Normalized();
        model.Transform = new Transform3D(new Basis(turn), middle + new Vector3(0, pose.Lift, 0) - (pose.Tilt * middle));

        for (int bone = 0; bone < BodyFrame.Count; bone++)
        {
            if (Frame.Indices[bone] >= 0)
            {
                skeleton.SetBonePoseRotation(Frame.Indices[bone], pose.Rotations[bone]);
            }
        }

        skeleton.SetBonePosePosition(Frame.Indices[(int)BodyBone.Hips], pose.Hips * Frame.Scale);
        bool isShared = held.Second is not null && pose.Hold > 0.5f;
        Close(fingersRight, held.Main is null ? pose.Grip : 1, ref closedRight);
        Close(fingersLeft, held.Off is not null || isShared ? 1 : pose.Grip, ref closedLeft);
        Guide(pose);

        if (held.Second is float second && pose.Hold > 0.01f)
        {
            Join(second, pose.Hold);
        }
    }

    // Where the weapon sits in a hand that rests: it points ahead out of the thumb's side with its edge along the arm.
    private Transform3D Grip(BodyBone hand, BodyBone arm)
    {
        Vector3 along = (Frame.Places[(int)hand] - Frame.Places[(int)arm]).Normalized();
        Vector3 up = -along;
        Vector3 back = Vector3.Forward;
        return Against(hand, new Basis(up.Cross(back), up, back), Frame.Places[(int)hand] + (along * 0.085f) + new Vector3(0, -0.03f, 0));
    }

    // Expresses a place of the resting skeleton against one of its bones.
    private Transform3D Against(BodyBone bone, Basis basis, Vector3 place)
    {
        Transform3D rest = new(new Basis(Frame.Global[(int)bone]), Frame.Places[(int)bone]);
        return rest.AffineInverse() * new Transform3D(basis, place);
    }

    private Transform3D Hand()
        => skeleton.GlobalTransform * skeleton.GetBoneGlobalPose(Frame.Indices[(int)BodyBone.RightHand]) * grip;

    private void Carry(string? name, Node3D holder, Transform3D place, bool isNeeded)
    {
        if (name is null)
        {
            return;
        }

        MeshInstance3D carried = assets.HasModel(name)
            ? assets.Model(name)
            : new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.03f, 0.06f, held.Reach), Material = assets.Material("Steel") },
                Visible = isNeeded
            };
        Node3D spot = new() { Transform = place };
        carried.Layers |= RenderLayers.Fighters;
        holder.AddChild(spot);
        spot.AddChild(carried);

        if (!assets.HasModel(name))
        {
            carried.Position = new Vector3(0, 0, -held.Reach * 0.4f);
        }
    }

    private void Cover()
    {
        foreach (GeometryInstance3D covered in skins.Concat(skeleton.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<GeometryInstance3D>()))
        {
            covered.MaterialOverlay = isTinted ? overlay : null;
        }
    }

    // Fingers curl around the axis that runs through the hand from front to back when it rests palm down.
    private void FindFingers(string side, List<(int Bone, Quaternion Base, Vector3 Axis, float Open, float Closed)> fingers, float sign)
    {
        (string Name, float Open, float Closed)[] joints = [("Proximal", 14, 72), ("Intermediate", 18, 88), ("Distal", 10, 48)];

        foreach (string finger in new[] { "Index", "Middle", "Ring", "Little" })
        {
            foreach ((string name, float open, float closed) in joints)
            {
                Add($"{side}{finger}{name}", Vector3.Back * sign, open, closed);
            }
        }

        Add($"{side}ThumbMetacarpal", new Vector3(sign * 0.3f, -sign, 0.2f).Normalized(), 4, 26);
        Add($"{side}ThumbProximal", new Vector3(0, -sign, 0.4f).Normalized(), 6, 34);
        Add($"{side}ThumbDistal", new Vector3(0, -sign, 0.4f).Normalized(), 6, 42);

        void Add(string name, Vector3 axis, float open, float closed)
        {
            int bone = skeleton.FindBone(name);

            if (bone >= 0)
            {
                Quaternion rest = skeleton.GetBoneRest(bone).Basis.GetRotationQuaternion();
                Vector3 local = skeleton.GetBoneGlobalRest(bone).Basis.GetRotationQuaternion().Inverse() * axis;
                fingers.Add((bone, rest, local.Normalized(), Mathf.DegToRad(open), Mathf.DegToRad(closed)));
            }
        }
    }

    private void Close(List<(int Bone, Quaternion Base, Vector3 Axis, float Open, float Closed)> fingers, float amount, ref float shown)
    {
        if (MathF.Abs(amount - shown) < 0.01f)
        {
            return;
        }

        shown = amount;

        foreach ((int bone, Quaternion rest, Vector3 axis, float open, float closed) in fingers)
        {
            skeleton.SetBonePoseRotation(bone, rest * new Quaternion(axis, Mathf.Lerp(open, closed, amount)));
        }
    }

    // Puts the right hand where a pose wants it and points the weapon, for what no animation has: a thrust, a stab downward.
    private void Guide(BodyPose pose)
    {
        int hand = Frame.Indices[(int)BodyBone.RightHand];

        if (pose.Reaching > 0.01f)
        {
            Vector3 target = pose.Reach * (Frame.Scale / standard);
            solver.Reach(skeleton, Frame.Indices[(int)BodyBone.RightUpperArm], Frame.Indices[(int)BodyBone.RightLowerArm], hand, target, pose.Reaching);
        }

        if (pose.Pointing > 0.01f && pose.Point.LengthSquared() > 0.001f)
        {
            Vector3 back = -pose.Point.Normalized();
            Vector3 edge = pose.Facing - (back * pose.Facing.Dot(back));
            Vector3 up = edge.LengthSquared() < 0.0001f ? back.Cross(Vector3.Right).Normalized() : -edge.Normalized();
            Basis wanted = new(up.Cross(back), up, back);
            solver.Turn(skeleton, hand, (wanted * grip.Basis.Inverse()).GetRotationQuaternion(), pose.Pointing);
        }
    }

    // Brings the left hand to the weapon. Twice, since turning the hand moves the palm.
    private void Join(float second, float weight)
    {
        int upper = Frame.Indices[(int)BodyBone.LeftUpperArm];
        int lower = Frame.Indices[(int)BodyBone.LeftLowerArm];
        int hand = Frame.Indices[(int)BodyBone.LeftHand];
        Transform3D carried = skeleton.GetBoneGlobalPose(Frame.Indices[(int)BodyBone.RightHand]) * grip;
        Vector3 spot = carried * new Vector3(0, 0, second);
        Vector3 axis = carried.Basis.Z.Normalized();
        float distance = skeleton.GetBoneGlobalPose(upper).Origin.DistanceTo(spot);
        float share = weight * (1 - Mathf.SmoothStep(armLength * 0.97f, armLength * 1.3f, distance));

        for (int pass = 0; pass < 2 && share > 0.01f; pass++)
        {
            Transform3D palm = skeleton.GetBoneGlobalPose(hand);
            solver.Reach(skeleton, upper, lower, hand, spot - (palm.Basis * gripLeft.Origin), share);
            palm = skeleton.GetBoneGlobalPose(hand);
            Vector3 current = (palm.Basis * gripLeft.Basis.Z).Normalized();
            Quaternion aligned = (new Quaternion(current, current.Dot(axis) >= -0.3f ? axis : -axis) * palm.Basis.GetRotationQuaternion()).Normalized();
            solver.Turn(skeleton, hand, aligned, share);
        }
    }
}
