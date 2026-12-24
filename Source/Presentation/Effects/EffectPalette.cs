namespace Markwardt.CombatSim;

/// <summary>The brushes every effect is painted with: bursts of sparks, embers, blood, water, mist, fire and stone, flashes, rings, cuts, shafts of light, marks on the ground and lights. Each is a pool that is made once, so that using one makes and frees nothing.</summary>
internal sealed partial class EffectPalette : Node3D
{
    /// <summary>Makes the pools.</summary>
    /// <param name="kit">What the effects are built from.</param>
    public EffectPalette(EffectKit kit)
    {
        this.kit = kit;
        EffectStyles styles = kit.Styles;
        sparks = Pool(styles.Sparks, 8);
        embers = Pool(styles.Embers, 6);
        drops = Pool(styles.Drops, 8);
        gushes = Pool(styles.Gush, 6);
        sprays = Pool(styles.Spray, 8);
        drips = Pool(styles.Drip, 12);
        mists = Pool(styles.Mist, 8);
        smokes = Pool(styles.Smoke, 4);
        blazes = Pool(styles.Blaze, 4);
        chips = Pool(styles.Chips, 5);
        shards = Pool(styles.Shards, 4);
        gusts = Pool(styles.Gust, 4);
        motes = Pool(styles.Motes, 5);
        flashes = Pool(kit.Card, "Flash", 16);
        rings = Pool(kit.Card, "Ring", 12);
        slashes = Pool(kit.Card, "Slash", 10);
        beams = Pool(kit.Column, "Beam", 10);
        waves = Pool(kit.Box, "GroundWave", 16);
        AddChild(lights);
        AddChild(words);
    }

    private readonly EffectKit kit;
    private readonly BurstPool sparks;
    private readonly BurstPool embers;
    private readonly BurstPool drops;
    private readonly BurstPool gushes;
    private readonly BurstPool sprays;
    private readonly BurstPool drips;
    private readonly BurstPool mists;
    private readonly BurstPool smokes;
    private readonly BurstPool blazes;
    private readonly BurstPool chips;
    private readonly BurstPool shards;
    private readonly BurstPool gusts;
    private readonly BurstPool motes;
    private readonly SpritePool flashes;
    private readonly SpritePool rings;
    private readonly SpritePool slashes;
    private readonly SpritePool beams;
    private readonly SpritePool waves;
    private readonly LightPool lights = new(8);
    private readonly WordPool words = new(14);
    private readonly Color blood = new(0.42f, 0.02f, 0.03f);
    private readonly Color water = new(0.72f, 0.8f, 0.86f);
    private readonly float nowhere = -10000;

    /// <summary>Throws sparks: bright, quick, falling, and bouncing off the ground.</summary>
    /// <param name="place">From where.</param>
    /// <param name="direction">Along what.</param>
    /// <param name="cone">How wide the cone about the direction is, up to 1 for every direction.</param>
    /// <param name="power">How hard.</param>
    /// <param name="color">Their color.</param>
    /// <param name="ground">The height of the ground.</param>
    /// <param name="share">How many of them, from 0 to 1.</param>
    public void Sparks(Vector3 place, Vector3 direction, float cone, float power, Color color, float ground, float share = 1)
        => sparks.Throw(place, direction, cone, power, kit.Glow(kit.Hot(color), 9), kit.Glow(kit.Deep(color), 3.5f), ground, share);

    /// <summary>Throws embers: slow, rising and wandering.</summary>
    /// <param name="place">From where.</param>
    /// <param name="direction">Along what.</param>
    /// <param name="cone">How wide the cone about the direction is, up to 1 for every direction.</param>
    /// <param name="power">How hard.</param>
    /// <param name="color">Their color.</param>
    /// <param name="share">How many of them, from 0 to 1.</param>
    public void Embers(Vector3 place, Vector3 direction, float cone, float power, Color color, float share = 1)
        => embers.Throw(place, direction, cone, power, kit.Glow(kit.Hot(color, 0.35f), 5), kit.Glow(kit.Deep(color), 0.8f), nowhere, share);

