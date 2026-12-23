namespace Markwardt.CombatSim;

/// <summary>
/// Everything about a fighter that the network carries. Times are absolute ticks rather than countdowns, so that a field only
/// changes, and only costs bandwidth, when something happens.
/// </summary>
internal sealed class FighterState
{
    /// <summary>The number of integers a fighter takes.</summary>
    public static readonly int FieldCount;

    /// <summary>The number of leading integers everyone is told; the rest only reach the owner.</summary>
    public static readonly int PublicFieldCount;

    static FighterState()
    {
        FieldStream stream = new(new int[64], false);
        new FighterState().Pass(stream);
        FieldCount = stream.Count;
        PublicFieldCount = stream.PublicCount ?? stream.Count;
    }

    /// <summary>The position of the feet.</summary>
    public Vector3 Position { get; set; }

    /// <summary>The velocity.</summary>
    public Vector3 Velocity { get; set; }

    /// <summary>Where the body faces.</summary>
    public float Yaw { get; set; }

    /// <summary>Where the player aims.</summary>
    public float AimYaw { get; set; }

    /// <summary>How far up the player aims.</summary>
    public float AimPitch { get; set; }

    /// <summary>What the fighter is doing.</summary>
    public FighterAction Action { get; set; }

    /// <summary>When the action began.</summary>
    public int ActionTick { get; set; }

    /// <summary>When a stagger, a guard stun or death ends.</summary>
    public int ActionEnd { get; set; }

    /// <summary>The move performed last.</summary>
    public int MoveId { get; set; }

    /// <summary>The direction dodges and lunges travel in.</summary>
    public float MotionYaw { get; set; }

    /// <summary>Whether the feet are on something.</summary>
    public bool Grounded { get; set; } = true;

    /// <summary>Whether the fighter is sprinting.</summary>
    public bool Sprinting { get; set; }

    /// <summary>Whether this block began as a parry.</summary>
    public bool ParryArmed { get; set; }

    /// <summary>How long the current heavy was charged.</summary>
    public int Charge { get; set; }

    /// <summary>The remaining health.</summary>
    public float Health { get; set; }

    /// <summary>The weapon in hand, 0 or 1.</summary>
    public int Slot { get; set; }

    /// <summary>Nothing connects before this tick.</summary>
    public int SafeUntil { get; set; }

    /// <summary>A riposte is ready before this tick.</summary>
    public int RiposteUntil { get; set; }

    /// <summary>When rage ends.</summary>
    public int RageUntil { get; set; }

    /// <summary>When haste ends.</summary>
    public int HasteUntil { get; set; }

    /// <summary>When aegis ends.</summary>
    public int AegisUntil { get; set; }

    /// <summary>When regeneration ends.</summary>
    public int RegenerationUntil { get; set; }

    /// <summary>When burning ends.</summary>
    public int BurnUntil { get; set; }

    /// <summary>When the chill ends.</summary>
    public int ChillUntil { get; set; }

    /// <summary>Who is held, or who holds this fighter.</summary>
    public int Partner { get; set; }

    /// <summary>The class.</summary>
    public ClassKind Class { get; set; }

    /// <summary>The first weapon.</summary>
    public WeaponKind Primary { get; set; }

    /// <summary>The second weapon.</summary>
    public WeaponKind Secondary { get; set; }

    /// <summary>Enemies killed.</summary>
    public int Kills { get; set; }

    /// <summary>Times died.</summary>
    public int Deaths { get; set; }

    /// <summary>The round trip of the player in milliseconds.</summary>
    public int Ping { get; set; }

    /// <summary>The remaining stamina.</summary>
    public float Stamina { get; set; }

    /// <summary>The remaining mana.</summary>
    public float Mana { get; set; }

    /// <summary>The fury gathered, up to 100.</summary>
    public float Fury { get; set; }

    /// <summary>The buttons held in the last tick.</summary>
    public InputButtons Held { get; set; }

    /// <summary>A press waiting for its chance.</summary>
    public InputButtons Buffered { get; set; }

    /// <summary>When the waiting press was made.</summary>
    public int BufferedTick { get; set; }

    /// <summary>The last move keeps its follow ups before this tick.</summary>
    public int ComboUntil { get; set; }

    /// <summary>Stamina does not recover before this tick.</summary>
    public int StaminaPause { get; set; }

    /// <summary>A new block does not parry before this tick.</summary>
    public int ParryReady { get; set; }

    /// <summary>How many actions were taken since leaving the ground.</summary>
    public int AirActions { get; set; }

    /// <summary>Whether a wall was run since leaving the ground or the last wall jump.</summary>
    public bool WallSpent { get; set; }

    /// <summary>When the first skill is ready.</summary>
    public int Skill1Ready { get; set; }

    /// <summary>When the second skill is ready.</summary>
    public int Skill2Ready { get; set; }

    /// <summary>When the third skill is ready.</summary>
    public int Skill3Ready { get; set; }

