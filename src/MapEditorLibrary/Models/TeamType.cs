using MapEditorLibrary.Misc;
using MapEditorLibrary.Models.Enums;
using Microsoft.Xna.Framework;
using Rampastring.Tools;
using System.Text;

namespace MapEditorLibrary.Models;

public class TeamType : AbstractObject, IIDContainer, IHintable
{
    public TeamType(string iniName)
    {
        ININame = iniName;
    }

    public string GetInternalID() => ININame;
    public void SetInternalID(string id) => ININame = id;

    public string ININame { get; private set; }

    public string Name { get; set; }
    public int Group { get; set; } = -1;
    public HouseType HouseType { get; set; }
    public Script Script { get; set; }
    public TaskForce TaskForce { get; set; }
    public Tag Tag { get; set; }
    public int Max { get; set; }
    public int Priority { get; set; }
    public string Waypoint { get; set; }
    public string TransportWaypoint { get; set; }
    public int? MindControlDecision { get; set; }
    public int TechLevel { get; set; }
    public int VeteranLevel { get; set; } = 1;

    [INI(false)]
    public List<string> EnabledTeamTypeFlags { get; private set; } = new List<string>();

    [INI(false)]
    public bool IsGlobalTeamType { get; set; }

    /// <summary>
    /// The keys of the TeamType's INI section that the editor does not handle,
    /// such as keys added by Ares or Phobos. They are written back as they were read.
    /// </summary>
    [INI(false)]
    public List<KeyValuePair<string, string>> UnknownKeys { get; private set; } = new List<KeyValuePair<string, string>>();

    /// <summary>
    /// Editor-only. If this TeamType is a linked copy, the TeamType that it follows. Otherwise null.
    /// See <see cref="TeamTypeLinks"/>.
    /// </summary>
    [INI(false)]
    public TeamType LinkedMain { get; set; }

    /// <summary>
    /// Editor-only. If this TeamType is a linked copy, the names of the values
    /// that it does not take from the main TeamType.
    /// </summary>
    [INI(false)]
    public HashSet<string> OverriddenValues { get; private set; } = new HashSet<string>();

    public bool IsFlagEnabled(string flagName) => EnabledTeamTypeFlags.Contains(flagName);

    public string GetDisplayName() => IsGlobalTeamType ? Translate("TeamTypes.Global", "(global) ") + Name : Name;

    public void EnableFlag(string flagName)
    {
        if (IsFlagEnabled(flagName))
            return;

        EnabledTeamTypeFlags.Add(flagName);
    }

    public void DisableFlag(string flagName)
    {
        EnabledTeamTypeFlags.Remove(flagName);
    }

    public string GetHeaderText() => Name;

    public string GetHintText()
    {
        var stringBuilder = new StringBuilder();
        stringBuilder.Append(string.Format(Translate(this, "GetHintText.Owner", "Owner: {0}"), HouseType == null ? Constants.NoneValue2 : HouseType.ININame));
        stringBuilder.Append(Environment.NewLine + Environment.NewLine);
        stringBuilder.Append(string.Format(Translate(this, "GetHintText.Script", "Script: {0}"), Script == null ? Constants.NoneValue2 : Script.Name));
        stringBuilder.Append(Environment.NewLine + Environment.NewLine);

        if (Tag != null)
        {
            stringBuilder.Append(string.Format(Translate(this, "GetHintText.Tag", "Tag: {0}"), Tag.Name));
            stringBuilder.Append(Environment.NewLine + Environment.NewLine);
        }

        stringBuilder.Append(string.Format(Translate(this, "GetHintText.Waypoint", "Waypoint: {0}"), string.IsNullOrWhiteSpace(Waypoint) ? Constants.NoneValue2 : Helpers.GetWaypointNumberFromAlphabeticalString(Waypoint)));

        if (Constants.IsRA2YR)
        {
            stringBuilder.Append(Environment.NewLine + Environment.NewLine);
            stringBuilder.Append(string.Format(Translate(this, "GetHintText.TransportWaypoint", "TransportWaypoint: {0}"), string.IsNullOrWhiteSpace(TransportWaypoint) ? Constants.NoneValue2 : Helpers.GetWaypointNumberFromAlphabeticalString(TransportWaypoint)));
        }

        stringBuilder.Append(Environment.NewLine + Environment.NewLine);

        if (VeteranLevel > 1)
        {
            stringBuilder.Append(string.Format(Translate(this, "GetHintText.VeteranLevel", "Veteran Level: {0}"), VeteranLevel > 2 ?
                Translate(this, "GetHintText.Elite", "Elite") :
                Translate(this, "GetHintText.Veteran", "Veteran")));
            stringBuilder.Append(Environment.NewLine + Environment.NewLine);
        }

        if (TaskForce == null)
        {
            stringBuilder.Append(Translate(this, "GetHintText.NoTaskForce", "No TaskForce set"));
        }
        else
        {
            stringBuilder.Append(TaskForce.GetHintText());
        }

        stringBuilder.Append(Environment.NewLine + Environment.NewLine);
        AppendFlag(stringBuilder, nameof(Max), Max);
        EnabledTeamTypeFlags.ForEach(s => AppendFlag(stringBuilder, s, true));

        return stringBuilder.ToString();
    }

