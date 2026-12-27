using MapEditorLibrary.CCEngine;
using MapEditorLibrary.GameMath;
using MapEditorLibrary.Models;

namespace MapEditorLibrary.Mutations.Classes;

/// <summary>
/// A mutation that creates a script that sends its teams along a path.
/// Places waypoints on those cells of the path that do not have the given waypoint yet.
/// </summary>
public class DrawScriptPathMutation : Mutation
{
    /// <param name="path">The cells of the path and the numbers of their waypoints. A path can visit a cell multiple times.</param>
    /// <param name="isLoop">Whether the script starts over after the end of the path.</param>
    /// <param name="moveAction">The script action that sends a team to a waypoint.</param>
    public DrawScriptPathMutation(IMutationTarget mutationTarget, IReadOnlyList<(Point2D Cell, int WaypointNumber)> path,
        bool isLoop, ScriptAction moveAction) : base(mutationTarget)
    {
        foreach ((Point2D cell, int waypointNumber) in path.Distinct())
        {
            if (!Map.GetTileOrFail(cell).Waypoints.Exists(waypoint => waypoint.Identifier == waypointNumber))
                waypointMutations.Add(new PlaceWaypointMutation(mutationTarget, cell, waypointNumber));
        }

        Script = CreateScript(path.Select(point => point.WaypointNumber), isLoop, moveAction.ID);
    }

    private readonly List<PlaceWaypointMutation> waypointMutations = new List<PlaceWaypointMutation>();

    /// <summary>
    /// The TeamTypes that used the script when it was removed by undoing the mutation.
    /// </summary>
    private List<TeamType> teamTypes = new List<TeamType>();

    public Script Script { get; }

    /// <summary>
    /// Creates a script that sends its teams to waypoints. The script has no INI name yet.
    /// </summary>
    public static Script CreateScript(IEnumerable<int> waypointNumbers, bool isLoop, int moveActionIndex)
    {
        var script = new Script(null) { Name = "New script" };
        script.Actions.AddRange(waypointNumbers.Select(waypointNumber => new ScriptActionEntry(moveActionIndex, waypointNumber)));

        // The parameter of the jump action starts counting at 1
        if (isLoop)
            script.Actions.Add(new ScriptActionEntry(ScriptedMoves.JumpToLineActionIndex, 1));

        return script;
    }

    public override string GetDisplayString()
    {
        return string.Format(Translate(this, "DisplayString",
            "Draw path of script '{0}'"),
                Script.Name);
    }

    public override void Perform()
    {
        waypointMutations.ForEach(mutation => mutation.Perform());

        // Another scripting element can have taken the ID after the mutation was undone
        Script.SetInternalID(Map.GetNewUniqueInternalId());
        Map.AddScript(Script);

        foreach (TeamType teamType in teamTypes)
            teamType.Script ??= Script;

        NotifyScriptingChanged();
    }

    public override void Undo()
    {
        teamTypes = Map.TeamTypes.FindAll(teamType => teamType.Script == Script);
        Map.RemoveScript(Script);
        ScriptLinks.Unlink(Script);
        waypointMutations.ForEach(mutation => mutation.Undo());
        NotifyScriptingChanged();
    }

    private void NotifyScriptingChanged() => Map.NotifyScriptingChanged([typeof(Script), typeof(TeamType)]);
}