    /// <summary>When the special of the first weapon is ready.</summary>
    public int Special1Ready { get; set; }

    /// <summary>When the special of the second weapon is ready.</summary>
    public int Special2Ready { get; set; }

    /// <summary>The buttons newly pressed in the last step. Not part of the network state.</summary>
    public InputButtons Pressed { get; set; }

    /// <summary>The speed of running into something in the last step. Not part of the network state.</summary>
    public float Impact { get; set; }

    /// <summary>Counts started moves, so the host can tell two uses of the same move apart. Not part of the network state.</summary>
    public int MoveSerial { get; set; }

    /// <summary>The weapon in hand.</summary>
    public WeaponKind Weapon => Slot == 0 ? Primary : Secondary;

    /// <summary>Whether the fighter is alive.</summary>
    public bool IsAlive => Action != FighterAction.Dead;

    /// <summary>Whether the fighter is unable to act because of an enemy.</summary>
    public bool IsReeling => Action is FighterAction.Stagger or FighterAction.Parried or FighterAction.GuardBroken or FighterAction.Launched or FighterAction.Knockdown or FighterAction.Grabbed;

    /// <summary>Reads a fighter from its integers.</summary>
    /// <param name="values">The integers.</param>
    /// <returns>The fighter.</returns>
    public static FighterState Read(int[] values)
    {
        FighterState state = new();
        state.Pass(new FieldStream(values, true));
        return state;
    }

    /// <summary>Writes the fighter as integers.</summary>
    /// <returns>The integers.</returns>
    public int[] Write()
    {
        int[] values = new int[FieldCount];
        Pass(new FieldStream(values, false));
        return values;
    }

    /// <summary>Rounds every value to the grid the network uses, so that a client continues from exactly what the host has.</summary>
    /// <param name="scratch">A buffer of <see cref="FieldCount"/> integers.</param>
    public void Snap(int[] scratch)
        => Pass(new FieldStream(scratch, false));

    /// <summary>Copies the fighter.</summary>
    /// <returns>The copy.</returns>
    public FighterState Clone()
        => (FighterState)MemberwiseClone();

    // The order puts what changes most first, which keeps the bit mask of changed fields short on the wire.
    private void Pass(FieldStream stream)
    {
        Position = stream.Vector(Position, 1024);
        Velocity = stream.Vector(Velocity, 256);
        Yaw = stream.Angle(Yaw);
        AimYaw = stream.Angle(AimYaw);
        AimPitch = stream.Angle(AimPitch);
        ActionTick = stream.Whole(ActionTick);
        Action = (FighterAction)stream.Whole((int)Action);
        MoveId = stream.Whole(MoveId);
        MotionYaw = stream.Angle(MotionYaw);
        ActionEnd = stream.Whole(ActionEnd);
        Health = stream.Fraction(Health, 64);
        Grounded = stream.Truth(Grounded);
        Sprinting = stream.Truth(Sprinting);
        ParryArmed = stream.Truth(ParryArmed);
        Charge = stream.Whole(Charge);
        Slot = stream.Whole(Slot);
        SafeUntil = stream.Whole(SafeUntil);
        RiposteUntil = stream.Whole(RiposteUntil);
        Ping = stream.Whole(Ping);
        RageUntil = stream.Whole(RageUntil);
        HasteUntil = stream.Whole(HasteUntil);
        AegisUntil = stream.Whole(AegisUntil);
        RegenerationUntil = stream.Whole(RegenerationUntil);
        BurnUntil = stream.Whole(BurnUntil);
        ChillUntil = stream.Whole(ChillUntil);
        Partner = stream.Whole(Partner);
        Class = (ClassKind)stream.Whole((int)Class);
        Primary = (WeaponKind)stream.Whole((int)Primary);
        Secondary = (WeaponKind)stream.Whole((int)Secondary);
        Kills = stream.Whole(Kills);
        Deaths = stream.Whole(Deaths);
        stream.MarkPrivate();
        Stamina = stream.Fraction(Stamina, 64);
        Mana = stream.Fraction(Mana, 64);
        Fury = stream.Fraction(Fury, 64);
        Held = (InputButtons)stream.Whole((int)Held);
        Buffered = (InputButtons)stream.Whole((int)Buffered);
        BufferedTick = stream.Whole(BufferedTick);
        ComboUntil = stream.Whole(ComboUntil);
        StaminaPause = stream.Whole(StaminaPause);
        ParryReady = stream.Whole(ParryReady);
        AirActions = stream.Whole(AirActions);
        WallSpent = stream.Truth(WallSpent);
        Skill1Ready = stream.Whole(Skill1Ready);
        Skill2Ready = stream.Whole(Skill2Ready);
        Skill3Ready = stream.Whole(Skill3Ready);
        Special1Ready = stream.Whole(Special1Ready);
        Special2Ready = stream.Whole(Special2Ready);
    }
}