    private void AppendFlag<T>(StringBuilder stringBuilder, string name, T flagValue, T defValue = default) where T : struct
    {
        if (!flagValue.Equals(defValue))
        {
            if (flagValue.GetType() == typeof(bool))
            {
                // Bool fields are only listed if their value is 'true', so just telling their name is enough
                stringBuilder.Append(name);
                stringBuilder.Append(Environment.NewLine);
            }
            else
            {
                stringBuilder.Append(name + ": " + flagValue.ToString());
                stringBuilder.Append(Environment.NewLine);
            }
        }
    }

    /// <summary>
    /// Creates and returns a clone of this TeamType. The clone is not linked to another TeamType.
    /// </summary>
    /// <param name="iniName">The INI name of the created TeamType.</param>
    public TeamType Clone(string iniName)
    {
        var clone = MemberwiseClone() as TeamType;
        clone.ININame = iniName;
        clone.Name = Helpers.GetNameForClone(Name);

        clone.EnabledTeamTypeFlags = new List<string>(EnabledTeamTypeFlags);
        clone.UnknownKeys = new List<KeyValuePair<string, string>>(UnknownKeys);
        clone.LinkedMain = null;
        clone.OverriddenValues = new HashSet<string>();

        return clone;
    }

    /// <summary>
    /// Stores the keys of the TeamType's INI section that the editor does not handle,
    /// so that saving the TeamType does not remove them.
    /// </summary>
    /// <param name="iniSection">The INI section the TeamType was read from.</param>
    /// <param name="teamTypeFlags">The TeamType flags that the editor handles.</param>
    public void ReadUnknownKeys(IniSection iniSection, List<TeamTypeFlag> teamTypeFlags)
    {
        var unknownKeysSection = iniSection.Clone(iniSection.SectionName);
        ErasePropertiesFromIniSection(unknownKeysSection);
        unknownKeysSection.RemoveKey("House");
        unknownKeysSection.RemoveKey("Script");
        unknownKeysSection.RemoveKey("TaskForce");
        unknownKeysSection.RemoveKey("Tag");
        teamTypeFlags.ForEach(flag => unknownKeysSection.RemoveKey(flag.Name));

        UnknownKeys = new List<KeyValuePair<string, string>>(unknownKeysSection.Keys);
    }

    public void WriteToIniSection(IniSection iniSection, List<TeamTypeFlag> teamTypeFlags)
    {
        // This cuts it for all properties of standard types
        WritePropertiesToIniSection(iniSection);

        if (HouseType != null)
            iniSection.SetStringValue("House", HouseType.ININame);
        else
            iniSection.SetStringValue("House", Constants.NoneValue1);

        if (Script != null)
            iniSection.SetStringValue("Script", Script.ININame);

        if (TaskForce != null)
            iniSection.SetStringValue("TaskForce", TaskForce.ININame);

        if (Tag != null)
            iniSection.SetStringValue("Tag", Tag.ID);

        teamTypeFlags.ForEach(flag =>
        {
            iniSection.SetBooleanValue(flag.Name, IsFlagEnabled(flag.Name), BooleanStringStyle.YESNO_LOWERCASE);
        });

        UnknownKeys.ForEach(kvp => iniSection.SetStringValue(kvp.Key, kvp.Value));
    }

    public void WriteEditorProperties(IniFile iniFile)
    {
        if (EditorColor == null)
            return;

        iniFile.SetStringValue("EditorTeamTypeInfo", ININame, EditorColor);
    }

    public override RTTIType WhatAmI()
    {
        return RTTIType.TeamType;
    }

    public static NamedColor[] SupportedColors => NamedColors.GenericSupportedNamedColors;

    private string _editorColor;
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
                {
                    EditorColorValue = SupportedColors[index].Value;
                }
                else
                {
                    // Only allow assigning colors that actually exist in the color table
                    _editorColor = null;
                }
            }
        }
    }

    private Color EditorColorValue;
    public Color GetXNAColor() 
    {
        if (EditorColor != null) 
            return EditorColorValue;

        return Helpers.GetHouseTypeUITextColor(HouseType);
    }
}
