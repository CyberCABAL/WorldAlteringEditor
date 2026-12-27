using Rampastring.Tools;
using Microsoft.Xna.Framework;
using System.Globalization;
using MapEditorLibrary.Models.Enums;
using MapEditorLibrary.Misc;
using MapEditorLibrary.GameMath;

namespace MapEditorLibrary.Models;

public class Waypoint : AbstractObject, IMovable
{
    /// <summary>
    /// The color of waypoints that neither have a color of their own nor get one from their users.
    /// </summary>
    public static readonly Color DefaultColor = Color.Fuchsia;

    /// <summary>
    /// "None" keeps a waypoint in the default color, no matter what uses it.
    /// </summary>
    public static NamedColor[] SupportedColors = [new NamedColor("None", DefaultColor), .. NamedColors.GenericSupportedNamedColors];

    private const int Coefficient = 1000;

    public int Identifier { get; set; }
    public Point2D Position { get; set; }

    private string _editorColor;
    /// <summary>
    /// Editor-only. The color of the waypoint in the UI.
    /// If null, the color is automatic. Use <see cref="WaypointColors.GetInheritedColors"/>
    /// to get the color that it takes from the triggers, scripts and TeamTypes that use it.
    /// </summary>
    public string EditorColor
    {
        get => _editorColor;
        set
        {
            _editorColor = value;

            if (_editorColor != null)
            {
                int index = Array.FindIndex(SupportedColors, c => c.Name == value);
                if (index > -1)
                    XNAColor = SupportedColors[index].Value;
                else
                    // Only allow assigning colors that actually exist in the color table
                    _editorColor = null;
            }
        }
    }

    public Color XNAColor;

    public bool IsOnBridge() => false;

    public static Waypoint ParseWaypoint(string id, string coordsString)
    {
        int waypointIndex = Conversions.IntFromString(id, -1);

        if (waypointIndex < 0 || waypointIndex > Constants.MaxWaypoint)
        {
            Logger.Log("Waypoint.Read: invalid waypoint index " + waypointIndex);
            return null;
        }

        Point2D? coords = Helpers.CoordStringToPoint(coordsString);
        if (coords == null)
            return null;

        return new Waypoint() { Identifier = waypointIndex, Position = coords.Value };
    }

    public void ParseEditorInfo(IniFile iniFile)
    {
        EditorColor = iniFile.GetStringValue("EditorWaypointInfo", Identifier.ToString(CultureInfo.InvariantCulture), null);
    }

    public void WriteToIniFile(IniFile iniFile)
    {
        int tileIndex = Position.Y * 1000 + Position.X;
        iniFile.SetIntValue("Waypoints", Identifier.ToString(), tileIndex);

        // Write entry to [EditorWaypointInfo]
        if (EditorColor != null)
            iniFile.SetStringValue("EditorWaypointInfo", Identifier.ToString(CultureInfo.InvariantCulture), EditorColor);
    }

    public override RTTIType WhatAmI() => RTTIType.Waypoint;
}
