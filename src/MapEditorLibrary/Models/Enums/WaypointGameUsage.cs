namespace MapEditorLibrary.Models.Enums;

/// <summary>
/// What the game itself uses a waypoint for, without anything on the map referring to it.
/// </summary>
[Flags]
public enum WaypointGameUsage
{
    None = 0,

    /// <summary>
    /// The initial position of the camera.
    /// </summary>
    HomeCell = 1,

    /// <summary>
    /// The initial position of the camera if global variable 0 is set.
    /// </summary>
    AltHomeCell = 2,

    /// <summary>
    /// The starting location of a player on a multiplayer map.
    /// </summary>
    StartingLocation = 4,

    /// <summary>
    /// Where a transport aircraft unloads if its own destination is blocked and its passengers' team has no waypoint.
    /// </summary>
    AircraftUnload = 8,

    /// <summary>
    /// WAYPT_SPECIAL of Tiberian Sun, which game events can move around.
    /// </summary>
    Reserved = 16
}
