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
    private readonly BlowReader blows = new(client, content, fighters);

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
                effects.Block(blows.Clash(happening, false));
                sounds.Play(SoundKind.Block, place);
                fighters.Find(happening.Target)?.Flash(Colors.White, 0.05f);
                Jolt(isMine || isMe, 0.2f, 0);
                break;

            case GameEventKind.Parry or GameEventKind.Counter:
                Vector3 parrier = (fighters.Find(happening.Source)?.Position ?? happening.Position) + chest;
                effects.Parry(blows.Clash(happening, true), happening.Kind == GameEventKind.Counter);
                effects.Words(parrier + chest, happening.Kind == GameEventKind.Parry ? "PARRY" : "COUNTER", new Color(1, 0.9f, 0.4f));
                sounds.Play(SoundKind.Parry, parrier);
                Freeze(happening, 0.13f);
                Jolt(isMine || isMe, 0.45f, 5);
                break;

            case GameEventKind.GuardBreak:
                effects.GuardBreak(blows.Clash(happening, false));
                effects.Words(place + chest, "GUARD BREAK", new Color(1, 0.5f, 0.25f));
                sounds.Play(SoundKind.GuardBreak, place);
                Freeze(happening, 0.1f);
                Jolt(isMine || isMe, 0.6f, 4);
                break;

            case GameEventKind.PerfectDodge:
                effects.Words(place + chest, "EVADED", new Color(0.6f, 0.9f, 1), 40);
                effects.Evade(place - chest);
                Jolt(isMe, 0, 5);
                break;

            case GameEventKind.Grab or GameEventKind.GrabBreak:
                sounds.Play(SoundKind.Grab, place);

                if (happening.Kind == GameEventKind.GrabBreak)
                {
                    effects.GrabBreak(place, blows.Ground(place));
                    effects.Words(place + chest, "BROKE FREE", new Color(0.8f, 1, 0.7f), 40);
                }
                else
                {
                    effects.Grab(place, blows.Ground(place));
                }

                break;

            case GameEventKind.Throw or GameEventKind.WallSplat:
                if (happening.Kind == GameEventKind.WallSplat)
                {
                    effects.Crash(blows.Crash(happening));
                }
                else
                {
                    effects.Slam((place - chest) with { Y = blows.Ground(place) }, 0.8f);
                }

                sounds.Play(SoundKind.HeavyHit, place);
                Numbers(happening, place, isMine, isMe);
                Freeze(happening, 0.1f);
                Jolt(isMine || isMe, 0.7f, 6);
                break;

            case GameEventKind.Death:
                ShowDeath(happening, place, isMine, isMe);
                break;

            case GameEventKind.Spawn:
                effects.Spawn(place - chest);
                break;

            case GameEventKind.Impact:
                ShowImpact(happening);
                break;

            case GameEventKind.ZoneStrike:
                ShowZoneStrike(happening);
                break;

            case GameEventKind.Pickup:
                effects.Pickup(place, (PickupKind)happening.Value);
                sounds.Play(SoundKind.Pickup, place, isMe ? 0 : -10);
                break;

            case GameEventKind.Chat:
                hud.Say(NameOf(happening.Source), happening.Text);
                break;

            case GameEventKind.Join:
                hud.Tell($"{happening.Text} entered the fray", new Color(0.7f, 0.8f, 0.9f));
                break;

            case GameEventKind.Leave:
                hud.Tell($"{happening.Text} left", new Color(0.6f, 0.65f, 0.7f));
                break;
        }
    }

    private void ShowHit(GameEvent happening, Vector3 place, bool isMine, bool isMe)
    {
        bool isHeavy = happening.Value >= 15;
        effects.Hit(blows.Read(happening), isMe);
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
        effects.Death(blows.Read(happening));
        sounds.Play(SoundKind.Death, place);
        Jolt(isMine || isMe, 0.8f, 9);
        string killer = happening.Source == 0 ? "" : NameOf(happening.Source);
        hud.ReportDeath(killer, NameOf(happening.Target), isMine, isMe);

        if (isMe)
        {
            hud.Killer = killer;
        }
    }

    private void ShowImpact(GameEvent happening)
    {
        ProjectileDefinition projectile = content.Projectiles[Math.Clamp(happening.Value, 0, content.Projectiles.Count - 1)];

        effects.Spells.Impact(projectile, happening.Position, blows.Ground(happening.Position));

        if (projectile.Blast > 0)
        {
            sounds.Play(SoundKind.Blast, happening.Position);
        }
    }

    private void ShowZoneStrike(GameEvent happening)
    {
        ZoneDefinition zone = content.Zones[Math.Clamp(happening.Value, 0, content.Zones.Count - 1)];
        effects.Spells.Strike(zone, happening.Position);

        switch (zone.Kind)
        {
            case ZoneKind.ThunderSeal:
                sounds.Play(SoundKind.Thunder, happening.Position);
                break;

            case ZoneKind.DragonStorm:
                sounds.Play(SoundKind.HeavySwing, happening.Position);
                break;

            default:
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
