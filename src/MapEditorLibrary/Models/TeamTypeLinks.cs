using Rampastring.Tools;

namespace MapEditorLibrary.Models;

/// <summary>
/// Handles linked copies of TeamTypes.
///
/// A linked copy follows another TeamType, its main TeamType: every value that the copy does not override
/// is the same as in the main TeamType. Only the name always belongs to the copy itself.
/// The links only exist in the editor. The map always contains the complete data of every TeamType.
///
/// Values are identified by the name of their property in <see cref="TeamType"/>, or by the name of the TeamType flag.
/// Links are only one level deep: the main TeamType of a linked copy is never a linked copy itself.
/// </summary>
public static class TeamTypeLinks
{
    private sealed record LinkedProperty(Func<TeamType, object> Get, Action<TeamType, object> Set);

    private const string SectionName = "EditorTeamTypeLinks";

    private static readonly Dictionary<string, LinkedProperty> properties = new()
    {
        { nameof(TeamType.VeteranLevel), new(teamType => teamType.VeteranLevel, (teamType, value) => teamType.VeteranLevel = (int)value) },
        { nameof(TeamType.HouseType), new(teamType => teamType.HouseType, (teamType, value) => teamType.HouseType = (HouseType)value) },
        { nameof(TeamType.Priority), new(teamType => teamType.Priority, (teamType, value) => teamType.Priority = (int)value) },
        { nameof(TeamType.Max), new(teamType => teamType.Max, (teamType, value) => teamType.Max = (int)value) },
        { nameof(TeamType.TechLevel), new(teamType => teamType.TechLevel, (teamType, value) => teamType.TechLevel = (int)value) },
        { nameof(TeamType.MindControlDecision), new(teamType => teamType.MindControlDecision, (teamType, value) => teamType.MindControlDecision = (int?)value) },
        { nameof(TeamType.EditorColor), new(teamType => teamType.EditorColor, (teamType, value) => teamType.EditorColor = (string)value) },
        { nameof(TeamType.Group), new(teamType => teamType.Group, (teamType, value) => teamType.Group = (int)value) },
        { nameof(TeamType.Waypoint), new(teamType => teamType.Waypoint, (teamType, value) => teamType.Waypoint = (string)value) },
        { nameof(TeamType.TransportWaypoint), new(teamType => teamType.TransportWaypoint, (teamType, value) => teamType.TransportWaypoint = (string)value) },
        { nameof(TeamType.TaskForce), new(teamType => teamType.TaskForce, (teamType, value) => teamType.TaskForce = (TaskForce)value) },
        { nameof(TeamType.Script), new(teamType => teamType.Script, (teamType, value) => teamType.Script = (Script)value) },
        { nameof(TeamType.Tag), new(teamType => teamType.Tag, (teamType, value) => teamType.Tag = (Tag)value) },
    };

    public static List<TeamType> GetCopies(IEnumerable<TeamType> teamTypes, TeamType main) => teamTypes.Where(teamType => teamType.LinkedMain == main).ToList();

    /// <summary>
    /// Creates a new linked copy of a TeamType. If the TeamType is a linked copy itself,
    /// the new copy is linked to the same main TeamType and starts with the same overrides.
    /// </summary>
    public static TeamType CreateCopy(TeamType source, string iniName)
    {
        TeamType copy = source.Clone(iniName);
        copy.LinkedMain = source.LinkedMain ?? source;
        copy.OverriddenValues.UnionWith(source.OverriddenValues);
        return copy;
    }

    /// <summary>
    /// Makes a TeamType a linked copy of another TeamType.
    /// The TeamType keeps its values: those that differ become overrides.
    /// </summary>
    public static void Link(TeamType copy, TeamType main)
    {
        if (copy == main)
            throw new ArgumentException("A TeamType cannot be linked to itself.");

        if (main.LinkedMain != null)
            throw new ArgumentException("A linked copy cannot be the main TeamType of another TeamType.");

        copy.LinkedMain = main;
        copy.OverriddenValues.UnionWith(GetValueNames(copy, main).Where(name => !HasSameValue(copy, main, name)));
    }

    /// <summary>
    /// Links a TeamType to another TeamType. If the TeamType has linked copies, they are linked to the same main TeamType,
    /// because links are only one level deep.
    /// </summary>
    public static void LinkWithCopies(IEnumerable<TeamType> teamTypes, TeamType teamType, TeamType main)
    {
        List<TeamType> newCopies = GetCopies(teamTypes, teamType);
        newCopies.Add(teamType);

        foreach (TeamType copy in newCopies)
        {
            Unlink(copy);
            Link(copy, main);
        }
    }

    /// <summary>
    /// Turns a linked copy into an independent TeamType. The TeamType keeps all of its current values.
    /// </summary>
    public static void Unlink(TeamType copy)
    {
        copy.LinkedMain = null;
        copy.OverriddenValues.Clear();
    }

    /// <summary>
    /// Passes all values of a main TeamType on to its linked copies, except for values that they override.
    /// Needs to be called after the main TeamType has been changed.
    /// </summary>
    public static void SyncCopies(IEnumerable<TeamType> teamTypes, TeamType main)
    {
        foreach (TeamType copy in GetCopies(teamTypes, main))
        {
            foreach (string name in GetValueNames(copy, main).Where(name => !copy.OverriddenValues.Contains(name)).ToList())
                SetValue(copy, name, GetValue(main, name));
        }
    }