    /// <summary>Throws a short spray of blood: dark drops that fall, in a breath of red mist.</summary>
    /// <param name="place">From where.</param>
    /// <param name="direction">Along what.</param>
    /// <param name="cone">How wide the cone about the direction is.</param>
    /// <param name="power">How hard.</param>
    /// <param name="ground">The height of the ground.</param>
    /// <param name="share">How much of it, from 0 to 1.</param>
    public void Blood(Vector3 place, Vector3 direction, float cone, float power, float ground, float share = 1)
    {
        drops.Throw(place, direction, cone, power, kit.Cover(blood, 0.95f, 2.2f), kit.Cover(blood, 0.85f, 1), ground, share);
        gushes.Throw(place, direction, cone, power, kit.Cover(blood, 0.8f, 1.6f), kit.Cover(blood, 0.3f, 0.7f), ground, share);
    }

    /// <summary>Throws up water from wet ground: drops that catch the light.</summary>
    /// <param name="place">From where.</param>
    /// <param name="direction">Along what.</param>
    /// <param name="cone">How wide the cone about the direction is.</param>
    /// <param name="power">How hard.</param>
    /// <param name="ground">The height of the ground.</param>
    /// <param name="share">How much of it, from 0 to 1.</param>
    public void Spray(Vector3 place, Vector3 direction, float cone, float power, float ground, float share = 1)
        => sprays.Throw(place, direction, cone, power, kit.Cover(water, 0.45f, 3), kit.Cover(water, 0.1f, 1.4f), ground, share);

    /// <summary>Kicks up a little water, as a foot does.</summary>
    /// <param name="place">From where.</param>
    /// <param name="direction">Along what.</param>
    /// <param name="power">How hard.</param>
    /// <param name="ground">The height of the ground.</param>
    public void Drip(Vector3 place, Vector3 direction, float power, float ground)
        => drips.Throw(place, direction, 0.3f, power, kit.Cover(water, 0.42f, 2.8f), kit.Cover(water, 0.1f, 1.3f), ground);

    /// <summary>Lets puffs of mist or dust roll outward close to the ground.</summary>
    /// <param name="place">From where.</param>
    /// <param name="power">How hard, which is also how large the puffs are.</param>
    /// <param name="color">Their color.</param>
    /// <param name="cover">How much they hide, from 0 to 1.</param>
    /// <param name="ground">The height of the ground.</param>
    /// <param name="share">How many of them, from 0 to 1.</param>
    public void Mist(Vector3 place, float power, Color color, float cover, float ground, float share = 1)
        => mists.Throw(place, Vector3.Up, 0.5f, power, kit.Cover(color, cover), kit.Cover(color, 0), ground, share);

    /// <summary>Lets smoke rise.</summary>
    /// <param name="place">From where.</param>
    /// <param name="power">How hard, which is also how large the puffs are.</param>
    /// <param name="color">Its color.</param>
    /// <param name="cover">How much it hides, from 0 to 1.</param>
    /// <param name="share">How much of it, from 0 to 1.</param>
    public void Smoke(Vector3 place, float power, Color color, float cover, float share = 1)
        => smokes.Throw(place, Vector3.Up, 0.6f, power, kit.Cover(color, cover), kit.Cover(color, 0, 0.6f), nowhere, share);

    /// <summary>Lets the fire of a blast roll outward: clouds of flame that are eaten away within a moment.</summary>
    /// <param name="place">From where.</param>
    /// <param name="power">How hard, which is also how large the clouds are.</param>
    /// <param name="color">The color of the fire.</param>
    /// <param name="heat">How bright it burns: one for the body of the blast, more for its heart.</param>
    /// <param name="share">How much of it, from 0 to 1.</param>
    public void Blaze(Vector3 place, float power, Color color, float heat = 1, float share = 1)
        => blazes.Throw(place, Vector3.Up, 0.85f, power, kit.Dense(kit.Hot(color, 0.15f), 1.5f * heat, 0.8f), kit.Dense(kit.Deep(color), 0.3f * heat, 0.45f), nowhere, share);

