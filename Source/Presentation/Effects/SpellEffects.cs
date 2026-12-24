namespace Markwardt.CombatSim;

/// <summary>What magic and missiles do where they land: each kind of projectile and each kind of zone has its own burst, in the color the content gives it, and so does a spell that goes off around its caster.</summary>
/// <param name="paint">The brushes.</param>
/// <param name="kit">What the effects are built from.</param>
internal sealed class SpellEffects(EffectPalette paint, EffectKit kit)
{
    private readonly Vector3 low = new(0, 0.06f, 0);
    private readonly Color steel = new(1, 0.82f, 0.5f);
    private readonly Color dust = new(0.42f, 0.4f, 0.37f);
    private readonly Color mist = new(0.6f, 0.66f, 0.7f);
    private readonly Color soot = new(0.06f, 0.055f, 0.05f);
    private readonly Color stone = new(0.16f, 0.15f, 0.14f);
    private readonly Color earth = new(0.2f, 0.15f, 0.1f);

    /// <summary>Shows a projectile that struck something.</summary>
    /// <param name="projectile">The kind of projectile.</param>
    /// <param name="place">Where it struck.</param>
    /// <param name="ground">The height of the ground under that place.</param>
    public void Impact(ProjectileDefinition projectile, Vector3 place, float ground)
    {
        Color color = projectile.Color;
        Color hot = kit.Hot(color);
        Vector3 floor = (place with { Y = ground }) + low;
        float blast = projectile.Blast;

        switch (projectile.Kind)
        {
            case ProjectileKind.Arrow or ProjectileKind.ThrowingBlade:
                paint.Flash(place, 0.25f, 0.1f, steel, 3, 0.6f, 0.8f);
                paint.Sparks(place, Vector3.Up, 1, 0.5f, steel, ground, 0.3f);
                paint.Mist(place, 0.3f, dust, 0.18f, ground, 0.3f);
                break;

            case ProjectileKind.PowerArrow:
                paint.Flash(place, 0.7f, 0.16f, color, 6, 1, 0.8f);
                paint.Ring(place, Vector3.Zero, 0.9f, 0.25f, color, 3, 0.05f, 0.03f);
                paint.Sparks(place, Vector3.Up, 1, 1, color, ground, 0.7f);
                paint.Light(place, color, 3, 6, 0.2f);
                break;

            case ProjectileKind.ArcaneBolt:
                paint.Flash(place, 0.6f, 0.16f, color, 5, 0.3f);
                paint.Ring(place, Vector3.Zero, 0.9f, 0.3f, color, 3.5f, 0.055f, 0.06f);
                paint.Shards(place, Vector3.Up, 1, 0.7f, color, ground, 0.7f);
                paint.Light(place, color, 3, 6, 0.22f);
                break;

            case ProjectileKind.ArcaneOrb:
                paint.Flash(place, blast * 0.6f, 0.2f, hot, 6, 0.2f);
                paint.Gust(place, blast * 0.42f, color, ground);
                paint.Ring(place, Vector3.Zero, blast * 0.9f, 0.34f, color, 2.4f, 0.02f, 0);
                paint.Wave(floor, blast * 1.2f, 0.55f, color, 2.4f, 0.06f, 0.3f);
                paint.Shards(place, Vector3.Up, 1, 1.2f, color, ground);
                paint.Motes(place, 1.2f, color);
                paint.Light(place, color, 7, 11, 0.35f);
                break;

            case ProjectileKind.Fireball:
                paint.Flash(place, blast * 0.5f, 0.16f, hot, 7, 0.1f, 0.4f);
                paint.Blaze(place + new Vector3(0, 0.3f, 0), blast * 0.42f, color);
                paint.Blaze(place + new Vector3(0, 0.35f, 0), blast * 0.22f, kit.Flame(color), 1.5f, 0.6f);
                paint.Gust(place, blast * 0.4f, color, ground, 0.7f);
                paint.Wave(floor, blast * 1.2f, 0.45f, color, 2.2f, 0.06f, 0.25f);
                paint.Scorch(floor, blast * 0.75f, 5, color, 1, 0.6f);
                paint.Embers(place, Vector3.Up, 0.8f, 1.6f, color);
                paint.Embers(place, Vector3.Up, 1, 1, color, 0.6f);
                paint.Sparks(place, Vector3.Up, 0.7f, 1.2f, color, ground);
                paint.Smoke(place + new Vector3(0, 0.6f, 0), 1.3f, soot, 0.42f);
                paint.Chips(floor, Vector3.Up, 0.5f, 0.9f, stone, ground, 0.6f);
                paint.Light(place, color, 10, 13, 0.45f);
                break;

            case ProjectileKind.WindCutter or ProjectileKind.WindBlade:
                paint.Flash(place, 0.5f, 0.12f, color, 2.5f, 0.4f, 0.3f);
                paint.Ring(place, Vector3.Zero, 0.5f + projectile.Radius, 0.25f, color, 2, 0.04f, 0);
                paint.Mist(place, 0.5f, mist, 0.18f, ground, 0.5f);
                break;

            case ProjectileKind.ChiWave:
                paint.Flash(place, 0.8f, 0.18f, color, 5, 0.2f);
                paint.Ring(place, Vector3.Zero, 1.2f, 0.3f, color, 3.5f, 0.05f, 0.05f);
                paint.Motes(place, 0.8f, color, 0.6f);
                paint.Light(place, color, 3.5f, 7, 0.25f);
                break;

            case ProjectileKind.Talisman:
                paint.Flash(place, 0.7f, 0.18f, color, 6, 1, 0.7f);
                paint.Ring(place, Vector3.Zero, 0.8f, 0.28f, color, 3, 0.045f, 0.04f);
                paint.Shards(place, Vector3.Up, 1, 0.5f, color, ground, 0.5f);
                paint.Motes(place, 0.7f, color, 0.5f);
                paint.Light(place, color, 3, 6, 0.22f);
                break;

            default:
                paint.Flash(place, 1.1f, 0.2f, hot, 6, 0.2f, 0.4f);
                paint.Gust(place, 0.8f, color, ground, 0.7f);
                paint.Ring(place, Vector3.Zero, 1.8f, 0.35f, color, 3, 0.045f, 0.03f);
                paint.Wave(floor, 2.2f, 0.5f, color, 2.2f, 0.06f, 0.25f);
                paint.Embers(place, Vector3.Up, 1, 1.5f, color);
                paint.Light(place, color, 6, 10, 0.35f);
                break;
        }
    }

