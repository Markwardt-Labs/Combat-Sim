namespace Markwardt.CombatSim;

/// <summary>The field for the player's name. Every page that has one shows the same name, since each keeps it in the settings.</summary>
internal sealed partial class NameField : LineEdit
{
    /// <summary>Makes the field.</summary>
    /// <param name="settings">The settings.</param>
    public NameField(ISettingsStore settings)
    {
        this.settings = settings;
        MaxLength = NetConfig.MaxName;
        PlaceholderText = "Your name";
        Text = settings.Current.Name;
        SelectAllOnFocus = true;
        FocusExited += Keep;
        TextSubmitted += _ => Keep();
        VisibilityChanged += Refresh;
    }

    private readonly ISettingsStore settings;

    /// <summary>Writes the name to the settings, or takes the old one back when nothing usable was entered.</summary>
    public void Keep()
    {
        string clean = NetConfig.Clean(Text, NetConfig.MaxName);

        if (clean.Length == 0)
        {
            Text = settings.Current.Name;
            return;
        }

        settings.Save(settings.Current with { Name = clean });
    }

    private void Refresh()
    {
        if (IsVisibleInTree() && !HasFocus())
        {
            Text = settings.Current.Name;
        }
    }
}
