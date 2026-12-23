namespace Markwardt.CombatSim;

/// <summary>The placeholder body of a fighter: joints that take a <see cref="Pose"/>, dressed for a class.</summary>
internal sealed partial class FighterRig : Node3D
{
    private readonly ModelKit kit;
    private readonly WeaponModels weapons;
    private readonly ClassDefinition look;
    private readonly float hipHeight = 0.92f;
    private readonly Node3D hips;
    private readonly Node3D torso;
    private readonly Node3D head;
    private readonly Node3D armRight;
    private readonly Node3D elbowRight;
    private readonly Node3D handRight;
    private readonly Node3D armLeft;
    private readonly Node3D elbowLeft;
    private readonly Node3D handLeft;
    private readonly Node3D legRight;
    private readonly Node3D kneeRight;
    private readonly Node3D legLeft;
    private readonly Node3D kneeLeft;
    private readonly StandardMaterial3D overlay = new()
    {
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        AlbedoColor = Colors.Transparent
    };

    private WeaponKind? weapon;
    private float reach;

    /// <summary>Builds the body of a class.</summary>
    /// <param name="kit">The shapes.</param>
    /// <param name="look">The class.</param>
    public FighterRig(ModelKit kit, ClassDefinition look)
    {
        this.kit = kit;
        this.look = look;
        weapons = new WeaponModels(kit);
        hips = Joint(this, new Vector3(0, hipHeight, 0));
        torso = Joint(hips, new Vector3(0, 0.08f, 0));
        head = Joint(torso, new Vector3(0, 0.54f, 0));
        armRight = Joint(torso, new Vector3(0.25f, 0.44f, 0));
        elbowRight = Joint(armRight, new Vector3(0, -0.29f, 0));
        handRight = Joint(elbowRight, new Vector3(0, -0.29f, 0));
        armLeft = Joint(torso, new Vector3(-0.25f, 0.44f, 0));
        elbowLeft = Joint(armLeft, new Vector3(0, -0.29f, 0));
        handLeft = Joint(elbowLeft, new Vector3(0, -0.29f, 0));
        legRight = Joint(hips, new Vector3(0.11f, 0, 0));
        kneeRight = Joint(legRight, new Vector3(0, -0.44f, 0));
        legLeft = Joint(hips, new Vector3(-0.11f, 0, 0));
        kneeLeft = Joint(legLeft, new Vector3(0, -0.44f, 0));
        Dress();
        Cover(this);
    }

    /// <summary>The end of the weapon in world space.</summary>
    public Vector3 Tip => handRight.ToGlobal(new Vector3(0, 0, -reach));

    /// <summary>The start of the weapon's edge in world space.</summary>
    public Vector3 Edge => handRight.ToGlobal(new Vector3(0, 0, -reach * 0.35f));

    /// <summary>Tints the whole body, or not at all when transparent.</summary>
    public Color Tint
    {
        get => overlay.AlbedoColor;
        set => overlay.AlbedoColor = value;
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

        foreach (Node held in handRight.GetChildren().Concat(handLeft.GetChildren()).Where(held => held.IsInGroup("weapon")))
        {
            held.QueueFree();
        }

        Node3D right = new();
        Node3D left = new();
        right.AddToGroup("weapon");
        left.AddToGroup("weapon");
        handRight.AddChild(right);
        handLeft.AddChild(left);
        reach = weapons.Build(next, right, left);
        Cover(right);
        Cover(left);
    }

    /// <summary>Takes a pose.</summary>
    /// <param name="pose">The pose.</param>
    public void Take(Pose pose)
    {
        hips.Position = new Vector3(0, hipHeight, 0) + pose.Offset;
        hips.RotationDegrees = pose.Hips;
        torso.RotationDegrees = pose.Torso;
        head.RotationDegrees = pose.Head;
        armRight.RotationDegrees = pose.ArmRight;
        elbowRight.RotationDegrees = new Vector3(pose.ElbowRight, 0, 0);
        handRight.RotationDegrees = pose.HandRight;
        armLeft.RotationDegrees = pose.ArmLeft;
        elbowLeft.RotationDegrees = new Vector3(pose.ElbowLeft, 0, 0);
        handLeft.RotationDegrees = pose.HandLeft;
        legRight.RotationDegrees = pose.LegRight;
        kneeRight.RotationDegrees = new Vector3(pose.KneeRight, 0, 0);
        legLeft.RotationDegrees = pose.LegLeft;
        kneeLeft.RotationDegrees = new Vector3(pose.KneeLeft, 0, 0);
    }