    /// <summary>Shows a zone that struck: the blast of a meteor, the shaft of a judgement, a bolt out of a seal, the lash of a storm or the earth breaking open.</summary>
    /// <param name="zone">The kind of zone.</param>
    /// <param name="place">The middle of the strike on the ground.</param>
    public void Strike(ZoneDefinition zone, Vector3 place)
    {
        Color color = zone.Color;
        Color hot = kit.Hot(color);
        Vector3 floor = place + low;
        float ground = place.Y;
        float reach = zone.Radius;

        switch (zone.Kind)
        {
            case ZoneKind.Judgement:
                paint.Beam(place, 16, reach * 1.3f, 0.55f, color, 5, -2.5f);
                paint.Beam(place, 16, reach * 0.5f, 0.35f, hot, 8, -3);
                paint.Flash(place + new Vector3(0, 1, 0), reach * 1.4f, 0.3f, hot, 9, 0.6f);
                paint.Gust(place + new Vector3(0, 0.25f, 0), reach * 0.42f, color, ground);
                paint.Wave(floor, reach * 1.5f, 0.6f, color, 3, 0.06f, 0.4f);
                paint.Scorch(floor, reach * 0.9f, 3.5f, color, 1, 0.35f);
                paint.Sparks(place + new Vector3(0, 0.3f, 0), Vector3.Up, 0.6f, 1.6f, color, ground);
                paint.Chips(floor, Vector3.Up, 0.5f, 1.1f, stone, ground);
                paint.Mist(floor, 1.5f, dust, 0.25f, ground);
                paint.Motes(place + new Vector3(0, 0.5f, 0), reach * 0.8f, color);
                paint.Light(place + new Vector3(0, 1.5f, 0), color, 12, 16, 0.5f);
                break;

            case ZoneKind.Meteor:
                paint.Flash(place + new Vector3(0, 1, 0), reach * 0.55f, 0.2f, hot, 7, 0.1f, 0.4f);
                paint.Blaze(place + new Vector3(0, 0.6f, 0), reach * 0.5f, color);
                paint.Blaze(place + new Vector3(0, 1.2f, 0), reach * 0.3f, kit.Flame(color), 1.5f);
                paint.Gust(place + new Vector3(0, 0.3f, 0), reach * 0.42f, hot, ground);
                paint.Wave(floor, reach * 1.4f, 0.7f, color, 2.6f, 0.05f, 0.3f);
                paint.Scorch(floor, reach * 0.8f, 7, color, 1.1f, 0.65f);
                paint.Embers(place + new Vector3(0, 0.5f, 0), Vector3.Up, 0.8f, 2.6f, color);
                paint.Embers(place + new Vector3(0, 0.5f, 0), Vector3.Up, 1, 1.8f, color);
                paint.Sparks(place + new Vector3(0, 0.3f, 0), Vector3.Up, 0.6f, 2, color, ground);
                paint.Sparks(place + new Vector3(0, 0.3f, 0), Vector3.Up, 0.9f, 1.4f, color, ground);
                paint.Chips(floor, Vector3.Up, 0.45f, 1.7f, stone, ground);
                paint.Chips(floor, Vector3.Up, 0.7f, 1.2f, stone, ground);
                paint.Smoke(place + new Vector3(0, 1, 0), 2.4f, soot, 0.45f);
                paint.Smoke(place + new Vector3(0, 0.5f, 0), 1.6f, soot, 0.4f);
                paint.Mist(floor, 2.5f, dust, 0.3f, ground);
                paint.Light(place + new Vector3(0, 2, 0), color, 16, 24, 0.7f);
                break;

            case ZoneKind.ThunderSeal:
                Vector3 sky = place + new Vector3((GD.Randf() - 0.5f) * 5, 22, (GD.Randf() - 0.5f) * 5);
                paint.Bolt(sky, place, 2.4f, 0.22f, color, 7);
                paint.Bolt(sky, place + new Vector3((GD.Randf() - 0.5f) * 0.8f, 0, (GD.Randf() - 0.5f) * 0.8f), 1.4f, 0.16f, hot, 5);
                paint.Flash(place + new Vector3(0, 0.4f, 0), reach * 0.9f, 0.16f, hot, 8, 1, 0.7f);
                paint.Wave(floor, reach * 1.2f, 0.4f, color, 3, 0.055f, 0.3f);
                paint.Sparks(place + new Vector3(0, 0.2f, 0), Vector3.Up, 0.7f, 1.3f, color, ground);
                paint.Light(place + new Vector3(0, 2, 0), color, 10, 14, 0.18f);
                break;

            case ZoneKind.DragonStorm:
                paint.Wave(floor, reach, 0.4f, color, 2, 0.06f);
                paint.Spray(floor, Vector3.Up, 0.5f, 1.1f, ground, 0.5f);
                paint.Mist(floor, 1.2f, mist, 0.14f, ground, 0.4f);
                break;

            default:
                paint.Flash(place + new Vector3(0, 0.5f, 0), reach * 0.6f, 0.14f, color, 3, 0.2f, 0.4f);
                paint.Wave(floor, reach * 1.3f, 0.5f, color, 2.5f, 0.09f, 0.3f);
                paint.Chips(floor, Vector3.Up, 0.45f, 1.4f, earth, ground);
                paint.Mist(floor, 1.6f, dust, 0.32f, ground);
                paint.Sparks(place + new Vector3(0, 0.2f, 0), Vector3.Up, 0.5f, 0.9f, color, ground, 0.4f);
                paint.Light(place + new Vector3(0, 1, 0), color, 3, 7, 0.25f);
                break;
        }
    }

