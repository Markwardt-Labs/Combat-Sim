namespace Markwardt.CombatSim;

/// <summary>The names of the input actions.</summary>
internal static class ActionKeys
{
    /// <summary>Move forward.</summary>
    public static readonly StringName Forward = "move_forward";

    /// <summary>Move back.</summary>
    public static readonly StringName Back = "move_back";

    /// <summary>Move left.</summary>
    public static readonly StringName Left = "move_left";

    /// <summary>Move right.</summary>
    public static readonly StringName Right = "move_right";

    /// <summary>Look up with a stick.</summary>
    public static readonly StringName LookUp = "look_up";

    /// <summary>Look down with a stick.</summary>
    public static readonly StringName LookDown = "look_down";

    /// <summary>Look left with a stick.</summary>
    public static readonly StringName LookLeft = "look_left";

    /// <summary>Look right with a stick.</summary>
    public static readonly StringName LookRight = "look_right";

    /// <summary>Light attack.</summary>
    public static readonly StringName Light = "light";

    /// <summary>Heavy attack.</summary>
    public static readonly StringName Heavy = "heavy";

    /// <summary>Block and parry.</summary>
    public static readonly StringName Block = "block";

    /// <summary>Dodge when pressed, sprint while held.</summary>
    public static readonly StringName Dodge = "dodge";

    /// <summary>Jump.</summary>
    public static readonly StringName Jump = "jump";

    /// <summary>Grab, or break free.</summary>
    public static readonly StringName Grab = "grab";

    /// <summary>Throw a blade.</summary>
    public static readonly StringName Blade = "blade";

    /// <summary>The weapon's special move.</summary>
    public static readonly StringName Special = "special";

    /// <summary>First skill.</summary>
    public static readonly StringName Skill1 = "skill_1";

    /// <summary>Second skill.</summary>
    public static readonly StringName Skill2 = "skill_2";

    /// <summary>Third skill.</summary>
    public static readonly StringName Skill3 = "skill_3";

    /// <summary>Ultimate skill.</summary>
    public static readonly StringName Ultimate = "ultimate";

    /// <summary>Switch weapons.</summary>
    public static readonly StringName Swap = "swap";

    /// <summary>Lock onto an enemy, or let go.</summary>
    public static readonly StringName Lock = "lock_on";

    /// <summary>Show the scores.</summary>
    public static readonly StringName Scores = "scores";

    /// <summary>Open the chat.</summary>
    public static readonly StringName Chat = "chat";

    /// <summary>Open the menu.</summary>
    public static readonly StringName Menu = "menu";
}