    private Node3D Joint(Node3D parent, Vector3 place)
    {
        Node3D joint = new() { Position = place };
        parent.AddChild(joint);
        return joint;
    }

    private void Cover(Node node)
    {
        if (node is MeshInstance3D mesh)
        {
            mesh.MaterialOverlay = overlay;
        }

        foreach (Node child in node.GetChildren())
        {
            Cover(child);
        }
    }

    private void Dress()
    {
        bool robed = look.Kind is ClassKind.Mage or ClassKind.Sorcerer;
        bool bare = look.Kind is ClassKind.Barbarian or ClassKind.MartialArtist;
        Material skin = kit.Material(new Color(0.87f, 0.68f, 0.53f));
        Material main = kit.Material(look.Color, 0, look.Kind == ClassKind.Knight ? 0.6f : 0);
        Material accent = kit.Material(look.Accent);
        Material dark = kit.Material(look.Color.Darkened(0.45f));

        kit.Capsule(torso, 0.2f, 0.62f, new Vector3(0, 0.24f, 0), look.Kind == ClassKind.Barbarian ? skin : main).Scale = new Vector3(1.12f, 1, 0.8f);
        kit.Cylinder(hips, 0.2f, 0.19f, 0.16f, new Vector3(0, 0.02f, 0), accent);
        kit.Ball(head, 0.135f, new Vector3(0, 0.12f, 0), skin, new Vector3(0.92f, 1.1f, 1));
        kit.Box(head, new Vector3(0.03f, 0.05f, 0.05f), new Vector3(0, 0.1f, -0.14f), skin);

        foreach (Node3D limb in (Node3D[])[armRight, armLeft])
        {
            kit.Capsule(limb, 0.07f, 0.36f, new Vector3(0, -0.14f, 0), bare ? skin : main);
        }

        foreach (Node3D limb in (Node3D[])[elbowRight, elbowLeft])
        {
            kit.Capsule(limb, 0.055f, 0.33f, new Vector3(0, -0.13f, 0), look.Kind is ClassKind.Knight or ClassKind.Samurai ? dark : skin);
        }

        foreach (Node3D limb in (Node3D[])[handRight, handLeft])
        {
            kit.Ball(limb, 0.06f, Vector3.Zero, skin);
        }

        foreach (Node3D limb in (Node3D[])[legRight, legLeft])
        {
            kit.Capsule(limb, 0.09f, 0.52f, new Vector3(0, -0.2f, 0), look.Kind == ClassKind.Knight ? main : dark);
        }

        foreach (Node3D limb in (Node3D[])[kneeRight, kneeLeft])
        {
            kit.Capsule(limb, 0.065f, 0.46f, new Vector3(0, -0.2f, 0), bare ? skin : dark);
            kit.Box(limb, new Vector3(0.11f, 0.08f, 0.24f), new Vector3(0, -0.43f, -0.04f), dark);
        }

        if (robed)
        {
            kit.Cylinder(hips, 0.36f, 0.2f, 0.62f, new Vector3(0, -0.26f, 0), main);
            kit.Cylinder(hips, 0.37f, 0.35f, 0.06f, new Vector3(0, -0.56f, 0), accent);
        }

        DressForClass(accent, main);
    }