    /// <summary>
    /// Needs to be called after a value of a TeamType has been changed by the user. In a linked copy,
    /// the value becomes an override. In a main TeamType, the value is passed on to the linked copies.
    /// </summary>
    public static void HandleValueChanged(IEnumerable<TeamType> teamTypes, TeamType teamType, string name)
    {
        if (teamType.LinkedMain != null)
            teamType.OverriddenValues.Add(name);
        else
            SyncCopies(teamTypes, teamType);
    }

    /// <summary>
    /// Makes a value of a linked copy follow the main TeamType again.
    /// </summary>
    public static void ResetValue(TeamType copy, string name)
    {
        SetValue(copy, name, GetValue(copy.LinkedMain, name));
        copy.OverriddenValues.Remove(name);
    }

    /// <summary>
    /// Gives a value of a linked copy to its main TeamType, and through that to
    /// all other linked copies that do not override it.
    /// </summary>
    public static void ApplyValueToMain(IEnumerable<TeamType> teamTypes, TeamType copy, string name)
    {
        SetValue(copy.LinkedMain, name, GetValue(copy, name));
        copy.OverriddenValues.Remove(name);
        SyncCopies(teamTypes, copy.LinkedMain);
    }

    /// <summary>
    /// Needs to be called after a TeamType has been removed. If it had linked copies,
    /// the first one becomes the main TeamType of the others.
    /// </summary>
    /// <param name="teamTypes">The remaining TeamTypes.</param>
    public static void HandleRemoved(IEnumerable<TeamType> teamTypes, TeamType removed)
    {
        List<TeamType> copies = GetCopies(teamTypes, removed);
        if (copies.Count == 0)
            return;

        TeamType newMain = copies[0];
        Unlink(newMain);

        for (int i = 1; i < copies.Count; i++)
            Link(copies[i], newMain);
    }

    /// <summary>
    /// Brings links up to date after the contents of TeamTypes have been replaced from outside the TeamType editor.
    /// Replaced linked copies keep their new contents: values that differ from the main TeamType become overrides.
    /// Replaced main TeamTypes pass their new contents on to all linked copies that have not been replaced themselves.
    /// </summary>
    public static void HandleReplaced(IReadOnlyCollection<TeamType> teamTypes, IReadOnlyCollection<TeamType> replaced)
    {
        foreach (TeamType copy in replaced.Where(teamType => teamType.LinkedMain != null))
            Link(copy, copy.LinkedMain);

        foreach (TeamType main in replaced.Where(teamType => teamType.LinkedMain == null))
            SyncCopies(teamTypes, main);
    }

    public static object GetValue(TeamType teamType, string name) =>
        properties.TryGetValue(name, out LinkedProperty property) ? property.Get(teamType) : teamType.IsFlagEnabled(name);

    private static void SetValue(TeamType teamType, string name, object value)
    {
        if (properties.TryGetValue(name, out LinkedProperty property))
            property.Set(teamType, value);
        else if ((bool)value)
            teamType.EnableFlag(name);
        else
            teamType.DisableFlag(name);
    }

    private static bool HasSameValue(TeamType first, TeamType second, string name)
    {
        object firstValue = GetValue(first, name);
        object secondValue = GetValue(second, name);

        // An undefined text value is the same as an empty one
        if (firstValue is string or null && secondValue is string or null)
            return ((string)firstValue ?? string.Empty) == ((string)secondValue ?? string.Empty);

        return Equals(firstValue, secondValue);
    }

    /// <summary>
    /// Returns the names of all values that can be different in two TeamTypes.
    /// </summary>
    private static IEnumerable<string> GetValueNames(TeamType first, TeamType second) =>
        properties.Keys.Concat(first.EnabledTeamTypeFlags.Union(second.EnabledTeamTypeFlags));

    /// <summary>
    /// Writes links as "copy ID=main ID,overrides".
    /// Values that differ from the main TeamType always count as overrides when the map is loaded,
    /// so only overrides that currently have the same value as the main TeamType need to be listed.
    /// </summary>
    public static void WriteLinks(List<TeamType> teamTypes, IniFile iniFile)
    {
        iniFile.RemoveSection(SectionName);

        List<TeamType> copies = teamTypes.FindAll(teamType => teamType.LinkedMain != null);
        if (copies.Count == 0)
            return;

        var section = new IniSection(SectionName);
        iniFile.AddSection(section);

        foreach (TeamType copy in copies)
        {
            var sameValueOverrides = copy.OverriddenValues.Where(name => HasSameValue(copy, copy.LinkedMain, name)).Order();
            section.SetStringValue(copy.ININame, string.Join(',', sameValueOverrides.Prepend(copy.LinkedMain.ININame)));
        }
    }

    /// <summary>
    /// Reads links. The TeamType data always takes priority: a link to a TeamType that no longer exists is ignored,
    /// and values that differ from the main TeamType are overrides, even if they were not when the map was saved.
    /// </summary>
    public static void ReadLinks(List<TeamType> teamTypes, IniFile iniFile)
    {
        IniSection section = iniFile.GetSection(SectionName);
        if (section == null)
            return;

        foreach (var kvp in section.Keys)
        {
            string[] values = kvp.Value.Split(',');
            TeamType copy = teamTypes.Find(teamType => teamType.ININame == kvp.Key);
            TeamType main = teamTypes.Find(teamType => teamType.ININame == values[0]);

            if (copy == null || main == null || copy == main || section.KeyExists(main.ININame))
            {
                Logger.Log($"Ignoring the link of TeamType {kvp.Key} to TeamType {values[0]}, because it does not fit the TeamTypes of the map.");
                continue;
            }

            Link(copy, main);
            copy.OverriddenValues.UnionWith(values.Skip(1));
        }
    }
}
