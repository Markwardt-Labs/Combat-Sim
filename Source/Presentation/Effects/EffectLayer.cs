namespace Markwardt.CombatSim;

/// <summary>Shows what the fight does to the air and the ground around it: the spray of a hit, the sparks of a block, the ring of a parry, the water a fall throws up. Each kind of happening has one picture here, painted with the brushes of the palette, and none of it changes the fight.</summary>
/// <param name="kit">What the views share.</param>
internal sealed partial class EffectLayer(ModelKit kit) : Node3D
{
    private readonly Vector3 chest = new(0, 1.1f, 0);
    private readonly Vector3 low = new(0, 0.06f, 0);
    private readonly Color impact = new(1, 0.93f, 0.8f);
    private readonly Color edge = new(0.92f, 0.96f, 1);
    private readonly Color hurt = new(1, 0.42f, 0.36f);
    private readonly Color steel = new(1, 0.82f, 0.5f);
    private readonly Color clash = new(0.78f, 0.9f, 1);
    private readonly Color riposte = new(1, 0.85f, 0.42f);
    private readonly Color broken = new(1, 0.48f, 0.2f);
    private readonly Color evaded = new(0.6f, 0.9f, 1);
    private readonly Color freed = new(0.8f, 1, 0.72f);
    private readonly Color slain = new(1, 0.32f, 0.24f);
    private readonly Color arrival = new(0.7f, 0.85f, 1);
    private readonly Color mist = new(0.6f, 0.66f, 0.7f);
    private readonly Color puddle = new(0.7f, 0.78f, 0.84f);
    private readonly Color stone = new(0.16f, 0.15f, 0.14f);
    private readonly Color ash = new(0.1f, 0.09f, 0.1f);
    private EffectPalette? palette;
    private SpellEffects? spells;

    /// <summary>Where shaders and the noise come from.</summary>
    [Inject]
    public IAssetLibrary? Assets { get; init; }

    /// <summary>What magic does when it lands.</summary>
    public SpellEffects Spells => spells ??= new SpellEffects(Palette, kit.Effects(Assets));

    private EffectPalette Palette => palette ??= Build();

    /// <inheritdoc />
    public override void _Ready()
        => palette ??= Build();

    /// <summary>Shows a blow that landed on a body: a flash, a spray of blood along the blow and the mark of the cut, or a ring for a blunt blow. A heavy one shakes the ground as well.</summary>
    /// <param name="blow">The blow.</param>
    /// <param name="isHurt">Whether it is the player who was struck.</param>
    public void Hit(Blow blow, bool isHurt)
    {
        EffectPalette paint = Palette;
        float weight = blow.Weight;

        // Blood leaves along the cut and a little back toward whoever struck, since what flew on past the body would be hidden by it, and less steeply than the cut, since a stroke downward would drive it straight into the ground.
        Vector3 spray = (((blow.Direction with { Y = blow.Direction.Y * 0.3f }) * 0.8f) - (blow.Away * 0.2f) + new Vector3(0, 0.35f, 0)).Normalized();
        paint.Flash(blow.Place, 0.35f + (0.45f * weight), 0.14f, impact, 3.5f + (2 * weight), blow.IsCut ? 0.6f : 0.15f, 0.6f);
        paint.Light(blow.Place - (blow.Away * 0.3f), impact, 0.8f + (2 * weight), 3 + (3 * weight), 0.16f);

        if (blow.IsCut)
        {
            paint.Slash(blow.Place, blow.Direction, 1.3f + (1.3f * weight), 0.24f, isHurt ? hurt : edge, 5);
            paint.Blood(blow.Place, spray, 0.28f, 0.75f + (0.5f * weight), blow.Ground, 0.5f + (0.5f * weight));
        }
        else
        {
            paint.Ring(blow.Place, Vector3.Zero, 0.45f + (0.5f * weight), 0.24f, isHurt ? hurt : impact, 3, 0.08f, 0);
            paint.Blood(blow.Place, (new Vector3(0, 0.8f, 0) - (blow.Away * 0.5f)).Normalized(), 0.45f, 0.6f + (0.4f * weight), blow.Ground, 0.25f + (0.25f * weight));
        }

        if (weight >= 0.5f)
        {
            paint.Ring(blow.Place, Vector3.Zero, 0.9f + (0.7f * weight), 0.3f, impact, 2, 0.045f, 0);
            paint.Wave(blow.Feet + low, 1.4f + weight, 0.45f, puddle, 1.2f, 0.07f);
            paint.Mist(blow.Feet + low, 0.6f + (0.5f * weight), mist, 0.2f, blow.Ground, 0.6f);

            if (blow.IsCut)
            {
                paint.Sparks(blow.Place, spray, 0.5f, 0.7f, steel, blow.Ground, 0.3f);
            }
        }
    }

