using MapEditorLibrary.Models;
using MapEditorLibrary.Mutations;
using MapEditorLibrary.Mutations.Classes;
using Rampastring.XNAUI;
using Rampastring.XNAUI.XNAControls;
using System;
using System.Collections.Generic;
using System.Globalization;
using TSMapEditor.UI.Controls;

namespace TSMapEditor.UI.Windows;

/// <summary>
/// A window that allows the user to edit the waypoints of a cell.
/// </summary>
public class WaypointOptionsWindow : INItializableWindow
{
    public WaypointOptionsWindow(WindowManager windowManager, Map map, MutationManager mutationManager, IMutationTarget mutationTarget) : base(windowManager)
    {
        this.map = map;
        this.mutationManager = mutationManager;
        this.mutationTarget = mutationTarget;
    }

    private readonly Map map;
    private readonly MutationManager mutationManager;
    private readonly IMutationTarget mutationTarget;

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

        FindChild<EditorButton>("btnOK").LeftClick += BtnOK_LeftClick;
    }

    private void DdWaypoint_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (ddWaypoint.SelectedItem == null)
            return;

        var waypoint = (Waypoint)ddWaypoint.SelectedItem.Tag;
        ddWaypointColor.SelectedIndex = Math.Max(0, ddWaypointColor.Items.FindIndex(item => (string)item.Tag == waypoint.EditorColor));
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
