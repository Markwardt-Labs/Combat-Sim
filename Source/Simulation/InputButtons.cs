namespace Markwardt.CombatSim;

/// <summary>The buttons held during one tick of input.</summary>
[Flags]
internal enum InputButtons
{
    /// <summary>Nothing is held.</summary>
    None = 0,

    /// <summary>Light attack.</summary>
    Light = 1,

    /// <summary>Heavy attack, charged while held.</summary>
    Heavy = 2,

    /// <summary>Block, which parries at its very start.</summary>
    Block = 4,

    /// <summary>Dodge.</summary>
    Dodge = 8,

    /// <summary>Sprint.</summary>
    Sprint = 16,

    /// <summary>Strafe facing the aim instead of turning into the movement.</summary>
    Focus = 32,

    /// <summary>Jump.</summary>
    Jump = 64,

    /// <summary>Grab, or break free of a grab.</summary>
    Grab = 128,

    /// <summary>The special move of the held weapon.</summary>
    Special = 256,

    /// <summary>First class skill.</summary>
    Skill1 = 512,

    /// <summary>Second class skill.</summary>
    Skill2 = 1024,

    /// <summary>Third class skill.</summary>
    Skill3 = 2048,

    /// <summary>Ultimate skill, paid with fury.</summary>
    Ultimate = 4096,

    /// <summary>Switch to the other weapon.</summary>
    Swap = 8192,

    /// <summary>Throw a blade.</summary>
    Blade = 16384,

    /// <summary>Every button that exists, for validating input off the network.</summary>
    All = 32767
}
