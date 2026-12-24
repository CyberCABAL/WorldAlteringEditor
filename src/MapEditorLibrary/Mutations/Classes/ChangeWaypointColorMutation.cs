using MapEditorLibrary.Models;

namespace MapEditorLibrary.Mutations.Classes;

/// <summary>
/// A mutation that allows changing the editor color of an existing waypoint.
/// </summary>
public class ChangeWaypointColorMutation : Mutation
{
    public ChangeWaypointColorMutation(IMutationTarget mutationTarget, int waypointNumber, string color) : base(mutationTarget)
    {
        this.waypointNumber = waypointNumber;
        this.color = color;
    }

    // The waypoint is identified by its number because re-doing the placement
    // of a waypoint creates a new waypoint instance.
    private readonly int waypointNumber;
    private readonly string color;

    private string oldColor;

    public override string GetDisplayString()
    {
        return string.Format(Translate(this, "DisplayString",
            "Change color of waypoint {0}"),
                waypointNumber);
    }

    public override void Perform()
    {
        oldColor = SetColor(color);
    }

    public override void Undo()
    {
        SetColor(oldColor);
    }

    private string SetColor(string newColor)
    {
        Waypoint waypoint = MutationTarget.Map.Waypoints.Find(wp => wp.Identifier == waypointNumber);
        string previousColor = waypoint.EditorColor;
        waypoint.EditorColor = newColor;
        MutationTarget.AddRefreshPoint(waypoint.Position, 1);
        return previousColor;
    }
}
