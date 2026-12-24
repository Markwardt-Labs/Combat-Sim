namespace Markwardt.CombatSim;

/// <summary>Chooses how each kind of strike is played. The moments of the hits were measured from the animations.</summary>
internal sealed class SwingBook
{
    private readonly SwingClip slashLeft = new() { Clip = "UAL2/Sword_Regular_A", Impact = 0.24f, Recover = "UAL2/Sword_Regular_A_Rec" };
    private readonly SwingClip slashRight = new() { Clip = "UAL2/Sword_Regular_B", Impact = 0.27f, Recover = "UAL2/Sword_Regular_B_Rec" };
    private readonly SwingClip overhead = new() { Clip = "UAL1/Sword_Attack", Impact = 0.42f, Snap = 0.14f };
    private readonly SwingClip chop = new() { Clip = "UAL2/TreeChopping", Start = -0.4f, Impact = 0.2f, End = 0.42f, Snap = 0.16f };
    private readonly SwingClip rising = new() { Clip = "UAL1/Sword_Attack", Start = 0.66f, Impact = 0.42f, End = 0.22f, Snap = 0.14f };
    private readonly SwingClip spin = new() { Clip = "UAL2/Sword_Regular_C", Impact = 0.7f, Snap = 0.3f };
    private readonly SwingClip thrust = new() { Clip = "UAL1/Punch_Cross", Impact = 0.3f, Overlay = SwingOverlay.Thrust };
    private readonly SwingClip bash = new() { Clip = "UAL2/Shield_OneShot", Impact = 0.17f, Snap = 0.1f };
    private readonly SwingClip cross = new() { Clip = "UAL1/Punch_Cross", Impact = 0.3f };
    private readonly SwingClip jab = new() { Clip = "UAL1/Punch_Jab", Impact = 0.28f };
    private readonly SwingClip hook = new() { Clip = "UAL2/Melee_Hook", Impact = 0.28f, Recover = "UAL2/Melee_Hook_Rec" };
    private readonly SwingClip kick = new() { Clip = "UAL1/Punch_Cross", Impact = 0.12f, End = 0.16f, Overlay = SwingOverlay.Kick, KeepsHold = false };
    private readonly SwingClip flyingKick = new() { Clip = "UAL1/Jump", Impact = 0.3f, End = 0.6f, Overlay = SwingOverlay.FlyingKick, KeepsHold = false };
    private readonly SwingClip cast = new() { Clip = "UAL1/Spell_Simple_Shoot", Impact = 0.08f, Snap = 0.08f, Lead = "UAL1/Spell_Simple_Enter", Recover = "UAL1/Spell_Simple_Exit", Grip = 0.15f, KeepsHold = false };
    private readonly SwingClip raise = new() { Clip = "UAL1/Spell_Simple_Idle", Impact = 0.3f, End = 0.9f, Overlay = SwingOverlay.Raise, Grip = 0.2f, KeepsHold = false };
    private readonly SwingClip grab = new() { Clip = "UAL2/Shield_OneShot", Impact = 0.17f, Snap = 0.1f, Grip = 0.1f, KeepsHold = false };
    private readonly SwingClip stance = new() { Clip = "UAL2/Sword_Block", Impact = 0.3f, End = 0.5f };
    private readonly SwingClip plunge = new() { Clip = "UAL2/Sword_Regular_C", Start = 0.42f, Impact = 0.72f, End = 1.15f, Snap = 0.3f, Overlay = SwingOverlay.Plunge };

    /// <summary>Chooses how a strike is played.</summary>
    /// <param name="style">The kind of strike the move asks for.</param>
    /// <param name="weapon">The weapon in hand.</param>
    /// <param name="beat">Which strike of the move it is, from 0.</param>
    /// <param name="beats">How many strikes the move has.</param>
    /// <returns>The part of an animation to play.</returns>
    public SwingClip Find(SwingStyle style, WeaponKind weapon, int beat, int beats)
    {
        bool isEven = beat % 2 == 0;
        bool isBare = weapon == WeaponKind.Fists;
        return style switch
        {
            SwingStyle.SlashLeft => isEven ? slashLeft : slashRight,
            SwingStyle.SlashRight => isEven ? slashRight : slashLeft,
            SwingStyle.Overhead => weapon == WeaponKind.Greataxe ? chop : overhead,
            SwingStyle.Uppercut => isBare ? hook : rising,
            SwingStyle.Thrust => thrust,
            SwingStyle.Spin => beats > 1 || isBare ? (isEven ? slashRight : slashLeft) : spin,
            SwingStyle.PunchRight => isEven ? cross : jab,
            SwingStyle.PunchLeft => isEven ? jab : cross,
            SwingStyle.Kick => kick,
            SwingStyle.FlyingKick => flyingKick,
            SwingStyle.Cast or SwingStyle.Shoot => cast,
            SwingStyle.Raise => raise,
            SwingStyle.Bash => weapon == WeaponKind.SwordAndShield ? bash : hook,
            SwingStyle.Grab => grab,
            SwingStyle.Stance => stance,
            SwingStyle.Plunge => plunge,
            _ => slashLeft
        };
    }
}