    /// <summary>Throws chips of stone or earth that fall and bounce.</summary>
    /// <param name="place">From where.</param>
    /// <param name="direction">Along what.</param>
    /// <param name="cone">How wide the cone about the direction is.</param>
    /// <param name="power">How hard.</param>
    /// <param name="color">Their color.</param>
    /// <param name="ground">The height of the ground.</param>
    /// <param name="share">How many of them, from 0 to 1.</param>
    public void Chips(Vector3 place, Vector3 direction, float cone, float power, Color color, float ground, float share = 1)
        => chips.Throw(place, direction, cone, power, kit.Cover(color, 1), kit.Cover(color, 0.9f), ground, share);

    /// <summary>Throws shards of light that fly straight and die quickly, like splinters of ice or of a broken guard.</summary>
    /// <param name="place">From where.</param>
    /// <param name="direction">Along what.</param>
    /// <param name="cone">How wide the cone about the direction is.</param>
    /// <param name="power">How hard.</param>
    /// <param name="color">Their color.</param>
    /// <param name="ground">The height of the ground.</param>
    /// <param name="share">How many of them, from 0 to 1.</param>
    public void Shards(Vector3 place, Vector3 direction, float cone, float power, Color color, float ground, float share = 1)
        => shards.Throw(place, direction, cone, power, kit.Glow(kit.Hot(color), 6), kit.Glow(color, 1.5f), ground, share);

    /// <summary>Sends streaks of light racing outward close to the ground in every direction.</summary>
    /// <param name="place">From where.</param>
    /// <param name="power">How hard, which is how far they get.</param>
    /// <param name="color">Their color.</param>
    /// <param name="ground">The height of the ground.</param>
    /// <param name="share">How many of them, from 0 to 1.</param>
    public void Gust(Vector3 place, float power, Color color, float ground, float share = 1)
        => gusts.Throw(place, Vector3.Up, 1, power, kit.Glow(kit.Hot(color), 5), kit.Glow(color, 1), ground, share);

    /// <summary>Lets motes of light rise slowly, as from one who is healed.</summary>
    /// <param name="place">From around where.</param>
    /// <param name="power">How far around, and how fast they rise.</param>
    /// <param name="color">Their color.</param>
    /// <param name="share">How many of them, from 0 to 1.</param>
    public void Motes(Vector3 place, float power, Color color, float share = 1)
        => motes.Throw(place, Vector3.Up, 0.35f, power, kit.Glow(kit.Hot(color, 0.4f), 4), kit.Glow(color, 1), nowhere, share);

    /// <summary>Lets light burst from a point for an instant.</summary>
    /// <param name="place">Where.</param>
    /// <param name="radius">How far it reaches.</param>
    /// <param name="seconds">How long it lasts.</param>
    /// <param name="color">Its color.</param>
    /// <param name="energy">How bright it is.</param>
    /// <param name="rays">How strong the thin rays through it are, from none to 1.</param>
    /// <param name="core">How tight its hot core is, from 0 to 1.</param>
    public void Flash(Vector3 place, float radius, float seconds, Color color, float energy, float rays = 0, float core = 0.5f)
        => flashes.Start(new Transform3D(Basis.Identity.Scaled(Vector3.One * (radius * 2)), place), seconds, kit.Glow(color, energy), new Vector4(rays, GD.Randf(), core, 0.35f));

