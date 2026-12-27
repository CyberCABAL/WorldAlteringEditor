namespace MapEditorLibrary.Models;

/// <summary>
/// Contains information specified in the [SpecialFlags] section of a map.
/// Properties are null if the map doesn't have the key, the game then uses its own default.
/// Keys of the section that have no property here are kept as they are.
/// </summary>
public class SpecialFlagsSection : INIDefineable
{
    /// <summary>
    /// Whether weapons can destroy bridges.
    /// Multiplayer matches use the setting of the lobby instead.
    /// </summary>
    public bool? DestroyableBridges { get; set; }

    /// <summary>
    /// Whether Tiberium grows faster than usual.
    /// <see cref="BasicSection.TiberiumGrowthEnabled"/> decides whether it grows at all.
    /// </summary>
    public bool? TiberiumGrows { get; set; }

    /// <summary>
    /// Whether Tiberium spreads to new cells.
    /// </summary>
    public bool? TiberiumSpreads { get; set; }
}
