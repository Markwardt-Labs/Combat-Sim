namespace Markwardt.CombatSim;

/// <summary>The key poses that placeholder animations move between.</summary>
internal sealed class PoseBook
{
    private readonly Dictionary<SwingStyle, (Pose Windup, Pose Strike)> swings;

    /// <summary>Writes down every pose.</summary>
    public PoseBook()
        => swings = new Dictionary<SwingStyle, (Pose Windup, Pose Strike)>
        {
            [SwingStyle.SlashLeft] = (
                Lunge(-4, -60) with { ArmRight = new(75, -70, 0), ElbowRight = 55, HandRight = new(-35, 0, 0), ArmLeft = new(55, -30, 0), ElbowLeft = 60 },
                Lunge(-14, 55) with { ArmRight = new(78, 45, 0), ElbowRight = 12, HandRight = new(-85, 0, 0), ArmLeft = new(-20, 0, -45), ElbowLeft = 45 }),
            [SwingStyle.SlashRight] = (
                Lunge(-4, 60) with { ArmRight = new(85, 65, 0), ElbowRight = 70, HandRight = new(-50, 0, 0), ArmLeft = new(50, 20, 0), ElbowLeft = 60 },
                Lunge(-12, -60) with { ArmRight = new(78, -65, 0), ElbowRight = 8, HandRight = new(-85, 0, 0), ArmLeft = new(30, 0, -50), ElbowLeft = 40 }),
            [SwingStyle.Overhead] = (
                Lunge(14, -15) with { ArmRight = new(170, 0, 10), ElbowRight = 60, HandRight = new(10, 0, 0), ArmLeft = new(150, 0, -5), ElbowLeft = 65 },
                Lunge(-38, 8) with { ArmRight = new(60, 5, 0), ElbowRight = 5, HandRight = new(-80, 0, 0), ArmLeft = new(55, -10, 0), ElbowLeft = 20 }),
            [SwingStyle.Uppercut] = (
                Lunge(-30, -40) with { Offset = new(0, -0.22f, 0), ArmRight = new(-25, 0, 25), ElbowRight = 25, HandRight = new(-60, 0, 0), ArmLeft = new(40, 0, -10), ElbowLeft = 70 },
                Lunge(16, 25) with { Offset = new(0, 0.05f, 0), ArmRight = new(165, 10, 0), ElbowRight = 10, HandRight = new(-70, 0, 0), ArmLeft = new(-20, 0, -30), ElbowLeft = 40 }),
            [SwingStyle.Thrust] = (
                Lunge(-6, -55) with { ArmRight = new(20, -20, 15), ElbowRight = 95, HandRight = new(-115, 0, 0), ArmLeft = new(80, -30, 0), ElbowLeft = 20 },
                Lunge(-20, 40) with { ArmRight = new(88, 0, 0), ElbowRight = 0, HandRight = new(-88, 0, 0), ArmLeft = new(-25, 0, -35), ElbowLeft = 40 }),
            [SwingStyle.Spin] = (
                Lunge(-8, -40) with { ArmRight = new(70, -80, 0), ElbowRight = 30, HandRight = new(-70, 0, 0), ArmLeft = new(60, 0, -30), ElbowLeft = 40 },
                Lunge(-12, 20) with { ArmRight = new(80, -60, 0), ElbowRight = 5, HandRight = new(-85, 0, 0), ArmLeft = new(70, 0, -70), ElbowLeft = 10 }),
            [SwingStyle.PunchRight] = (
                Lunge(-4, -40) with { ArmRight = new(25, 0, 20), ElbowRight = 125, ArmLeft = new(70, -10, 0), ElbowLeft = 90 },
                Lunge(-12, 45) with { ArmRight = new(90, 10, 0), ElbowRight = 0, ArmLeft = new(35, 0, -10), ElbowLeft = 125 }),
            [SwingStyle.PunchLeft] = (
                Lunge(-4, 40) with { ArmLeft = new(25, 0, -20), ElbowLeft = 125, ArmRight = new(70, 10, 0), ElbowRight = 90 },
                Lunge(-12, -45) with { ArmLeft = new(90, -10, 0), ElbowLeft = 0, ArmRight = new(35, 0, 10), ElbowRight = 125 }),
            [SwingStyle.Kick] = (
                Guard with { Torso = new(-8, -20, 0), LegRight = new(70, 0, 0), KneeRight = -110, LegLeft = new(-5, 0, 0), KneeLeft = -15 },
                Guard with { Torso = new(22, 25, 0), LegRight = new(98, 0, 0), KneeRight = -5, LegLeft = new(-12, 0, 0), KneeLeft = -10 }),
            [SwingStyle.FlyingKick] = (
                Guard with { Torso = new(-15, 0, 0), LegRight = new(60, 0, 0), KneeRight = -110, LegLeft = new(20, 0, 0), KneeLeft = -90 },
                Guard with { Hips = new(35, 0, 0), Torso = new(-10, 10, 0), LegRight = new(60, 0, 0), KneeRight = 0, LegLeft = new(20, 0, 0), KneeLeft = -110, ArmLeft = new(20, 0, -60) }),
            [SwingStyle.Cast] = (
                Lunge(6, -25) with { ArmRight = new(40, -20, 20), ElbowRight = 110, HandRight = new(-30, 0, 0), ArmLeft = new(40, 20, -20), ElbowLeft = 110 },
                Lunge(-14, 5) with { ArmRight = new(92, 0, 0), ElbowRight = 5, HandRight = new(-20, 0, 0), ArmLeft = new(92, 0, 0), ElbowLeft = 5 }),
            [SwingStyle.Raise] = (
                Lunge(-15, 0) with { Offset = new(0, -0.12f, 0), ArmRight = new(50, 0, 0), ElbowRight = 90, ArmLeft = new(50, 0, 0), ElbowLeft = 90 },
                Lunge(12, 0) with { Head = new(20, 0, 0), ArmRight = new(172, 0, 12), ElbowRight = 5, HandRight = new(-10, 0, 0), ArmLeft = new(150, 0, -35), ElbowLeft = 15 }),
            [SwingStyle.Shoot] = (
                Lunge(0, -70) with { Head = new(0, 65, 0), ArmLeft = new(88, -5, -70), ElbowLeft = 0, ArmRight = new(85, 60, 0), ElbowRight = 145, HandLeft = Vector3.Zero },
                Lunge(2, -72) with { Head = new(0, 65, 0), ArmLeft = new(88, -5, -70), ElbowLeft = 0, ArmRight = new(80, -10, 40), ElbowRight = 110 }),
            [SwingStyle.Bash] = (
                Lunge(-8, 35) with { ArmLeft = new(50, 10, -10), ElbowLeft = 110, ArmRight = new(10, 0, 25), ElbowRight = 50, HandRight = new(-20, 0, 0) },
                Lunge(-24, -35) with { ArmLeft = new(88, 5, 0), ElbowLeft = 45, ArmRight = new(-30, 0, 25), ElbowRight = 40, HandRight = new(-20, 0, 0) }),
            [SwingStyle.Grab] = (
                Lunge(-6, 0) with { ArmRight = new(60, 0, 45), ElbowRight = 40, ArmLeft = new(60, 0, -45), ElbowLeft = 40 },
                Lunge(-26, 0) with { ArmRight = new(92, 15, 0), ElbowRight = 15, ArmLeft = new(92, -15, 0), ElbowLeft = 15 }),
            [SwingStyle.Stance] = (
                Lunge(-10, -45) with { Offset = new(0, -0.18f, 0), Head = new(0, 40, 0), ArmRight = new(35, 40, 0), ElbowRight = 90, HandRight = new(-60, 0, 0), ArmLeft = new(35, -20, 0), ElbowLeft = 80 },
                Lunge(-10, -45) with { Offset = new(0, -0.2f, 0), Head = new(0, 40, 0), ArmRight = new(35, 45, 0), ElbowRight = 95, HandRight = new(-60, 0, 0), ArmLeft = new(35, -20, 0), ElbowLeft = 85 }),
            [SwingStyle.Plunge] = (
                Guard with { Torso = new(15, 0, 0), ArmRight = new(170, 0, 5), ElbowRight = 45, HandRight = new(0, 0, 0), ArmLeft = new(160, 0, -5), ElbowLeft = 45, LegRight = new(50, 0, 0), KneeRight = -90, LegLeft = new(10, 0, 0), KneeLeft = -80 },
                Lunge(-45, 0) with { Offset = new(0, -0.3f, 0), ArmRight = new(55, 0, 0), ElbowRight = 5, HandRight = new(-55, 0, 0), ArmLeft = new(50, 0, 0), ElbowLeft = 15 })
        };

