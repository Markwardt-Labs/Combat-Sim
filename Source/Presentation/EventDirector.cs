namespace Markwardt.CombatSim;

/// <summary>Turns what happened in the fight into effects, sounds, camera moves and words on the screen.</summary>
/// <param name="client">The client.</param>
/// <param name="content">The game content.</param>
/// <param name="fighters">The fighters.</param>
/// <param name="effects">The effects.</param>
/// <param name="sounds">The sounds.</param>
/// <param name="camera">The camera.</param>
/// <param name="hud">The screen display.</param>
internal sealed class EventDirector(GameClient client, IGameContent content, FighterLayer fighters, EffectLayer effects, SoundLayer sounds, CameraRig camera, Hud hud)
{
    private readonly Vector3 chest = new(0, 1.1f, 0);
    private readonly Color steel = new(1, 0.9f, 0.6f);
    private readonly Color blood = new(0.9f, 0.12f, 0.1f);

    /// <summary>Shows everything that is due.</summary>
    public void Direct()
    {
        foreach (GameEvent happening in client.TakeEvents())
        {
            Show(happening);
        }
    }

    private void Show(GameEvent happening)
    {
        Vector3 place = (fighters.Find(happening.Target)?.Position ?? happening.Position) + chest;
        bool isMine = happening.Source == client.FighterId;
        bool isMe = happening.Target == client.FighterId;

        switch (happening.Kind)
        {
            case GameEventKind.Hit:
                ShowHit(happening, place, isMine, isMe);
                break;

            case GameEventKind.Block:
                effects.Sparks(place, steel, 12, 6);
                sounds.Play(SoundKind.Block, place);
                fighters.Find(happening.Target)?.Flash(Colors.White, 0.05f);
                Jolt(isMine || isMe, 0.2f, 0);
                break;

            case GameEventKind.Parry or GameEventKind.Counter:
                Vector3 parrier = (fighters.Find(happening.Source)?.Position ?? happening.Position) + chest;
                effects.Sparks(parrier, new Color(1, 0.95f, 0.7f), 26, 10);
                effects.Burst(parrier, new Color(1, 0.9f, 0.6f), 1.3f);
                effects.Words(parrier + chest, happening.Kind == GameEventKind.Parry ? "PARRY" : "COUNTER", new Color(1, 0.9f, 0.4f));
                sounds.Play(SoundKind.Parry, parrier);
                Freeze(happening, 0.13f);
                Jolt(isMine || isMe, 0.45f, 5);
                break;

            case GameEventKind.GuardBreak:
                effects.Burst(place, new Color(1, 0.4f, 0.2f), 1.4f);
                effects.Words(place + chest, "GUARD BREAK", new Color(1, 0.5f, 0.25f));
                sounds.Play(SoundKind.GuardBreak, place);
                Freeze(happening, 0.1f);
                Jolt(isMine || isMe, 0.6f, 4);
                break;

            case GameEventKind.PerfectDodge:
                effects.Words(place + chest, "EVADED", new Color(0.6f, 0.9f, 1), 40);
                effects.Shock(place - chest, new Color(0.6f, 0.9f, 1), 1.8f);
                Jolt(isMe, 0, 5);
                break;

            case GameEventKind.Grab or GameEventKind.GrabBreak:
                sounds.Play(SoundKind.Grab, place);

                if (happening.Kind == GameEventKind.GrabBreak)
                {
                    effects.Words(place + chest, "BROKE FREE", new Color(0.8f, 1, 0.7f), 40);
                }

                break;

            case GameEventKind.Throw or GameEventKind.WallSplat:
                effects.Shock(place - chest, steel, 2.6f);
                effects.Sparks(place - (chest * 0.8f), new Color(0.7f, 0.65f, 0.55f), 20, 7, 0.08f);
                sounds.Play(SoundKind.HeavyHit, place);
                Numbers(happening, place, isMine, isMe);
                Freeze(happening, 0.1f);
                Jolt(isMine || isMe, 0.7f, 6);
                break;

            case GameEventKind.Death:
                ShowDeath(happening, place, isMine, isMe);
                break;

            case GameEventKind.Spawn:
                effects.Pillar(place - chest, new Color(0.7f, 0.85f, 1), 0.8f, 6);
                break;

            case GameEventKind.Impact:
                ShowImpact(happening);
                break;

            case GameEventKind.ZoneStrike:
                ShowZoneStrike(happening);
                break;

            case GameEventKind.Pickup:
                effects.Burst(place, new Color(0.7f, 1, 0.8f), 0.9f);
                sounds.Play(SoundKind.Pickup, place, isMe ? 0 : -10);
                break;

            case GameEventKind.Chat:
                hud.AddLine($"{NameOf(happening.Source)}: {happening.Text}", Colors.White);
                break;

            case GameEventKind.Join:
                hud.AddLine($"{happening.Text} entered the fray", new Color(0.7f, 0.8f, 0.9f));
                break;

            case GameEventKind.Leave:
                hud.AddLine($"{happening.Text} left", new Color(0.6f, 0.65f, 0.7f));
                break;
        }
    }