    /// <summary>Shows a blow that a guard stopped: sparks that fly back from the steel, fall and bounce, in a short white flash.</summary>
    /// <param name="blow">The clash.</param>
    public void Block(Blow blow)
    {
        EffectPalette paint = Palette;
        paint.Flash(blow.Place, 0.45f, 0.11f, clash, 6, 1, 0.8f);
        paint.Sparks(blow.Place, new Vector3(0, 0.5f, 0) - blow.Away, 0.45f, 0.8f + (0.5f * blow.Weight), steel, blow.Ground, 0.5f + (0.4f * blow.Weight));
        paint.Light(blow.Place, clash, 2.2f, 4.5f, 0.12f);
    }

    /// <summary>Shows a blow that was turned aside at the last moment: a hard white flash with rays, a ring that widens from the clash and sparks in every direction.</summary>
    /// <param name="blow">The clash.</param>
    /// <param name="isCounter">Whether a stance answered the blow, which shows in gold.</param>
    public void Parry(Blow blow, bool isCounter)
    {
        EffectPalette paint = Palette;
        Color tone = isCounter ? riposte : clash;
        paint.Flash(blow.Place, 1.1f, 0.2f, tone, 8, 1, 0.9f);
        paint.Ring(blow.Place, Vector3.Zero, 1.5f, 0.34f, tone, 4, 0.04f, 0.03f);
        paint.Ring(blow.Place, Vector3.Zero, 0.8f, 0.2f, Colors.White, 3, 0.06f, 0);
        paint.Sparks(blow.Place, Vector3.Up, 1, 1.25f, steel, blow.Ground);
        paint.Sparks(blow.Place, new Vector3(0, 0.4f, 0) - blow.Away, 0.3f, 1.5f, steel, blow.Ground, 0.6f);
        paint.Wave(blow.Feet + low, 2.2f, 0.5f, tone, 2.2f, 0.06f);
        paint.Light(blow.Place, tone, 5, 8, 0.22f);
    }

    /// <summary>Shows a guard that gave way: it breaks in an orange flash, with splinters of light and a ring.</summary>
    /// <param name="blow">The clash.</param>
    public void GuardBreak(Blow blow)
    {
        EffectPalette paint = Palette;
        paint.Flash(blow.Place, 0.9f, 0.18f, broken, 7, 0.5f, 0.6f);
        paint.Ring(blow.Place, Vector3.Zero, 1.3f, 0.3f, broken, 3.5f, 0.07f, 0.05f);
        paint.Shards(blow.Place, new Vector3(0, 0.3f, 0) + blow.Away, 0.8f, 1, broken, blow.Ground);
        paint.Sparks(blow.Place, Vector3.Up, 1, 1, steel, blow.Ground, 0.6f);
        paint.Wave(blow.Feet + low, 2, 0.5f, broken, 2);
        paint.Light(blow.Place, broken, 4, 7, 0.22f);
    }

    /// <summary>Shows a blow that was slipped at the last moment: a cool breath of light where the fighter was.</summary>
    /// <param name="feet">Where the fighter stands.</param>
    public void Evade(Vector3 feet)
    {
        EffectPalette paint = Palette;
        paint.Flash(feet + chest, 0.7f, 0.22f, evaded, 0.8f, 0, 0.1f);
        paint.Ring(feet + chest, Vector3.Zero, 1.2f, 0.3f, evaded, 2, 0.035f, 0);
        paint.Wave(feet + low, 1.8f, 0.45f, evaded, 2, 0.05f);
        paint.Motes(feet + new Vector3(0, 0.6f, 0), 0.8f, evaded, 0.6f);
    }

    /// <summary>Shows a grab that took hold: a dull thump between the two.</summary>
    /// <param name="place">Where the hands closed.</param>
    /// <param name="ground">The height of the ground.</param>
    public void Grab(Vector3 place, float ground)
    {
        EffectPalette paint = Palette;
        paint.Ring(place, Vector3.Zero, 0.5f, 0.2f, impact, 2.2f, 0.09f, 0.06f);
        paint.Mist(place, 0.35f, mist, 0.16f, ground, 0.3f);
    }

    /// <summary>Shows a grab that was broken: the two are thrown apart in a pale green flash.</summary>
    /// <param name="place">Where the hold broke.</param>
    /// <param name="ground">The height of the ground.</param>
    public void GrabBreak(Vector3 place, float ground)
    {
        EffectPalette paint = Palette;
        paint.Flash(place, 0.6f, 0.14f, freed, 4, 0.6f);
        paint.Ring(place, Vector3.Zero, 0.9f, 0.26f, freed, 3, 0.055f, 0.04f);
        paint.Sparks(place, Vector3.Up, 1, 0.8f, freed, ground, 0.4f);
    }

