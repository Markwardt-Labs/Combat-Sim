namespace Markwardt.CombatSim;

/// <summary>Conversions between loadouts and their messages.</summary>
internal static class LoadoutMessageExtensions
{
    extension(LoadoutMessage message)
    {
        /// <summary>Converts the message to a legal loadout.</summary>
        /// <returns>The loadout.</returns>
        public Loadout ToLoadout()
            => new Loadout((ClassKind)message.Class, (WeaponKind)message.Primary, (WeaponKind)message.Secondary).Sanitize();
    }

    extension(Loadout loadout)
    {
        /// <summary>Converts the loadout to a message.</summary>
        /// <returns>The message.</returns>
        public LoadoutMessage ToMessage()
            => new() { Class = (uint)loadout.Class, Primary = (uint)loadout.Primary, Secondary = (uint)loadout.Secondary };
    }
}