    /// <summary>Lets a ring of force widen from a point.</summary>
    /// <param name="place">Where.</param>
    /// <param name="facing">What the ring faces, or nothing for whoever looks.</param>
    /// <param name="radius">How far it widens.</param>
    /// <param name="seconds">How long it lasts.</param>
    /// <param name="color">Its color.</param>
    /// <param name="energy">How bright it is.</param>
    /// <param name="thick">How thick its band is as a share of its reach.</param>
    /// <param name="fill">How much light fills its inside.</param>
    public void Ring(Vector3 place, Vector3 facing, float radius, float seconds, Color color, float energy, float thick = 0.1f, float fill = 0.2f)
    {
        Vector3 normal = facing.LengthSquared() > 0.0001f ? facing.Normalized() : Toward(place);
        Vector3 side = normal.Cross(MathF.Abs(normal.Y) < 0.99f ? Vector3.Up : Vector3.Right).Normalized();
        Basis lying = new(side * (radius * 2), normal.Cross(side) * (radius * 2), normal * (radius * 2));
        rings.Start(new Transform3D(lying, place), seconds, kit.Glow(color, energy), new Vector4(0.15f, thick, GD.Randf(), fill));
    }

    /// <summary>Leaves the mark of a cut in the air.</summary>
    /// <param name="place">The middle of the cut.</param>
    /// <param name="direction">The way the edge went.</param>
    /// <param name="length">How long the mark is.</param>
    /// <param name="seconds">How long it lasts.</param>
    /// <param name="color">Its color.</param>
    /// <param name="energy">How bright it is.</param>
    public void Slash(Vector3 place, Vector3 direction, float length, float seconds, Color color, float energy)
    {
        Vector3 along = direction.LengthSquared() > 0.0001f ? direction.Normalized() : Vector3.Right;
        Vector3 side = along.Cross(MathF.Abs(along.Y) < 0.99f ? Vector3.Up : Vector3.Right).Normalized();
        float width = 0.2f + (length * 0.16f);
        Basis lying = new(along * length, side * width, along.Cross(side) * width);
        slashes.Start(new Transform3D(lying, place), seconds, kit.Glow(color, energy), new Vector4((GD.Randf() - 0.5f) * 0.9f, 0.11f, 0.4f, 0));
    }

    /// <summary>Lets a shaft of light stand on a place.</summary>
    /// <param name="foot">Where it stands.</param>
    /// <param name="height">How high it reaches.</param>
    /// <param name="width">How wide it is.</param>
    /// <param name="seconds">How long it lasts.</param>
    /// <param name="color">Its color.</param>
    /// <param name="energy">How bright it is.</param>
    /// <param name="flow">How fast the light streams up it, or down it when negative.</param>
    public void Beam(Vector3 foot, float height, float width, float seconds, Color color, float energy, float flow = 1)
        => beams.Start(new Transform3D(new Basis(Vector3.Right * width, Vector3.Up * height, Vector3.Back * width), foot), seconds, kit.Glow(color, energy), new Vector4(0, GD.Randf(), flow, 0.6f));

    /// <summary>Lets a bolt of lightning strike.</summary>
    /// <param name="from">Where it comes from.</param>
    /// <param name="to">Where it strikes.</param>
    /// <param name="width">How far it may stray from the straight line.</param>
    /// <param name="seconds">How long it lasts.</param>
    /// <param name="color">Its color.</param>
    /// <param name="energy">How bright it is.</param>
    public void Bolt(Vector3 from, Vector3 to, float width, float seconds, Color color, float energy)
    {
        Vector3 along = from - to;
        Vector3 side = along.Cross(MathF.Abs(along.Normalized().Y) < 0.99f ? Vector3.Up : Vector3.Right).Normalized();
        Basis standing = new(side * width, along, side.Cross(along.Normalized()) * width);
        beams.Start(new Transform3D(standing, to), seconds, kit.Glow(color, energy), new Vector4(1, GD.Randf() * 10, 1, 0.25f));
    }

    /// <summary>Draws a soft line of light between two places, as someone leaves who is gone from one and stands at the other.</summary>
    /// <param name="from">Where it starts.</param>
    /// <param name="to">Where it ends.</param>
    /// <param name="width">How wide it is.</param>
    /// <param name="seconds">How long it lasts.</param>
    /// <param name="color">Its color.</param>
    /// <param name="energy">How bright it is.</param>
    public void Trace(Vector3 from, Vector3 to, float width, float seconds, Color color, float energy)
    {
        Vector3 along = to - from;

        if (along.LengthSquared() < 0.01f)
        {
            return;
        }

        Vector3 side = along.Cross(MathF.Abs(along.Normalized().Y) < 0.99f ? Vector3.Up : Vector3.Right).Normalized();
        Basis lying = new(side * width, along, side.Cross(along.Normalized()) * width);
        beams.Start(new Transform3D(lying, from), seconds, kit.Glow(color, energy), new Vector4(0, GD.Randf(), 2, 0.3f));
    }

