namespace Markwardt.CombatSim;

/// <summary>
/// Collects what the player does between ticks. Presses are kept until a tick has taken them, so that a tap shorter than a tick
/// is never lost.
/// </summary>
internal sealed class PlayerInput : IInputSource
{
    private readonly (StringName Action, InputButtons Buttons)[] buttons =
    [
        (ActionKeys.Light, InputButtons.Light),
        (ActionKeys.Heavy, InputButtons.Heavy),
        (ActionKeys.Block, InputButtons.Block),
        (ActionKeys.Dodge, InputButtons.Dodge | InputButtons.Sprint),
        (ActionKeys.Jump, InputButtons.Jump),
        (ActionKeys.Grab, InputButtons.Grab),
        (ActionKeys.Special, InputButtons.Special),
        (ActionKeys.Skill1, InputButtons.Skill1),
        (ActionKeys.Skill2, InputButtons.Skill2),
        (ActionKeys.Skill3, InputButtons.Skill3),
        (ActionKeys.Ultimate, InputButtons.Ultimate),
        (ActionKeys.Swap, InputButtons.Swap),
        (ActionKeys.Blade, InputButtons.Blade)
    ];

    private InputButtons held;
    private InputButtons tapped;
    private Vector3 wish;

    /// <summary>Whether the player steers the fighter, rather than a menu.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>The yaw attacks go along.</summary>
    public float AimYaw { get; set; }

    /// <summary>The pitch attacks go along.</summary>
    public float AimPitch { get; set; }

    /// <summary>Whether to strafe facing the aim.</summary>
    public bool Focus { get; set; }

    /// <summary>The buttons held or waiting to be taken.</summary>
    public InputButtons Wanted => held | tapped;

    /// <summary>The world direction the player wants to move in.</summary>
    public Vector3 Wish => wish;

    /// <summary>Reads the devices once per frame.</summary>
    /// <param name="cameraYaw">The yaw movement is relative to.</param>
    public void Read(float cameraYaw)
    {
        held = InputButtons.None;
        wish = Vector3.Zero;

        if (!IsActive)
        {
            tapped = InputButtons.None;
            return;
        }

        foreach ((StringName action, InputButtons button) in buttons)
        {
            if (Input.IsActionPressed(action))
            {
                held |= button;
            }

            if (Input.IsActionJustPressed(action))
            {
                tapped |= button;
            }
        }

        Vector2 stick = Input.GetVector(ActionKeys.Left, ActionKeys.Right, ActionKeys.Back, ActionKeys.Forward);
        wish = (Heading.Right(cameraYaw) * stick.X) + (Heading.Forward(cameraYaw) * stick.Y);
    }

    /// <inheritdoc />
    public FighterInput Sample()
    {
        InputButtons now = held | tapped | (Focus ? InputButtons.Focus : InputButtons.None);
        tapped = InputButtons.None;
        return FighterInput.From(now, wish, AimYaw, AimPitch);
    }
}