    /// <summary>Standing ready with a one handed weapon.</summary>
    public Pose Guard { get; } = new()
    {
        Torso = new(-6, -18, 0),
        Head = new(3, 16, 0),
        ArmRight = new(35, 5, 12),
        ElbowRight = 65,
        HandRight = new(-35, 0, 0),
        ArmLeft = new(40, 10, -14),
        ElbowLeft = 80,
        LegRight = new(-12, 0, 5),
        KneeRight = -18,
        LegLeft = new(18, 0, -5),
        KneeLeft = -18,
        Offset = new(0, -0.04f, 0)
    };

    /// <summary>Standing ready with a weapon in both hands.</summary>
    public Pose TwoHanded => Guard with { ArmRight = new(42, 25, 5), ElbowRight = 55, HandRight = new(-30, 0, 0), ArmLeft = new(48, -38, 0), ElbowLeft = 50 };

    /// <summary>Standing ready with bare hands.</summary>
    public Pose Unarmed => Guard with { ArmRight = new(50, 10, 8), ElbowRight = 105, HandRight = Vector3.Zero, ArmLeft = new(68, -8, -6), ElbowLeft = 85 };

    /// <summary>Standing ready with a bow.</summary>
    public Pose Archer => Guard with { ArmLeft = new(40, 0, -18), ElbowLeft = 35, ArmRight = new(15, 0, 10), ElbowRight = 45 };

