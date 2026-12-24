namespace Markwardt.CombatSim;

/// <summary>What clings to a fighter while something lasts on it: the shell of a ward, flames, frost, the streaks of haste, the embers of rage, the motes of healing and the glow a held blow gathers at the weapon. Each part is only built when a fighter first needs it.</summary>
/// <param name="kit">What the effects are built from.</param>
/// <param name="content">The game content.</param>
internal sealed partial class FighterAura(EffectKit kit, IGameContent content) : Node3D
{
    private readonly Color fire = new(1, 0.45f, 0.1f);
    private readonly Color frost = new(0.7f, 0.88f, 1);
    private readonly Color safe = new(0.7f, 0.9f, 1);
    private readonly Color charge = new(1, 0.6f, 0.25f);
    private readonly Color gold = new(1, 0.85f, 0.3f);
    private readonly float seed = GD.Randf() * 10;
    private readonly (Vector3 Place, float Width, float Height)[] burning = [(new Vector3(0.16f, 0.5f, 0.1f), 0.6f, 1.15f), (new Vector3(-0.2f, 0.25f, -0.08f), 0.65f, 1), (new Vector3(0.04f, 0.9f, -0.14f), 0.55f, 0.95f), (new Vector3(-0.08f, 0.05f, 0.14f), 0.7f, 0.8f)];
    private readonly (Vector3 Place, float Width, float Height)[] seething = [(new Vector3(0.2f, 1.28f, -0.05f), 0.24f, 0.42f), (new Vector3(-0.2f, 1.28f, -0.05f), 0.24f, 0.42f)];
    private MeshInstance3D? shell;
    private MeshInstance3D[]? flames;
    private MeshInstance3D[]? wrath;
    private MeshInstance3D? bloom;
    private MeshInstance3D? glint;
    private OmniLight3D? glow;
    private BurstEmitter? cinders;
    private BurstEmitter? flakes;
    private BurstEmitter? haze;
    private BurstEmitter? streaks;
    private BurstEmitter? seethe;
    private BurstEmitter? mend;
    private BurstEmitter? glints;
    private float warded;
    private float burn;
    private float rage;
    private float regrowth;
    private float held;
    private float ripple = 1;
    private float time;
    private bool isAegis;
    private bool wasStruck;

    /// <summary>Shows a moment.</summary>
    /// <param name="shown">The fighter as it is shown.</param>
    /// <param name="delta">The seconds since the last call.</param>
    /// <param name="isStruck">Whether the fighter was just struck, which sends a ripple over a ward.</param>
    /// <param name="tip">Where the end of the weapon is in the world.</param>
    public void Show(ShownFighter shown, float delta, bool isStruck, Vector3 tip)
    {
        FighterState state = shown.State;
        double tick = shown.Tick;
        bool isAlive = state.IsAlive;
        time += delta;
        Vector3 drift = state.Velocity.Rotated(Vector3.Up, -shown.Yaw);
        Ward(isAlive && tick < state.AegisUntil, isAlive && tick < state.SafeUntil && state.Action != FighterAction.GetUp, isStruck, delta);
        Burn(isAlive && tick < state.BurnUntil, drift, delta);
        Rage(isAlive && tick < state.RageUntil, drift, delta);
        Regrow(isAlive && tick < state.RegenerationUntil, delta);
        Glow();
        Stream(ref flakes, isAlive && tick < state.ChillUntil, kit.Styles.Flakes, new Vector3(0, 1.35f, 0), kit.Glow(frost, 4.5f), kit.Glow(frost, 1.2f));
        Stream(ref haze, isAlive && tick < state.ChillUntil, kit.Styles.Haze, new Vector3(0, 0.2f, 0), kit.Cover(frost, 0.16f), kit.Cover(frost, 0));
        Stream(ref glints, isAlive && tick < state.RiposteUntil, kit.Styles.Glints, new Vector3(0, 0.9f, 0), kit.Glow(gold, 6), kit.Glow(gold, 1.5f));

        if (Stream(ref streaks, isAlive && tick < state.HasteUntil, kit.Styles.Streaks, new Vector3(0, 0.95f, 0), kit.Glow(kit.Tone(StatusKind.Haste), 5), kit.Glow(kit.Tone(StatusKind.Haste), 1)))
        {
            Vector3 back = -drift with { Y = 0 };
            streaks!.Aim(back.LengthSquared() > 1 ? back.Normalized() + new Vector3(0, 0.15f, 0) : Vector3.Up);
        }

        Gather(state, shown.Elapsed, tip, delta);
        wasStruck = isStruck;
    }