    /// <summary>Shows a spell that goes off all around whoever cast it: rings over the ground and streaks of force that race outward along it, with frost or fire in them when it carries one.</summary>
    /// <param name="feet">Where the caster stands.</param>
    /// <param name="reach">How far the spell reaches.</param>
    /// <param name="accent">The color of the caster, which the spell takes when it carries nothing of its own.</param>
    /// <param name="status">What the spell carries: what it leaves on those it strikes or gives to its caster.</param>
    public void Pulse(Vector3 feet, float reach, Color accent, StatusKind status)
    {
        Color color = status == StatusKind.None ? accent : kit.Tone(status);
        Vector3 floor = feet + low;
        Vector3 middle = feet + new Vector3(0, 0.9f, 0);
        paint.Wave(floor, reach * 1.1f, 0.5f, color, 2.2f, 0.035f, 0.12f);
        paint.Gust(feet + new Vector3(0, 0.3f, 0), reach * 0.4f, color, feet.Y);
        paint.Flash(middle, reach * 0.5f, 0.18f, kit.Hot(color), 4, 0.2f, 0.3f);
        paint.Light(middle, color, 4, reach * 2.5f, 0.3f);

        switch (status)
        {
            case StatusKind.Chill:
                paint.Shards(middle, Vector3.Up, 1, 1.1f, color, feet.Y);
                paint.Mist(floor, reach * 0.5f, new Color(0.75f, 0.86f, 0.95f), 0.22f, feet.Y);
                paint.Scorch(floor, reach * 0.9f, 2.6f, new Color(0.7f, 0.88f, 1), 1, 0.12f);
                break;

            case StatusKind.Burn:
                paint.Embers(middle, Vector3.Up, 1, 1.4f, color);
                paint.Scorch(floor, reach * 0.8f, 3, color, 1, 0.4f);
                break;

            default:
                paint.Sparks(middle, Vector3.Up, 1, 0.9f, color, feet.Y, 0.5f);
                paint.Mist(floor, reach * 0.4f, mist, 0.16f, feet.Y, 0.6f);
                break;
        }
    }
}
