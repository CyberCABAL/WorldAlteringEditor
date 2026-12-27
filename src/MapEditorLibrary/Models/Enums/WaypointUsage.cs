namespace MapEditorLibrary.Models.Enums;

/// <summary>
/// What waypoints are used for. A waypoint can have several uses.
/// </summary>
[Flags]
public enum WaypointUsage
{
    Unused = 0,
    Sound = 1,
    Camera = 2,
    Reveal = 4,
    Other = 8
}
