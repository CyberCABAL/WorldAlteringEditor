using MapEditorLibrary;
using MapEditorLibrary.Models;
using MapEditorLibrary.Models.Enums;
using MapEditorLibrary.Mutations;
using MapEditorLibrary.Mutations.Classes;
using Rampastring.XNAUI;
using Rampastring.XNAUI.XNAControls;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TSMapEditor.UI.Controls;

namespace TSMapEditor.UI.Windows;

/// <summary>
/// A window that allows the user to edit the waypoints of a cell.
/// </summary>
public class WaypointOptionsWindow : INItializableWindow
{
    public WaypointOptionsWindow(WindowManager windowManager, Map map, MutationManager mutationManager, IMutationTarget mutationTarget,
        ReferenceListWindow referenceListWindow) : base(windowManager)
    {
        this.map = map;
        this.mutationManager = mutationManager;
        this.mutationTarget = mutationTarget;
        this.referenceListWindow = referenceListWindow;
    }

    private readonly Map map;
    private readonly MutationManager mutationManager;
    private readonly IMutationTarget mutationTarget;
    private readonly ReferenceListWindow referenceListWindow;

    private XNADropDown ddWaypoint;
    private XNADropDown ddWaypointColor;

    public override void Initialize()
    {
        Name = nameof(WaypointOptionsWindow);
        base.Initialize();

        ddWaypoint = FindChild<XNADropDown>(nameof(ddWaypoint));
        ddWaypoint.SelectedIndexChanged += DdWaypoint_SelectedIndexChanged;

        ddWaypointColor = FindChild<XNADropDown>(nameof(ddWaypointColor));
        ddWaypointColor.AddItem(Translate(this, "AutomaticColor", "Automatic"));
        UIHelpers.AddColorOptionsToDropDown(Waypoint.SupportedColors, ddWaypointColor);

        FindChild<EditorButton>("btnViewReferences").LeftClick += BtnViewReferences_LeftClick;
        FindChild<EditorButton>("btnOK").LeftClick += BtnOK_LeftClick;
    }

    private void DdWaypoint_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (ddWaypoint.SelectedItem == null)
            return;