    /// <summary>Shows a body that struck the ground or a wall: a ring over the wet stone, water, mist and chips of stone.</summary>
    /// <param name="feet">Where it struck.</param>
    /// <param name="weight">How hard, from 0 to 1.</param>
    public void Slam(Vector3 feet, float weight)
    {
        EffectPalette paint = Palette;
        float ground = feet.Y;
        paint.Flash(feet + new Vector3(0, 0.25f, 0), 0.25f + (0.5f * weight), 0.12f, impact, 2, 0.2f);
        paint.Wave(feet + low, 1.6f + (1.4f * weight), 0.5f, puddle, 1.4f, 0.07f);
        paint.Mist(feet + low, 0.8f + (0.7f * weight), mist, 0.26f, ground);
        paint.Spray(feet + low, Vector3.Up, 0.45f, 0.8f + (0.5f * weight), ground);
        paint.Chips(feet + low, Vector3.Up, 0.4f, 0.6f + (0.5f * weight), stone, ground, 0.6f * weight);
        paint.Light(feet + new Vector3(0, 0.4f, 0), impact, 1.5f, 4, 0.15f);
    }

    /// <summary>Shows a body that was hurled against a wall: a dull flash and a ring flat on the stone, with dust, water and chips thrown back from it.</summary>
    /// <param name="blow">The crash, going the way the body flew.</param>
    public void Crash(Blow blow)
    {
        EffectPalette paint = Palette;
        Vector3 back = new Vector3(0, 0.35f, 0) - blow.Away;
        paint.Flash(blow.Place, 0.9f, 0.14f, impact, 3.5f, 0.2f);
        paint.Ring(blow.Place + (blow.Away * 0.1f), blow.Away, 1.3f, 0.3f, impact, 2.2f, 0.06f, 0.04f);
        paint.Chips(blow.Place, back, 0.55f, 0.8f, stone, blow.Ground, 0.8f);
        paint.Spray(blow.Place, back, 0.6f, 0.8f, blow.Ground, 0.6f);
        paint.Mist(blow.Place, 0.9f, mist, 0.24f, blow.Ground, 0.7f);
        paint.Light(blow.Place, impact, 2, 5, 0.16f);
    }

    /// <summary>Shows feet that leave or meet wet ground hard, as in a dodge or after a fall: water thrown up, a breath of mist and a ripple.</summary>
    /// <param name="feet">Where.</param>
    /// <param name="direction">The way the water is kicked, or nothing for straight up.</param>
    /// <param name="weight">How hard, from 0 to 1.</param>
    public void Splash(Vector3 feet, Vector3 direction, float weight)
    {
        EffectPalette paint = Palette;
        paint.Spray(feet + low, (direction + new Vector3(0, 1.2f, 0)).Normalized(), 0.3f, 0.6f + (0.5f * weight), feet.Y, 0.35f + (0.5f * weight));
        paint.Mist(feet + low, 0.4f + (0.4f * weight), mist, 0.16f, feet.Y, 0.4f);
        paint.Wave(feet + low, 0.8f + (0.6f * weight), 0.4f, puddle, 0.9f, 0.06f);
    }

    /// <summary>Shows a foot that comes down in a run: a little water kicked back.</summary>
    /// <param name="foot">Where it comes down.</param>
    /// <param name="direction">The way the runner goes.</param>
    public void Step(Vector3 foot, Vector3 direction)
        => Palette.Drip(foot + low, (new Vector3(0, 1, 0) - (direction * 0.6f)).Normalized(), 0.8f, foot.Y);

    /// <summary>Shows a fighter who falls for good: a last spray of blood, a dull red ring, and ash and pale motes that rise where the body drops.</summary>
    /// <param name="blow">The blow that did it.</param>
    public void Death(Blow blow)
    {
        EffectPalette paint = Palette;
        paint.Blood(blow.Place, (blow.Direction * 0.5f) - (blow.Away * 0.3f) + new Vector3(0, 0.8f, 0), 0.6f, 1.2f, blow.Ground);
        paint.Flash(blow.Place, 0.8f, 0.2f, slain, 3, 0.3f, 0.4f);
        paint.Ring(blow.Place, Vector3.Zero, 1.4f, 0.4f, slain, 2.2f, 0.035f, 0);
        paint.Wave(blow.Feet + low, 2.4f, 0.8f, slain, 1.6f, 0.05f, 0.15f);
        paint.Smoke(blow.Feet + new Vector3(0, 0.4f, 0), 0.7f, ash, 0.35f, 0.6f);
        paint.Motes(blow.Feet + new Vector3(0, 0.8f, 0), 0.9f, arrival, 0.7f);
        paint.Light(blow.Place, slain, 2.5f, 7, 0.3f);
    }

