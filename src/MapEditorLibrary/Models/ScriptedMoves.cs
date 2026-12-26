using MapEditorLibrary.CCEngine;
using MapEditorLibrary.GameMath;
using MapEditorLibrary.Models.Enums;

namespace MapEditorLibrary.Models;

/// <summary>
/// A move from one cell to another that a script orders a team to make.
/// </summary>
public readonly record struct ScriptedMove(Point2D Start, Point2D End);

/// <summary>
/// Finds out where the scripts of a map send their teams.
/// </summary>
public static class ScriptedMoves
{
    private const int JumpToLineActionIndex = 6;
    private const int CreateTeamActionIndex = 4;
    private const int ReinforcementActionIndex = 7;

    /// <summary>
    /// Returns all moves between the destinations of scripts, and from the starting points of teams
    /// to the first destination of their script. Every move comes with the scripts that make it.
    /// </summary>
    public static Dictionary<ScriptedMove, List<Script>> GetMoves(Map map)
    {
        var waypointCells = new Dictionary<int, Point2D>();

        // TeamTypes and triggers refer to waypoints with letters
        var waypointCellsByLetters = new Dictionary<string, Point2D>();

        foreach (Waypoint waypoint in map.Waypoints)
        {
            waypointCells.TryAdd(waypoint.Identifier, waypoint.Position);
            waypointCellsByLetters.TryAdd(Helpers.WaypointNumberToAlphabeticalString(waypoint.Identifier), waypoint.Position);
        }

        var moves = new Dictionary<ScriptedMove, List<Script>>();
        var firstDestinations = new Dictionary<Script, Point2D>();

        // TeamTypes of the map can also use global scripts
        foreach (Script script in map.Scripts.Union(map.TeamTypes.Select(teamType => teamType.Script).Where(script => script != null)))
        {
            List<Point2D> destinations = GetDestinations(script, entry => GetDestination(map, waypointCells, entry));

            if (destinations.Count > 0)
                firstDestinations.Add(script, destinations[0]);

            for (int i = 1; i < destinations.Count; i++)
                AddMove(moves, script, destinations[i - 1], destinations[i]);
        }

        ILookup<string, string> triggerStarts = GetTeamStartsFromTriggers(map);

        foreach (TeamType teamType in map.TeamTypes)
        {
            if (teamType.Script == null || !firstDestinations.TryGetValue(teamType.Script, out Point2D firstDestination))
                continue;

            // Teams that no trigger creates, such as teams of AI triggers, use the waypoint of their TeamType
            foreach (string start in triggerStarts[teamType.ININame].DefaultIfEmpty(null))
            {
                string waypoint = start ?? teamType.Waypoint ?? string.Empty;

                if (waypointCellsByLetters.TryGetValue(waypoint, out Point2D startCell))
                    AddMove(moves, teamType.Script, startCell, firstDestination);
            }
        }

        return moves;
    }

    /// <summary>
    /// Follows a script from its first line and returns its destinations in the order in which a team reaches them.
    /// If the script repeats itself, the destination that closes the loop is included.
    /// </summary>
    /// <param name="getDestination">Returns the destination of an action, or null if the action has none.</param>
    public static List<Point2D> GetDestinations(Script script, Func<ScriptActionEntry, Point2D?> getDestination)
    {
        var destinations = new List<Point2D>();
        var visitedLines = new HashSet<int>();
        int line = 0;

        while (line >= 0 && line < script.Actions.Count)
        {
            ScriptActionEntry entry = script.Actions[line];
            bool isJump = entry.Action == JumpToLineActionIndex;
            Point2D? destination = isJump ? null : getDestination(entry);

            if (destination.HasValue)
                destinations.Add(destination.Value);

            if ((isJump || destination.HasValue) && !visitedLines.Add(line))
                break;

            // The parameter of the jump action starts counting at 1
            line = isJump ? entry.Argument - 1 : line + 1;
        }

        return destinations;
    }

    private static Point2D? GetDestination(Map map, Dictionary<int, Point2D> waypointCells, ScriptActionEntry entry)
    {
        TriggerParamType? paramType = map.EditorConfig.ScriptActions.GetValueOrDefault(entry.Action)?.ParamType;

        if (paramType == TriggerParamType.Waypoint)
            return waypointCells.TryGetValue(entry.Argument, out Point2D waypointCell) ? waypointCell : null;

        if (paramType == TriggerParamType.Cell)
        {
            // Cell arguments are written as Y * 1000 + X
            var cell = new Point2D(entry.Argument % 1000, entry.Argument / 1000);
            return map.GetTile(cell) == null ? null : cell;
        }

        return null;
    }

    /// <summary>
    /// Returns the waypoints where triggers create teams, by the ID of the TeamType.
    /// The waypoint is null if the trigger action uses the waypoint of the TeamType.
    /// </summary>
    private static ILookup<string, string> GetTeamStartsFromTriggers(Map map)
    {
        var starts = new HashSet<(string TeamTypeId, string Waypoint)>();

        foreach (TriggerAction action in map.Triggers.SelectMany(trigger => trigger.Actions))
        {
            if (!map.EditorConfig.TriggerActionTypes.TryGetValue(action.ActionIndex, out TriggerActionType actionType))
                continue;

            int teamTypeIndex = Array.FindIndex(actionType.Parameters, param => param?.TriggerParamType == TriggerParamType.TeamType);
            int waypointIndex = Array.FindIndex(actionType.Parameters, param => param?.TriggerParamType == TriggerParamType.WaypointZZ);

            if (teamTypeIndex < 0)
                continue;

            if (waypointIndex > -1)
                starts.Add((action.Parameters[teamTypeIndex], action.Parameters[waypointIndex]));
            else if (action.ActionIndex is CreateTeamActionIndex or ReinforcementActionIndex)
                starts.Add((action.Parameters[teamTypeIndex], null));
        }

        return starts.ToLookup(start => start.TeamTypeId, start => start.Waypoint);
    }

    private static void AddMove(Dictionary<ScriptedMove, List<Script>> moves, Script script, Point2D start, Point2D end)
    {
        if (start == end)
            return;

        var move = new ScriptedMove(start, end);

        if (!moves.TryGetValue(move, out List<Script> scripts))
        {
            scripts = new List<Script>();
            moves.Add(move, scripts);
        }

        if (!scripts.Contains(script))
            scripts.Add(script);
    }
}