    private void Ward(bool isWarded, bool isSafe, bool isStruck, float delta)
    {
        warded = Ease(warded, isWarded || isSafe, delta, 5);

        if (warded <= 0 && shell is null)
        {
            return;
        }

        if (shell is null)
        {
            shell = kit.Sprite(kit.Globe, "Ward", 0.2f);
            shell.Position = new Vector3(0, 0.95f, 0);
            AddChild(shell);
        }

        shell.Visible = warded > 0;

        if (warded <= 0)
        {
            return;
        }

        if (isWarded || isSafe)
        {
            isAegis = isWarded;
        }

        if (isStruck && !wasStruck)
        {
            ripple = 0;
        }

        ripple = MathF.Min(1, ripple + (delta / 0.45f));
        shell.Scale = Vector3.One * (isAegis ? 1.08f : 1);
        kit.Paint(shell, kit.Glow(isAegis ? kit.Tone(StatusKind.Aegis) : safe, isAegis ? 1.25f : 0.9f));
        kit.Shape(shell, new Vector4(warded * (isAegis ? 0.85f : 0.4f), seed, MathF.PI, 0));
        kit.Age(shell, ripple);
    }

    private void Burn(bool isBurning, Vector3 drift, float delta)
    {
        burn = Ease(burn, isBurning, delta, 5);

        if (burn <= 0 && flames is null)
        {
            return;
        }

        flames ??= Flames(burning, kit.Dense(fire, 2, 0.55f), 0.5f);
        Lean(flames, burning, burn, drift);
        Stream(ref cinders, isBurning, kit.Styles.Cinders, new Vector3(0, 0.9f, 0), kit.Glow(kit.Hot(fire, 0.35f), 5), kit.Glow(kit.Deep(fire), 0.8f));
    }

    private void Rage(bool isRaging, Vector3 drift, float delta)
    {
        rage = Ease(rage, isRaging, delta, 4);

        if (rage <= 0 && wrath is null)
        {
            return;
        }

        Color tone = kit.Tone(StatusKind.Rage);
        wrath ??= Flames(seething, kit.Dense(tone, 1.8f, 0.5f), 0.3f);
        Lean(wrath, seething, rage, drift);
        Stream(ref seethe, isRaging, kit.Styles.Cinders, new Vector3(0, 1, 0), kit.Glow(kit.Hot(tone, 0.25f), 4.5f), kit.Glow(kit.Deep(tone), 0.8f));
    }

    private void Regrow(bool isMending, float delta)
    {
        regrowth = Ease(regrowth, isMending, delta, 3);
        Color tone = kit.Tone(StatusKind.Regeneration);
        Stream(ref mend, isMending, kit.Styles.Drift, new Vector3(0, 0.5f, 0), kit.Glow(kit.Hot(tone, 0.4f), 3.5f), kit.Glow(tone, 0.9f));

        if (regrowth <= 0 && bloom is null)
        {
            return;
        }

        if (bloom is null)
        {
            bloom = kit.Sprite(kit.Box, "GroundWave", 0.2f);
            bloom.Position = new Vector3(0, 0.1f, 0);
            bloom.Scale = new Vector3(1.15f, 0.9f, 1.15f);
            kit.Shape(bloom, new Vector4(0, 0.8f, seed, 0.12f));
            kit.Age(bloom, 0.3f);
            AddChild(bloom);
        }

        bloom.Visible = regrowth > 0;

        if (regrowth > 0)
        {
            kit.Paint(bloom, kit.Glow(tone, 1.2f * regrowth * (0.8f + (0.2f * MathF.Sin(time * 3)))));
        }
    }