        var waypoint = (Waypoint)ddWaypoint.SelectedItem.Tag;
        ddWaypointColor.SelectedIndex = Math.Max(0, ddWaypointColor.Items.FindIndex(item => (string)item.Tag == waypoint.EditorColor));
    }

    private void BtnViewReferences_LeftClick(object sender, EventArgs e)
    {
        int waypoint = ((Waypoint)ddWaypoint.SelectedItem.Tag).Identifier;
        string waypointName = waypoint.ToString(CultureInfo.InvariantCulture);
        List<(string Text, object Target)> references = GetReferences(waypoint).ToList();

        // The game picks the places of random sounds from all waypoints of the map
        if (references.Count == 0 && waypoint <= WaypointLooks.LastRandomWaypoint)
            references.AddRange(GetRandomWaypointReferences());

        if (references.Count == 0)
        {
            EditorMessageBox.Show(WindowManager,
                Translate(this, "NoReferences.Title", "No references found"),
                string.Format(Translate(this, "NoReferences.Description",
                    "Waypoint {0} is not used by any Triggers, Scripts or TeamTypes, or by the game itself."), waypointName),
                MessageBoxButtons.OK);

            return;
        }

        referenceListWindow.Open(Translate("ReferenceListWindow.SourceType.Waypoint", "Waypoint"), waypointName, references);
    }

    private IEnumerable<(string Text, object Target)> GetReferences(int waypoint)
    {
        // TeamTypes and most trigger actions refer to waypoints with letters
        string letters = Helpers.WaypointNumberToAlphabeticalString(waypoint);

        bool IsReference(TriggerParamType? paramType, string value) => paramType switch
        {
            TriggerParamType.WaypointZZ => value == letters,
            TriggerParamType.Waypoint => int.TryParse(value, out int number) && number == waypoint,
            _ => false
        };

        string eventFormat = Translate("ReferenceListWindow.TriggerEvent", "Trigger \"{0}\" ({1}), event #{2} \"{3}\"");
        string actionFormat = Translate("ReferenceListWindow.TriggerAction", "Trigger \"{0}\" ({1}), action #{2} \"{3}\"");

        foreach (Trigger trigger in map.Triggers)
        {
            for (int i = 0; i < trigger.Conditions.Count; i++)
            {
                TriggerCondition condition = trigger.Conditions[i];

                if (map.EditorConfig.TriggerEventTypes.TryGetValue(condition.ConditionIndex, out var eventType) &&
                    eventType.Parameters.Where((param, index) => IsReference(param?.TriggerParamType, condition.Parameters[index])).Any())
                {
                    yield return (string.Format(eventFormat, trigger.Name, trigger.ID, i + 1, eventType.Name), trigger);
                }
            }

            for (int i = 0; i < trigger.Actions.Count; i++)
            {
                TriggerAction action = trigger.Actions[i];

                if (map.EditorConfig.TriggerActionTypes.TryGetValue(action.ActionIndex, out var actionType) &&
                    actionType.Parameters.Where((param, index) => IsReference(param?.TriggerParamType, action.Parameters[index])).Any())
                {
                    yield return (string.Format(actionFormat, trigger.Name, trigger.ID, i + 1, actionType.Name), trigger);
                }
            }
        }

        string scriptActionFormat = Translate("ReferenceListWindow.ScriptAction", "Script \"{0}\" ({1}), action #{2} \"{3}\"");

        // TeamTypes of the map can also use global scripts, which can't be opened
        foreach (Script script in map.Scripts.Union(map.TeamTypes.Where(teamType => teamType.Script != null).Select(teamType => teamType.Script)))
        {
            for (int i = 0; i < script.Actions.Count; i++)
            {
                if (map.EditorConfig.ScriptActions.TryGetValue(script.Actions[i].Action, out var scriptAction) &&
                    scriptAction.ParamType == TriggerParamType.Waypoint && script.Actions[i].Argument == waypoint)
                {
                    yield return (string.Format(scriptActionFormat, script.Name, script.ININame, i + 1, scriptAction.Name),
                        map.Scripts.Contains(script) ? script : null);
                }
            }
        }

        string teamTypeFormat = Translate("ReferenceListWindow.LocalTeamType", "Local TeamType \"{0}\" ({1})");
        string transportFormat = Translate(this, "TransportWaypoint", "Local TeamType \"{0}\" ({1}) as transport waypoint");

        foreach (TeamType teamType in map.TeamTypes)
        {
            if (teamType.Waypoint == letters)
                yield return (string.Format(teamTypeFormat, teamType.Name, teamType.ININame), teamType);

            if (teamType.TransportWaypoint == letters)
                yield return (string.Format(transportFormat, teamType.Name, teamType.ININame), teamType);
        }

        WaypointGameUsage gameUsage = WaypointLooks.GetGameUsage(map, waypoint);

        if (gameUsage.HasFlag(WaypointGameUsage.HomeCell))
            yield return (Translate(this, "HomeCell", "Camera Start in the Basic options"), map.Basic);
        else if (gameUsage.HasFlag(WaypointGameUsage.AltHomeCell))
            yield return (Translate(this, "AltHomeCell", "Alternative camera start, used if global variable 0 is set (AltHomeCell in [Basic])"), null);

        if (gameUsage.HasFlag(WaypointGameUsage.StartingLocation))
            yield return (string.Format(Translate(this, "StartingLocation", "Starting location of player {0}"), waypoint + 1), null);

        if (gameUsage.HasFlag(WaypointGameUsage.AircraftUnload))
            yield return (Translate(this, "AircraftUnload", "Fallback for unloading transport aircraft"), null);

        if (gameUsage.HasFlag(WaypointGameUsage.Reserved))
            yield return (Translate(this, "Reserved", "Reserved by the game"), null);
    }

    private IEnumerable<(string Text, object Target)> GetRandomWaypointReferences()
    {
        string format = Translate(this, "RandomWaypoint", "Trigger \"{0}\" ({1}), action #{2} \"{3}\" (picks a random waypoint)");

        foreach (Trigger trigger in map.Triggers)
        {
            for (int i = 0; i < trigger.Actions.Count; i++)
            {
                if (map.EditorConfig.TriggerActionTypes.TryGetValue(trigger.Actions[i].ActionIndex, out var actionType) &&
                    WaypointLooks.UsesAllWaypoints(actionType))
                {
                    yield return (string.Format(format, trigger.Name, trigger.ID, i + 1, actionType.Name), trigger);
                }
            }
        }
    }

    private void BtnOK_LeftClick(object sender, EventArgs e)
    {
        var waypoint = (Waypoint)ddWaypoint.SelectedItem.Tag;
        string color = (string)ddWaypointColor.SelectedItem.Tag;

        // The waypoint could have been deleted while this window was open
        if (map.Waypoints.Contains(waypoint) && waypoint.EditorColor != color)
            mutationManager.PerformMutation(new ChangeWaypointColorMutation(mutationTarget, waypoint.Identifier, color));

        Hide();
    }

    public void Open(List<Waypoint> waypoints)
    {
        ddWaypoint.SelectedIndex = -1;
        ddWaypoint.Items.Clear();
        waypoints.ForEach(waypoint => ddWaypoint.AddItem(new XNADropDownItem()
        {
            Text = waypoint.Identifier.ToString(CultureInfo.InvariantCulture),
            Tag = waypoint
        }));
        ddWaypoint.AllowDropDown = waypoints.Count > 1;
        ddWaypoint.SelectedIndex = 0;

        Show();
    }
}
