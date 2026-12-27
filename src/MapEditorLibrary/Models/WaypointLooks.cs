using MapEditorLibrary.Initialization;
using MapEditorLibrary.Models.Enums;
using Microsoft.Xna.Framework;

namespace MapEditorLibrary.Models;

/// <summary>
/// How a waypoint looks on the map because of the things that use it.
/// </summary>
/// <param name="InheritedColor">The color for the waypoint if it has none of its own. Null if its users don't agree on one.</param>
public readonly record struct WaypointLook(Color? InheritedColor, WaypointUsage Usage);

/// <summary>
/// Finds out how waypoints look from the triggers, scripts and TeamTypes that use them.
/// </summary>
public static class WaypointLooks
{
    /// <summary>
    /// Something that uses a waypoint.
    /// </summary>
    /// <param name="CustomColor">The color that the user has picked for it. Null if it has none.</param>
    /// <param name="HouseType">The house that it belongs to. Null if it has none.</param>
    /// <param name="IsUnowned">Whether it can't belong to a house, like a script that no TeamType uses.</param>
    /// <param name="Usage">What it uses the waypoint for.</param>
    private readonly record struct WaypointUser(Color? CustomColor, HouseType HouseType, bool IsUnowned = false, WaypointUsage Usage = WaypointUsage.Other);

    /// <summary>
    /// Returns the looks of all waypoints, by the number of the waypoint.
    /// If the users that have a custom color all have the same one, it is the inherited color.
    /// Otherwise, if all users belong to the same house, it is the color of the house.
    /// </summary>
    public static Dictionary<int, WaypointLook> GetLooks(IMap map)
    {
        var usersByWaypoint = new Dictionary<int, HashSet<WaypointUser>>();

        // TeamTypes and most trigger actions refer to waypoints with letters
        var waypointsByLetters = new Dictionary<string, int>();

        foreach (Waypoint waypoint in map.Waypoints)
        {
            usersByWaypoint.TryAdd(waypoint.Identifier, []);
            waypointsByLetters.TryAdd(Helpers.WaypointNumberToAlphabeticalString(waypoint.Identifier), waypoint.Identifier);
        }

        void AddUser(int waypoint, WaypointUser user)
        {
            if (usersByWaypoint.TryGetValue(waypoint, out HashSet<WaypointUser> users))
                users.Add(user);
        }

        void AddUserByLetters(string letters, WaypointUser user)
        {
            if (waypointsByLetters.TryGetValue(letters ?? string.Empty, out int waypoint))
                AddUser(waypoint, user);
        }

        void AddUserByParameter(TriggerParamType? paramType, string value, WaypointUser user)
        {
            if (paramType == TriggerParamType.WaypointZZ)
                AddUserByLetters(value, user);
            else if (paramType == TriggerParamType.Waypoint && int.TryParse(value, out int waypoint))
                AddUser(waypoint, user);
        }

        // The game picks the places of random sounds from all waypoints of the map
        var usageOfAllWaypoints = WaypointUsage.Unused;

        foreach (Trigger trigger in map.Triggers)
        {
            var user = new WaypointUser(trigger.EditorColor == null ? null : trigger.GetXNAColor(), trigger.HouseType);

            foreach (TriggerCondition condition in trigger.Conditions)
            {
                if (map.EditorConfig.TriggerEventTypes.TryGetValue(condition.ConditionIndex, out var eventType))
                {
                    for (int i = 0; i < eventType.Parameters.Length; i++)
                        AddUserByParameter(eventType.Parameters[i]?.TriggerParamType, condition.Parameters[i], user);
                }
            }

            foreach (TriggerAction action in trigger.Actions)
            {
                if (map.EditorConfig.TriggerActionTypes.TryGetValue(action.ActionIndex, out var actionType))
                {
                    var actionUser = user with { Usage = actionType.WaypointUsage };

                    if (actionType.WaypointUsage != WaypointUsage.Other && !Array.Exists(actionType.Parameters,
                        param => param?.TriggerParamType is TriggerParamType.Waypoint or TriggerParamType.WaypointZZ))
                    {
                        usageOfAllWaypoints |= actionType.WaypointUsage;
                    }

                    for (int i = 0; i < actionType.Parameters.Length; i++)
                        AddUserByParameter(actionType.Parameters[i]?.TriggerParamType, action.Parameters[i], actionUser);
                }
            }
        }

        foreach (TeamType teamType in map.TeamTypes)
        {
            var user = new WaypointUser(GetCustomColor(teamType), teamType.HouseType);
            AddUserByLetters(teamType.Waypoint, user);
            AddUserByLetters(teamType.TransportWaypoint, user);
        }

        // Scripts have no house, so they stand for the TeamTypes that use them.
        // TeamTypes of the map can also use global scripts.
        ILookup<Script, TeamType> teamTypesByScript = map.TeamTypes.Where(teamType => teamType.Script != null).ToLookup(teamType => teamType.Script);

        foreach (Script script in map.Scripts.Union(teamTypesByScript.Select(group => group.Key)))
        {
            Color? scriptColor = script.EditorColor == null ? null : script.XNAColor;
            WaypointUser[] users = teamTypesByScript[script]
                .Select(teamType => new WaypointUser(scriptColor ?? GetCustomColor(teamType), teamType.HouseType))
                .DefaultIfEmpty(new WaypointUser(scriptColor, null, IsUnowned: true))
                .ToArray();

            foreach (ScriptActionEntry entry in script.Actions)
            {
                if (map.EditorConfig.ScriptActions.TryGetValue(entry.Action, out var scriptAction) && scriptAction.ParamType == TriggerParamType.Waypoint)
                    Array.ForEach(users, user => AddUser(entry.Argument, user));
            }
        }

        bool isMultiplayer = map.IsLikelyMultiplayer();

        WaypointUsage GetUsage(int waypoint, HashSet<WaypointUser> users)
        {
            var usage = WaypointUsage.Unused;

            foreach (WaypointUser user in users)
                usage |= user.Usage;

            // The game itself uses some waypoints, without anything on the map referring to them:
            // the initial positions of the camera, the starting locations of players,
            // and the special waypoint where transport aircraft without a target of their own unload
            if (waypoint == map.Basic.HomeCell || waypoint == map.Basic.AltHomeCell)
                usage |= WaypointUsage.Camera;

            if ((isMultiplayer && waypoint < Constants.MultiplayerMaxPlayers) ||
                waypoint == (Constants.IsRA2YR ? Constants.RA2_WAYPT_SPECIAL : Constants.TS_WAYPT_SPECIAL))
                usage |= WaypointUsage.Other;

            return usage == WaypointUsage.Unused ? usageOfAllWaypoints : usage;
        }

        return usersByWaypoint.ToDictionary(pair => pair.Key, pair => new WaypointLook(GetColor(pair.Value), GetUsage(pair.Key, pair.Value)));
    }

    private static Color? GetCustomColor(TeamType teamType) => teamType.EditorColor == null ? null : teamType.GetXNAColor();

    private static Color? GetColor(HashSet<WaypointUser> users)
    {
        Color[] customColors = users.Where(user => user.CustomColor.HasValue).Select(user => user.CustomColor.Value).Distinct().ToArray();

        if (customColors.Length == 1)
            return customColors[0];

        HouseType[] houseTypes = users.Where(user => !user.IsUnowned).Select(user => user.HouseType).DistinctBy(houseType => houseType?.ININame).ToArray();

        return houseTypes.Length == 1 && houseTypes[0] != null ? Helpers.GetHouseTypeUITextColor(houseTypes[0]) : null;
    }
}