    /// <summary>Shows a fighter who enters the fight: a shaft of pale light comes down on the place and leaves a ring.</summary>
    /// <param name="feet">Where the fighter stands.</param>
    public void Spawn(Vector3 feet)
    {
        EffectPalette paint = Palette;
        paint.Beam(feet, 7, 1.5f, 0.7f, arrival, 3.5f, -1.5f);
        paint.Wave(feet + low, 2.2f, 0.6f, arrival, 2.2f, 0.05f, 0.25f);
        paint.Flash(feet + chest, 1.1f, 0.3f, arrival, 3, 0, 0.2f);
        paint.Motes(feet + new Vector3(0, 0.5f, 0), 1, arrival);
        paint.Light(feet + chest, arrival, 4, 8, 0.5f);
    }

    /// <summary>Shows a pickup that was taken: what it held flows into the fighter as light of its color.</summary>
    /// <param name="place">Where the fighter took it.</param>
    /// <param name="kind">What it gives.</param>
    public void Pickup(Vector3 place, PickupKind kind)
    {
        EffectPalette paint = Palette;
        Color tone = kit.Effects(Assets).Tone(kind);
        paint.Flash(place, 0.6f, 0.2f, tone, 3, 0.3f, 0.3f);
        paint.Ring(place, Vector3.Zero, 0.9f, 0.3f, tone, 2.5f, 0.04f, 0);
        paint.Beam(place - new Vector3(0, 1.1f, 0), 2.6f, 1.1f, 0.55f, tone, 1.5f, 1.8f);
        paint.Motes(place - new Vector3(0, 0.5f, 0), 0.9f, tone);
        paint.Light(place, tone, 3, 6, 0.35f);
    }

    /// <summary>Shows a blessing that takes hold of a fighter: light of its color rises around the body from a ring on the ground.</summary>
    /// <param name="feet">Where the fighter stands.</param>
    /// <param name="status">What it gives, or nothing for healing alone.</param>
    public void Boon(Vector3 feet, StatusKind status)
    {
        EffectPalette paint = Palette;
        Color tone = kit.Effects(Assets).Tone(status == StatusKind.None ? StatusKind.Regeneration : status);
        paint.Beam(feet, 3.2f, 1.7f, 0.8f, tone, 1.8f, 1.6f);
        paint.Wave(feet + low, 1.9f, 0.7f, tone, 2, 0.055f, 0.3f);
        paint.Motes(feet + new Vector3(0, 0.4f, 0), 1.1f, tone);
        paint.Light(feet + chest, tone, 2.5f, 6, 0.6f);

        if (status == StatusKind.Rage)
        {
            paint.Embers(feet + chest, Vector3.Up, 0.6f, 1.2f, tone);
            paint.Ring(feet + chest, Vector3.Zero, 1.4f, 0.35f, tone, 2.5f, 0.045f, 0.03f);
        }
    }

    /// <summary>Shows a fighter who is gone from one place and stands at another: a thin line of light between the two, and a breath of it at each end.</summary>
    /// <param name="from">Where the fighter stood.</param>
    /// <param name="to">Where the fighter stands now.</param>
    /// <param name="color">The color of the light.</param>
    public void Blink(Vector3 from, Vector3 to, Color color)
    {
        EffectPalette paint = Palette;
        paint.Trace(from + chest, to + chest, 0.5f, 0.28f, color, 3);
        paint.Flash(from + chest, 0.8f, 0.22f, color, 2.5f, 0, 0.2f);
        paint.Motes(from + new Vector3(0, 0.5f, 0), 0.7f, color, 0.6f);
        paint.Flash(to + chest, 0.9f, 0.2f, color, 3.5f, 0.3f, 0.3f);
        paint.Wave(to + low, 1.5f, 0.4f, color, 2, 0.06f);
    }

    /// <summary>Lets words float up.</summary>
    /// <param name="place">Where they start.</param>
    /// <param name="words">The words.</param>
    /// <param name="color">Their color.</param>
    /// <param name="size">Their size.</param>
    public void Words(Vector3 place, string words, Color color, int size = 48)
        => Palette.Words(place, words, color, size);

    private EffectPalette Build()
    {
        EffectPalette made = new(kit.Effects(Assets));
        AddChild(made);
        return made;
    }
}
