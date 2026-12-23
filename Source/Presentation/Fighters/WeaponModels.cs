namespace Markwardt.CombatSim;

/// <summary>Builds placeholder weapons. A weapon points along negative Z of the hand that holds it.</summary>
/// <param name="kit">The shapes.</param>
internal sealed class WeaponModels(ModelKit kit)
{
    private readonly Color steel = new(0.82f, 0.85f, 0.9f);
    private readonly Color wood = new(0.42f, 0.28f, 0.16f);
    private readonly Color gold = new(0.85f, 0.68f, 0.25f);

    /// <summary>Builds a weapon into the hands of a fighter.</summary>
    /// <param name="weapon">The weapon.</param>
    /// <param name="right">The right hand.</param>
    /// <param name="left">The left hand.</param>
    /// <returns>How far the weapon reaches from the right hand, for its trail.</returns>
    public float Build(WeaponKind weapon, Node3D right, Node3D left)
    {
        Material blade = kit.Material(steel, 0, 0.8f);
        Material shaft = kit.Material(wood);
        Material trim = kit.Material(gold, 0, 0.6f);
        Vector3 along = new(90, 0, 0);

        switch (weapon)
        {
            case WeaponKind.Longsword:
                kit.Box(right, new Vector3(0.02f, 0.08f, 1.1f), new Vector3(0, 0, -0.75f), blade);
                kit.Box(right, new Vector3(0.05f, 0.32f, 0.05f), new Vector3(0, 0, -0.18f), trim);
                kit.Cylinder(right, 0.022f, 0.022f, 0.34f, new Vector3(0, 0, 0), shaft, along);
                kit.Ball(right, 0.04f, new Vector3(0, 0, 0.19f), trim);
                return 1.3f;

            case WeaponKind.SwordAndShield:
                kit.Box(right, new Vector3(0.02f, 0.075f, 0.8f), new Vector3(0, 0, -0.55f), blade);
                kit.Box(right, new Vector3(0.05f, 0.24f, 0.05f), new Vector3(0, 0, -0.13f), trim);
                kit.Cylinder(right, 0.02f, 0.02f, 0.2f, Vector3.Zero, shaft, along);
                kit.Cylinder(left, 0.42f, 0.42f, 0.05f, new Vector3(-0.09f, 0.08f, 0), kit.Material(new Color(0.25f, 0.35f, 0.65f)), new Vector3(0, 0, 90), 20);
                kit.Cylinder(left, 0.45f, 0.45f, 0.03f, new Vector3(-0.075f, 0.08f, 0), blade, new Vector3(0, 0, 90), 20);
                kit.Ball(left, 0.1f, new Vector3(-0.12f, 0.08f, 0), trim, new Vector3(0.6f, 1, 1));
                return 1;

            case WeaponKind.Greataxe:
                kit.Cylinder(right, 0.028f, 0.028f, 1.5f, new Vector3(0, 0, -0.45f), shaft, along);
                kit.Box(right, new Vector3(0.035f, 0.42f, 0.3f), new Vector3(0, -0.2f, -1.02f), blade);
                kit.Box(right, new Vector3(0.025f, 0.12f, 0.46f), new Vector3(0, -0.42f, -1.02f), blade);
                kit.Box(right, new Vector3(0.03f, 0.2f, 0.12f), new Vector3(0, 0.12f, -1.02f), blade);
                return 1.25f;

            case WeaponKind.Longbow:
                kit.Cylinder(left, 0.02f, 0.012f, 0.75f, new Vector3(0, 0.02f, -0.42f), shaft, new Vector3(-105, 0, 0));
                kit.Cylinder(left, 0.02f, 0.012f, 0.75f, new Vector3(0, 0.02f, 0.42f), shaft, new Vector3(105, 0, 0));
                kit.Box(left, new Vector3(0.006f, 0.006f, 1.45f), new Vector3(0, 0.14f, 0), kit.Material(new Color(0.95f, 0.95f, 0.9f)));
                kit.Box(left, new Vector3(0.04f, 0.06f, 0.16f), Vector3.Zero, trim);
                return 0.3f;

            case WeaponKind.ArcaneStaff:
                kit.Cylinder(right, 0.026f, 0.034f, 1.75f, new Vector3(0, 0, -0.35f), shaft, along);
                kit.Ball(right, 0.11f, new Vector3(0, 0, -1.32f), kit.Material(new Color(0.6f, 0.45f, 1), 2.5f));
                kit.Ring(right, 0.13f, 0.17f, new Vector3(0, 0, -1.32f), trim, new Vector3(0, 0, 90));
                return 1.4f;

            case WeaponKind.Katana:
                kit.Box(right, new Vector3(0.015f, 0.05f, 0.5f), new Vector3(0, 0, -0.4f), blade);
                kit.Box(right, new Vector3(0.015f, 0.05f, 0.48f), new Vector3(0, 0.035f, -0.87f), blade, new Vector3(8, 0, 0));
                kit.Cylinder(right, 0.065f, 0.065f, 0.02f, new Vector3(0, 0, -0.14f), trim, along);
                kit.Cylinder(right, 0.022f, 0.022f, 0.3f, new Vector3(0, 0, 0.02f), kit.Material(new Color(0.12f, 0.1f, 0.18f)), along);
                return 1.12f;

            case WeaponKind.Naginata:
                kit.Cylinder(right, 0.024f, 0.024f, 1.9f, new Vector3(0, 0, -0.35f), kit.Material(new Color(0.45f, 0.1f, 0.1f)), along);
                kit.Box(right, new Vector3(0.018f, 0.075f, 0.5f), new Vector3(0, 0.03f, -1.52f), blade, new Vector3(8, 0, 0));
                kit.Cylinder(right, 0.045f, 0.045f, 0.05f, new Vector3(0, 0, -1.27f), trim, along);
                return 1.75f;

            case WeaponKind.Fists:
                foreach (Node3D hand in (Node3D[])[right, left])
                {
                    kit.Box(hand, new Vector3(0.12f, 0.14f, 0.13f), new Vector3(0, -0.03f, 0), kit.Material(new Color(0.75f, 0.12f, 0.1f)));
                    kit.Box(hand, new Vector3(0.13f, 0.03f, 0.14f), new Vector3(0, 0.03f, 0), trim);
                }

                return 0.25f;

            case WeaponKind.BoStaff:
                kit.Cylinder(right, 0.026f, 0.026f, 2.1f, new Vector3(0, 0, -0.3f), shaft, along);
                kit.Cylinder(right, 0.032f, 0.032f, 0.18f, new Vector3(0, 0, -1.27f), trim, along);
                kit.Cylinder(right, 0.032f, 0.032f, 0.18f, new Vector3(0, 0, 0.67f), trim, along);
                return 1.35f;

            default:
                BuildFan(right);
                BuildFan(left);
                return 0.6f;
        }
    }

    private void BuildFan(Node3D hand)
    {
        Material silk = kit.Material(new Color(0.85f, 0.2f, 0.3f));
        Material rib = kit.Material(gold, 0, 0.6f);

        for (int index = -3; index <= 3; index++)
        {
            Node3D slat = new() { RotationDegrees = new Vector3(index * 16, 0, 0) };
            hand.AddChild(slat);
            kit.Box(slat, new Vector3(0.012f, 0.11f, 0.42f), new Vector3(0, 0, -0.28f), silk);
            kit.Box(slat, new Vector3(0.02f, 0.012f, 0.52f), new Vector3(0, 0, -0.28f), rib);
        }
    }
}