    /// <summary>Holding a weapon in the way.</summary>
    public Pose Block => Guard with { Offset = new(0, -0.1f, 0), Torso = new(-10, -10, 0), Head = new(0, 10, 0), ArmRight = new(82, 35, 0), ElbowRight = 60, HandRight = new(-20, 0, 65), ArmLeft = new(70, -15, 0), ElbowLeft = 75 };

    /// <summary>Holding a shield in the way.</summary>
    public Pose ShieldBlock => Guard with { Offset = new(0, -0.12f, 0), Torso = new(-12, -30, 0), Head = new(0, 28, 0), ArmLeft = new(78, 12, 0), ElbowLeft = 70, ArmRight = new(10, 0, 25), ElbowRight = 60, HandRight = new(-40, 0, 0) };

    /// <summary>Reeling from a hit.</summary>
    public Pose Stagger { get; } = new() { Torso = new(24, 20, 6), Head = new(22, 0, 0), ArmRight = new(-10, 0, 45), ElbowRight = 40, ArmLeft = new(15, 0, -50), ElbowLeft = 50, LegRight = new(-18, 0, 6), KneeRight = -30, LegLeft = new(26, 0, -6), KneeLeft = -14 };

    /// <summary>Knocked off balance by a parry, with everything open.</summary>
    public Pose Parried { get; } = new() { Torso = new(20, -45, 0), Head = new(5, 30, 0), ArmRight = new(120, -60, 40), ElbowRight = 25, HandRight = new(0, 0, 0), ArmLeft = new(0, 0, -60), ElbowLeft = 30, LegRight = new(-25, 0, 8), KneeRight = -15, LegLeft = new(20, 0, -6), KneeLeft = -30 };