    private void ShowHit(GameEvent happening, Vector3 place, bool isMine, bool isMe)
    {
        bool isHeavy = happening.Value >= 15;
        Color cut = isMe ? new Color(1, 0.3f, 0.25f) : new Color(0.9f, 0.96f, 1);
        effects.Slash(place, cut, isHeavy ? 3.4f : 2.2f);
        effects.Sparks(place, blood, isHeavy ? 26 : 14, isHeavy ? 8 : 5.5f, 0.06f);
        sounds.Play(isHeavy ? SoundKind.HeavyHit : SoundKind.Hit, place);
        fighters.Find(happening.Target)?.Flash(isMe ? new Color(1, 0.25f, 0.2f) : Colors.White, 0.07f);
        Freeze(happening, isHeavy ? 0.11f : 0.055f);
        Numbers(happening, place, isMine, isMe);
        Jolt(isMine || isMe, isHeavy ? 0.55f : 0.28f, isMine && isHeavy ? 4 : 0);

        if (isMine)
        {
            hud.CountHit(happening.Value);
        }

        if (isMe)
        {
            hud.FlashHurt(Math.Clamp(happening.Value / 25f, 0.25f, 1));
        }
    }

    private void ShowDeath(GameEvent happening, Vector3 place, bool isMine, bool isMe)
    {
        effects.Sparks(place, blood, 40, 9, 0.08f);
        effects.Burst(place, new Color(1, 0.3f, 0.2f), 1.6f, 0.35f);
        sounds.Play(SoundKind.Death, place);
        Jolt(isMine || isMe, 0.8f, 9);
        string victim = NameOf(happening.Target);
        hud.AddLine(happening.Source == 0 ? $"{victim} fell" : $"{NameOf(happening.Source)} slew {victim}", isMine ? new Color(1, 0.85f, 0.4f) : isMe ? new Color(1, 0.45f, 0.4f) : new Color(0.85f, 0.85f, 0.85f));

        if (isMe)
        {
            hud.Killer = happening.Source == 0 ? "" : NameOf(happening.Source);
        }
    }

    private void ShowImpact(GameEvent happening)
    {
        ProjectileDefinition projectile = content.Projectiles[Math.Clamp(happening.Value, 0, content.Projectiles.Count - 1)];

        if (projectile.Blast > 0)
        {
            effects.Burst(happening.Position, projectile.Color, projectile.Blast);
            effects.Sparks(happening.Position, projectile.Color, 30, 9, 0.09f);
            sounds.Play(SoundKind.Blast, happening.Position);
            return;
        }

        effects.Sparks(happening.Position, projectile.Color, 8, 4);
    }

    private void ShowZoneStrike(GameEvent happening)
    {
        ZoneDefinition zone = content.Zones[Math.Clamp(happening.Value, 0, content.Zones.Count - 1)];

        switch (zone.Kind)
        {
            case ZoneKind.ThunderSeal:
                effects.Pillar(happening.Position, zone.Color, 0.5f, 22);
                effects.Shock(happening.Position, zone.Color, zone.Radius);
                sounds.Play(SoundKind.Thunder, happening.Position);
                break;

            case ZoneKind.DragonStorm:
                effects.Shock(happening.Position, zone.Color, zone.Radius, 0.25f);
                sounds.Play(SoundKind.HeavySwing, happening.Position);
                break;

            default:
                effects.Pillar(happening.Position, zone.Color, zone.Radius * 0.6f, zone.Kind == ZoneKind.Judgement ? 18 : 5);
                effects.Shock(happening.Position, zone.Color, zone.Radius * 1.2f);
                effects.Burst(happening.Position, zone.Color, zone.Radius);
                effects.Sparks(happening.Position, zone.Color, 40, 11, 0.12f);
                sounds.Play(SoundKind.Blast, happening.Position);
                float closeness = 1 - Math.Clamp(camera.Position.DistanceTo(happening.Position) / 30, 0, 1);
                camera.Shake(closeness);
                break;
        }
    }

    private void Numbers(GameEvent happening, Vector3 place, bool isMine, bool isMe)
    {
        if (happening.Value > 0 && (isMine || isMe))
        {
            effects.Words(place + new Vector3(0, 0.9f, 0), happening.Value.ToString(), isMe ? new Color(1, 0.4f, 0.35f) : Colors.White, 34 + Math.Min(40, happening.Value));
        }
    }

    // Both fighters stop for an instant when a blow lands, which is what makes it feel heavy.
    private void Freeze(GameEvent happening, float seconds)
    {
        fighters.Find(happening.Target)?.Freeze(seconds);
        fighters.Find(happening.Source)?.Freeze(seconds);
    }

    private void Jolt(bool concernsMe, float shake, float punch)
    {
        if (concernsMe)
        {
            camera.Shake(shake);
            camera.Punch(punch);
        }
    }

    private string NameOf(int id)
        => client.Roster.TryGetValue(id, out RosterName name) ? name.Name : "Someone";
}