    // One light serves whatever burns on the body, since two fires close together read as one.
    private void Glow()
    {
        float strength = MathF.Max(burn, rage * 0.5f);

        if (strength <= 0 && glow is null)
        {
            return;
        }

        if (glow is null)
        {
            glow = new OmniLight3D { Position = new Vector3(0, 1.1f, 0), OmniRange = 4.5f, OmniAttenuation = 1.5f, ShadowEnabled = false, LightVolumetricFogEnergy = 1.4f };
            AddChild(glow);
        }

        glow.Visible = strength > 0;

        if (strength > 0)
        {
            glow.LightColor = burn >= rage * 0.5f ? new Color(1, 0.6f, 0.3f) : new Color(1, 0.3f, 0.18f);
            glow.LightEnergy = 1.9f * strength * (0.78f + (0.14f * MathF.Sin((time * 13) + seed)) + (0.08f * MathF.Sin((time * 29) + (seed * 2))));
        }
    }

    // A blow that is held back gathers at the end of the weapon and is let go with it.
    private void Gather(FighterState state, float elapsed, Vector3 tip, float delta)
    {
        MoveDefinition? move = state is { Action: FighterAction.Move, Charge: > 0 } && state.MoveId < content.Moves.Count ? content.Moves[state.MoveId] : null;
        bool isHolding = move is { MaxCharge: > 0 } && elapsed <= move.ChargeTick + 10;
        held = Ease(held, isHolding, delta, 9);

        if (held <= 0 && glint is null)
        {
            return;
        }

        if (glint is null)
        {
            glint = kit.Sprite(kit.Card, "Flash");
            glint.TopLevel = true;
            kit.Age(glint, 0);
            AddChild(glint);
        }

        glint.Visible = held > 0;

        if (held > 0)
        {
            float share = move is { MaxCharge: > 0 } ? Math.Clamp(state.Charge / (float)move.MaxCharge, 0, 1) : 1;
            float beat = 0.85f + (0.15f * MathF.Sin(time * (14 + (16 * share))));
            glint.GlobalTransform = new Transform3D(Basis.Identity.Scaled(Vector3.One * (0.5f + (0.7f * share))), tip);
            kit.Paint(glint, kit.Glow(charge, (1.5f + (3.5f * share)) * held * beat));
            kit.Shape(glint, new Vector4(0.5f + (0.5f * share), time * 0.15f, 0.7f, 0));
        }
    }

    private MeshInstance3D[] Flames((Vector3 Place, float Width, float Height)[] places, Vector4 tint, float pale)
    {
        MeshInstance3D[] made = new MeshInstance3D[places.Length];

        for (int index = 0; index < places.Length; index++)
        {
            made[index] = kit.Sprite(kit.Column, "Wisp");
            kit.Paint(made[index], tint);
            kit.Shape(made[index], new Vector4(seed + (index * 2.7f), 1.5f + (index * 0.13f), 0.4f, pale));
            AddChild(made[index]);
        }

        return made;
    }

    // Flames trail behind a body that moves, and stand up straight on one that is still.
    private void Lean(MeshInstance3D[] tongues, (Vector3 Place, float Width, float Height)[] places, float strength, Vector3 drift)
    {
        Vector3 lean = (drift * -0.06f).LimitLength(0.6f);

        for (int index = 0; index < tongues.Length; index++)
        {
            tongues[index].Visible = strength > 0;

            if (strength > 0)
            {
                (Vector3 place, float width, float height) = places[index];
                tongues[index].Transform = new Transform3D(new Basis(Vector3.Right * width, (Vector3.Up * height) + lean, Vector3.Back * width), place);
                kit.Age(tongues[index], 1 - strength);
            }
        }
    }

    private bool Stream(ref BurstEmitter? emitter, bool isOn, BurstStyle style, Vector3 place, Vector4 start, Vector4 end)
    {
        if (emitter is null)
        {
            if (!isOn)
            {
                return false;
            }

            emitter = new BurstEmitter(kit, style, true) { Position = place };
            emitter.Tint(start, end);
            AddChild(emitter);
        }

        if (emitter.Emitting != isOn)
        {
            emitter.Emitting = isOn;
        }

        return isOn;
    }

    private float Ease(float value, bool isOn, float delta, float speed)
        => Math.Clamp(value + ((isOn ? delta : -delta) * speed), 0, 1);
}