    /// <summary>Bent over with a broken guard.</summary>
    public Pose Broken { get; } = new() { Offset = new(0, -0.18f, 0), Torso = new(-40, 0, 0), Head = new(-25, 0, 0), ArmRight = new(25, 0, 12), ElbowRight = 10, ArmLeft = new(25, 0, -12), ElbowLeft = 10, LegRight = new(5, 0, 8), KneeRight = -45, LegLeft = new(35, 0, -8), KneeLeft = -45 };

    /// <summary>Thrown through the air.</summary>
    public Pose Airborne { get; } = new() { Hips = new(65, 0, 0), Torso = new(12, 0, 0), Head = new(20, 0, 0), ArmRight = new(60, 0, 60), ElbowRight = 20, ArmLeft = new(60, 0, -60), ElbowLeft = 20, LegRight = new(35, 0, 10), KneeRight = -40, LegLeft = new(20, 0, -10), KneeLeft = -25 };

    /// <summary>Lying on the back.</summary>
    public Pose Lying { get; } = new() { Offset = new(0, -0.78f, 0), Hips = new(90, 0, 0), ArmRight = new(0, 0, 65), ElbowRight = 10, ArmLeft = new(0, 0, -55), ElbowLeft = 20, LegRight = new(5, 0, 12), KneeRight = -10, LegLeft = new(20, 0, -10), KneeLeft = -35 };

    /// <summary>Pushing up from the ground.</summary>
    public Pose Rising { get; } = new() { Offset = new(0, -0.45f, 0), Torso = new(-45, 0, 0), Head = new(20, 0, 0), ArmRight = new(60, 0, 15), ElbowRight = 10, ArmLeft = new(60, 0, -15), ElbowLeft = 10, LegRight = new(5, 0, 5), KneeRight = -100, LegLeft = new(80, 0, -5), KneeLeft = -100 };

    /// <summary>In the air on purpose.</summary>
    public Pose Jump { get; } = new() { Torso = new(-10, 0, 0), ArmRight = new(40, 0, 40), ElbowRight = 50, HandRight = new(-30, 0, 0), ArmLeft = new(40, 0, -40), ElbowLeft = 50, LegRight = new(45, 0, 0), KneeRight = -75, LegLeft = new(5, 0, 0), KneeLeft = -50 };

    /// <summary>Low and leaning through a dodge.</summary>
    public Pose Dodge { get; } = new() { Offset = new(0, -0.3f, 0), Torso = new(-35, 0, 0), Head = new(20, 0, 0), ArmRight = new(-30, 0, 25), ElbowRight = 50, HandRight = new(-40, 0, 0), ArmLeft = new(30, 0, -30), ElbowLeft = 70, LegRight = new(60, 0, 0), KneeRight = -70, LegLeft = new(-35, 0, 0), KneeLeft = -30 };

    /// <summary>Holding someone.</summary>
    public Pose Grabbing => Swing(SwingStyle.Grab).Strike;

    /// <summary>Held by someone.</summary>
    public Pose Grabbed { get; } = new() { Offset = new(0, 0.08f, 0), Torso = new(12, 0, 0), Head = new(15, 0, 0), ArmRight = new(95, 25, 0), ElbowRight = 80, ArmLeft = new(95, -25, 0), ElbowLeft = 80, LegRight = new(-10, 0, 5), KneeRight = -30, LegLeft = new(10, 0, -5), KneeLeft = -35 };

    /// <summary>Gets the two ends of a swing.</summary>
    /// <param name="style">The swing.</param>
    /// <returns>The pose before and the pose after it.</returns>
    public (Pose Windup, Pose Strike) Swing(SwingStyle style)
        => swings[style];

    private Pose Lunge(float lean, float turn)
        => Guard with
        {
            Offset = new(0, -0.12f, 0),
            Torso = new(lean, turn, 0),
            Head = new(-lean * 0.5f, -turn * 0.8f, 0),
            LegRight = new(turn > 0 ? -28 : 5, 0, 8),
            KneeRight = turn > 0 ? -18 : -40,
            LegLeft = new(turn > 0 ? 38 : 22, 0, -8),
            KneeLeft = turn > 0 ? -42 : -25
        };
}