    /// <summary>Lets a ring run outward over the ground.</summary>
    /// <param name="place">Its middle, near the ground.</param>
    /// <param name="radius">How far it runs.</param>
    /// <param name="seconds">How long it lasts.</param>
    /// <param name="color">Its color.</param>
    /// <param name="energy">How bright it is.</param>
    /// <param name="thick">How thick its band is as a share of its reach.</param>
    /// <param name="fill">How much glow fills the ground inside it.</param>
    public void Wave(Vector3 place, float radius, float seconds, Color color, float energy, float thick = 0.09f, float fill = 0)
        => waves.Start(Laid(place, radius), seconds, kit.Glow(color, energy), new Vector4(thick, fill, GD.Randf() * 10, 0));

    /// <summary>Leaves a burnt or frozen patch on the ground, with veins that glow in it and die down.</summary>
    /// <param name="place">Its middle, near the ground.</param>
    /// <param name="radius">How far it reaches.</param>
    /// <param name="seconds">How long it lasts.</param>
    /// <param name="color">The color of the veins.</param>
    /// <param name="energy">How bright the veins are.</param>
    /// <param name="cover">How dark the patch is, from 0 to 1.</param>
    public void Scorch(Vector3 place, float radius, float seconds, Color color, float energy, float cover)
    {
        Color linear = color.SrgbToLinear();
        waves.Start(Laid(place, radius), seconds, new Vector4(linear.R * energy, linear.G * energy, linear.B * energy, cover), new Vector4(0, 0, GD.Randf() * 10, 1));
    }

    /// <summary>Lets a light flare up and die down.</summary>
    /// <param name="place">Where it shines from.</param>
    /// <param name="color">Its color.</param>
    /// <param name="energy">How bright it starts.</param>
    /// <param name="range">How far it reaches in meters.</param>
    /// <param name="seconds">How long it takes to go out.</param>
    public void Light(Vector3 place, Color color, float energy, float range, float seconds)
        => lights.Flare(place, color, energy, range, seconds);

    /// <summary>Lets words jump up.</summary>
    /// <param name="place">Where they start.</param>
    /// <param name="text">The words.</param>
    /// <param name="color">Their color.</param>
    /// <param name="size">Their size.</param>
    public void Words(Vector3 place, string text, Color color, int size)
        => words.Say(place, text, color, size);

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        float step = (float)delta;
        flashes.Advance(step);
        rings.Advance(step);
        slashes.Advance(step);
        beams.Advance(step);
        waves.Advance(step);
        lights.Advance(step);
        words.Advance(step);
    }

    private BurstPool Pool(BurstStyle style, int size)
    {
        BurstPool pool = new(kit, style, size);
        AddChild(pool);
        return pool;
    }

    private SpritePool Pool(Mesh mesh, string shader, int size)
    {
        SpritePool pool = new(kit, mesh, shader, size);
        AddChild(pool);
        return pool;
    }

    private Vector3 Toward(Vector3 place)
        => GetViewport()?.GetCamera3D() is { } camera && camera.GlobalPosition.DistanceSquaredTo(place) > 0.01f ? (camera.GlobalPosition - place).Normalized() : Vector3.Back;

    // The room in which a mark finds its ground is tall enough for a slope and turned at random, so that no two marks look alike.
    private Transform3D Laid(Vector3 place, float radius)
        => new(new Basis(Vector3.Up, GD.Randf() * MathF.Tau).Scaled(new Vector3(radius, 0.7f + (radius * 0.3f), radius)), place);
}
