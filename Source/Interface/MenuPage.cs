namespace Markwardt.CombatSim;

/// <summary>A page of a menu: it has a heading, is brought up to date when it opens, and says what takes the keyboard then.</summary>
internal abstract partial class MenuPage : MarginContainer
{
    /// <summary>The heading shown above the page.</summary>
    public abstract string Heading { get; }

    /// <summary>A line under the heading about what the page is for.</summary>
    public virtual string About => "";

    /// <summary>The control that takes the keyboard or gamepad when the page opens, or null when the page has nothing to operate.</summary>
    public virtual Control? Entry => null;

    /// <summary>Brings the page up to date, just before it is shown.</summary>
    public virtual void Open()
    {
    }
}