    private void DressForClass(Material accent, Material main)
    {
        Material steel = kit.Material(new Color(0.75f, 0.78f, 0.84f), 0, 0.8f);
        Material gold = kit.Material(new Color(0.9f, 0.72f, 0.25f), 0, 0.7f);
        Material dark = kit.Material(new Color(0.13f, 0.12f, 0.14f));

        switch (look.Kind)
        {
            case ClassKind.Knight:
                kit.Cylinder(head, 0.16f, 0.14f, 0.3f, new Vector3(0, 0.13f, 0), steel);
                kit.Box(head, new Vector3(0.2f, 0.025f, 0.05f), new Vector3(0, 0.15f, -0.14f), dark);
                kit.Box(head, new Vector3(0.04f, 0.16f, 0.3f), new Vector3(0, 0.34f, 0.03f), accent);
                kit.Ball(armRight, 0.13f, new Vector3(0.02f, 0, 0), steel);
                kit.Ball(armLeft, 0.13f, new Vector3(-0.02f, 0, 0), steel);
                kit.Box(torso, new Vector3(0.26f, 0.5f, 0.02f), new Vector3(0, 0.15f, -0.17f), accent);
                break;

            case ClassKind.Barbarian:
                kit.Cylinder(head, 0.15f, 0.08f, 0.14f, new Vector3(0, 0.22f, 0), steel);
                kit.Cylinder(head, 0.04f, 0.005f, 0.24f, new Vector3(0.18f, 0.28f, 0), kit.Material(new Color(0.93f, 0.9f, 0.8f)), new Vector3(0, 0, -45));
                kit.Cylinder(head, 0.04f, 0.005f, 0.24f, new Vector3(-0.18f, 0.28f, 0), kit.Material(new Color(0.93f, 0.9f, 0.8f)), new Vector3(0, 0, 45));
                kit.Ball(head, 0.1f, new Vector3(0, 0.02f, -0.08f), kit.Material(new Color(0.6f, 0.3f, 0.12f)), new Vector3(1, 1.2f, 0.7f));
                kit.Ball(torso, 0.27f, new Vector3(0, 0.46f, 0.03f), main, new Vector3(1.15f, 0.42f, 0.8f));
                kit.Box(torso, new Vector3(0.06f, 0.62f, 0.02f), new Vector3(0, 0.22f, -0.17f), accent, new Vector3(0, 0, 35));
                break;

            case ClassKind.Mage:
                kit.Cylinder(head, 0.29f, 0.27f, 0.025f, new Vector3(0, 0.2f, 0), main);
                kit.Cylinder(head, 0.16f, 0.01f, 0.45f, new Vector3(0, 0.42f, 0.02f), main, new Vector3(10, 0, 0));
                kit.Cylinder(head, 0.165f, 0.15f, 0.05f, new Vector3(0, 0.23f, 0), accent);
                kit.Ball(head, 0.09f, new Vector3(0, -0.02f, -0.09f), kit.Material(new Color(0.85f, 0.85f, 0.88f)), new Vector3(0.9f, 1.6f, 0.6f));
                break;

            case ClassKind.Samurai:
                kit.Ball(head, 0.17f, new Vector3(0, 0.17f, 0.01f), dark, new Vector3(1, 0.85f, 1));
                kit.Cylinder(head, 0.24f, 0.16f, 0.12f, new Vector3(0, 0.1f, 0.05f), main);
                kit.Cylinder(head, 0.02f, 0.005f, 0.26f, new Vector3(0.09f, 0.34f, -0.13f), gold, new Vector3(0, 0, -30));
                kit.Cylinder(head, 0.02f, 0.005f, 0.26f, new Vector3(-0.09f, 0.34f, -0.13f), gold, new Vector3(0, 0, 30));
                kit.Box(armRight, new Vector3(0.05f, 0.26f, 0.24f), new Vector3(0.09f, -0.08f, 0), main, new Vector3(0, 0, 8));
                kit.Box(armLeft, new Vector3(0.05f, 0.26f, 0.24f), new Vector3(-0.09f, -0.08f, 0), main, new Vector3(0, 0, -8));
                kit.Cylinder(hips, 0.28f, 0.21f, 0.24f, new Vector3(0, -0.09f, 0), main, default, 8);
                break;

            case ClassKind.MartialArtist:
                kit.Cylinder(head, 0.14f, 0.14f, 0.045f, new Vector3(0, 0.18f, 0), accent);
                kit.Box(head, new Vector3(0.03f, 0.2f, 0.02f), new Vector3(0.04f, 0.1f, 0.16f), accent, new Vector3(20, 0, 10));
                kit.Ring(torso, 0.15f, 0.2f, new Vector3(0, 0.48f, 0), kit.Material(new Color(0.35f, 0.18f, 0.1f)));
                kit.Box(hips, new Vector3(0.1f, 0.38f, 0.02f), new Vector3(0, -0.15f, -0.2f), accent);
                break;

            case ClassKind.Sorcerer:
                kit.Cylinder(head, 0.12f, 0.07f, 0.34f, new Vector3(0, 0.36f, 0.03f), dark, new Vector3(8, 0, 0));
                kit.Cylinder(head, 0.15f, 0.14f, 0.06f, new Vector3(0, 0.2f, 0), dark);
                kit.Cylinder(elbowRight, 0.17f, 0.07f, 0.26f, new Vector3(0, -0.15f, 0), main);
                kit.Cylinder(elbowLeft, 0.17f, 0.07f, 0.26f, new Vector3(0, -0.15f, 0), main);
                kit.Box(torso, new Vector3(0.1f, 0.6f, 0.02f), new Vector3(0, 0.18f, -0.17f), accent);
                break;
        }
    }
}
