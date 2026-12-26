using Rampastring.Tools;
using System.Globalization;

namespace MapEditorLibrary.Models;

/// <summary>
/// Handles linked copies of scripts.
///
/// A linked copy follows another script, its main script: it always has the same list of actions,
/// and every action parameter that the copy does not override has the same value as in the main script.
/// The links only exist in the editor. The map always contains the complete data of every script.
///
/// Links are only one level deep: the main script of a linked copy is never a linked copy itself.
/// </summary>
public static class ScriptLinks
{
    private const string SectionName = "EditorScriptLinks";
    private const string ColorKey = "Color";

    public static List<Script> GetCopies(IEnumerable<Script> scripts, Script main) => scripts.Where(script => script.LinkedMain == main).ToList();

    public static bool HasSameActions(Script first, Script second) =>
        first.Actions.Select(entry => entry.Action).SequenceEqual(second.Actions.Select(entry => entry.Action));

    /// <summary>
    /// Creates a new linked copy of a script. If the script is a linked copy itself,
    /// the new copy is linked to the same main script and starts with the same overrides.
    /// </summary>
    public static Script CreateCopy(Script source, string iniName)
    {
        Script copy = source.Clone(iniName);

        if (source.LinkedMain == null)
        {
            Link(copy, source);
            return copy;
        }

        copy.LinkedMain = source.LinkedMain;
        copy.IsColorOverridden = source.IsColorOverridden;

        for (int i = 0; i < source.Actions.Count; i++)
        {
            copy.Actions[i].LinkedEntry = source.Actions[i].LinkedEntry;
            copy.Actions[i].IsArgumentOverridden = source.Actions[i].IsArgumentOverridden;
        }

        return copy;
    }

    /// <summary>
    /// Makes a script a linked copy of another script. The script takes over the action list of the main script.
    /// Where the action lists match, the script keeps its own parameters: those that differ become overrides.
    /// </summary>
    public static void Link(Script copy, Script main)
    {
        if (copy == main)
            throw new ArgumentException("A script cannot be linked to itself.");

        if (main.LinkedMain != null)
            throw new ArgumentException("A linked copy cannot be the main script of another script.");

        int[] matches = MatchActions(main, copy);
        var newActions = new List<ScriptActionEntry>(main.Actions.Count);

        for (int i = 0; i < main.Actions.Count; i++)
        {
            ScriptActionEntry mainEntry = main.Actions[i];
            ScriptActionEntry entry = matches[i] > -1 ? copy.Actions[matches[i]] : mainEntry.Clone();

            entry.LinkedEntry = mainEntry;
            entry.IsArgumentOverridden |= entry.Argument != mainEntry.Argument;
            newActions.Add(entry);
        }

        copy.Actions.Clear();
        copy.Actions.AddRange(newActions);
        copy.IsColorOverridden |= copy.EditorColor != main.EditorColor;
        copy.LinkedMain = main;
    }

    /// <summary>
    /// Links a script to another script. If the script has linked copies, they are linked to the same main script,
    /// because links are only one level deep.
    /// </summary>
    public static void LinkWithCopies(IEnumerable<Script> scripts, Script script, Script main)
    {
        List<Script> newCopies = GetCopies(scripts, script);
        newCopies.Add(script);

        foreach (Script copy in newCopies)
        {
            Unlink(copy);
            Link(copy, main);
        }
    }

    /// <summary>
    /// Turns a linked copy into an independent script. The script keeps all of its current values.
    /// </summary>
    public static void Unlink(Script copy)
    {
        copy.LinkedMain = null;
        copy.IsColorOverridden = false;

        foreach (ScriptActionEntry entry in copy.Actions)
        {
            entry.LinkedEntry = null;
            entry.IsArgumentOverridden = false;
        }
    }

    /// <summary>
    /// Passes the action list and all values of a main script on to its linked copies, except for values that they override.
    /// Needs to be called after the main script has been changed.
    /// </summary>
    public static void SyncCopies(IEnumerable<Script> scripts, Script main)
    {
        foreach (Script copy in GetCopies(scripts, main))
        {
            var entries = copy.Actions.ToDictionary(entry => entry.LinkedEntry);
            copy.Actions.Clear();

            foreach (ScriptActionEntry mainEntry in main.Actions)
            {
                if (!entries.TryGetValue(mainEntry, out ScriptActionEntry entry))
                    entry = new ScriptActionEntry() { LinkedEntry = mainEntry };

                entry.Action = mainEntry.Action;

                if (!entry.IsArgumentOverridden)
                    entry.Argument = mainEntry.Argument;

                copy.Actions.Add(entry);
            }

            if (!copy.IsColorOverridden)
                copy.EditorColor = main.EditorColor;
        }
    }

    /// <summary>
    /// Sets the parameter of a script action. In a linked copy, the parameter becomes an override.
    /// In a main script, the parameter is passed on to the linked copies.
    /// </summary>
    public static void SetArgument(IEnumerable<Script> scripts, Script script, ScriptActionEntry entry, int argument)
    {
        if (entry.Argument == argument)
            return;

        entry.Argument = argument;

        if (script.LinkedMain != null)
            entry.IsArgumentOverridden = true;
        else
            SyncCopies(scripts, script);
    }

    /// <summary>
    /// Changes the type of an action in a script that is not a linked copy.
    /// </summary>
    /// <param name="keepOverrides">Whether linked copies keep their own parameters for the action.
    /// Should be false if the parameter of the new action has a different meaning.</param>
    public static void SetAction(IEnumerable<Script> scripts, Script script, ScriptActionEntry entry, int action, bool keepOverrides)
    {
        if (script.LinkedMain != null)
            throw new ArgumentException("The actions of a linked copy cannot be changed.");

        if (entry.Action == action)
            return;

        entry.Action = action;

        if (!keepOverrides)
        {
            foreach (Script copy in GetCopies(scripts, script))
                copy.Actions.Find(copyEntry => copyEntry.LinkedEntry == entry).IsArgumentOverridden = false;
        }

        SyncCopies(scripts, script);
    }

    /// <summary>
    /// Sets the editor color of a script, with the same rules as <see cref="SetArgument"/>.
    /// </summary>
    public static void SetColor(IEnumerable<Script> scripts, Script script, string color)
    {
        if (script.EditorColor == color)
            return;

        script.EditorColor = color;

        if (script.LinkedMain != null)
            script.IsColorOverridden = true;
        else
            SyncCopies(scripts, script);
    }

    /// <summary>
    /// Makes a parameter of a linked copy follow the main script again.
    /// </summary>
    public static void ResetArgument(ScriptActionEntry entry)
    {
        entry.Argument = entry.LinkedEntry.Argument;
        entry.IsArgumentOverridden = false;
    }

    /// <summary>
    /// Gives a parameter of a linked copy to its main script, and through that to
    /// all other linked copies that do not override it.
    /// </summary>
    public static void ApplyArgumentToMain(IEnumerable<Script> scripts, Script copy, ScriptActionEntry entry)
    {
        entry.LinkedEntry.Argument = entry.Argument;
        entry.IsArgumentOverridden = false;
        SyncCopies(scripts, copy.LinkedMain);
    }

    public static void ResetColor(Script copy)
    {
        copy.EditorColor = copy.LinkedMain.EditorColor;
        copy.IsColorOverridden = false;
    }

    public static void ApplyColorToMain(IEnumerable<Script> scripts, Script copy)
    {
        copy.LinkedMain.EditorColor = copy.EditorColor;
        copy.IsColorOverridden = false;
        SyncCopies(scripts, copy.LinkedMain);
    }

    /// <summary>
    /// Needs to be called after a script has been removed. If it had linked copies,
    /// the first one becomes the main script of the others.
    /// </summary>
    /// <param name="scripts">The remaining scripts.</param>
    public static void HandleRemoved(IEnumerable<Script> scripts, Script removed)
    {
        List<Script> copies = GetCopies(scripts, removed);
        if (copies.Count == 0)
            return;

        Script newMain = copies[0];
        Unlink(newMain);

        for (int i = 1; i < copies.Count; i++)
            Link(copies[i], newMain);
    }

    /// <summary>
    /// Brings links up to date after the contents of scripts have been replaced from outside the script editor.
    /// Replaced linked copies keep their new contents: parameters that differ from the main script become overrides,
    /// and copies with different actions are unlinked. Replaced main scripts pass their new contents on to
    /// all linked copies that have not been replaced themselves.
    /// </summary>
    public static void HandleReplaced(IReadOnlyCollection<Script> scripts, IReadOnlyCollection<Script> replaced)
    {
        foreach (Script copy in replaced.Where(script => script.LinkedMain != null))
        {
            if (HasSameActions(copy, copy.LinkedMain))
                Link(copy, copy.LinkedMain);
            else
                Unlink(copy);
        }

        foreach (Script main in replaced.Where(script => script.LinkedMain == null))
        {
            foreach (Script copy in GetCopies(scripts, main).Except(replaced))
            {
                // The entries of the main script are new objects, so find out which ones the copy's entries belong to
                int[] matches = MatchActions(main, copy);

                foreach (ScriptActionEntry entry in copy.Actions)
                    entry.LinkedEntry = null;

                for (int i = 0; i < matches.Length; i++)
                {
                    if (matches[i] > -1)
                        copy.Actions[matches[i]].LinkedEntry = main.Actions[i];
                }

                copy.Actions.RemoveAll(entry => entry.LinkedEntry == null);
            }

            SyncCopies(scripts, main);
        }
    }

    /// <summary>
    /// Finds the actions that two scripts have in common, in the same order (longest common subsequence).
    /// </summary>
    /// <returns>For each action of the main script, the index of the matching action in the copy, or -1 if there is none.</returns>
    private static int[] MatchActions(Script main, Script copy)
    {
        int mainCount = main.Actions.Count;
        int copyCount = copy.Actions.Count;
        var lengths = new int[mainCount + 1, copyCount + 1];

        for (int i = mainCount - 1; i >= 0; i--)
        {
            for (int j = copyCount - 1; j >= 0; j--)
            {
                lengths[i, j] = main.Actions[i].Action == copy.Actions[j].Action ?
                    lengths[i + 1, j + 1] + 1 :
                    Math.Max(lengths[i + 1, j], lengths[i, j + 1]);
            }
        }

        var matches = new int[mainCount];
        Array.Fill(matches, -1);

        int mainIndex = 0;
        int copyIndex = 0;

        while (mainIndex < mainCount && copyIndex < copyCount)
        {
            if (main.Actions[mainIndex].Action == copy.Actions[copyIndex].Action)
            {
                matches[mainIndex] = copyIndex;
                mainIndex++;
                copyIndex++;
            }
            else if (lengths[mainIndex + 1, copyIndex] >= lengths[mainIndex, copyIndex + 1])
            {
                mainIndex++;
            }
            else
            {
                copyIndex++;
            }
        }

        return matches;
    }

    /// <summary>
    /// Writes links as "copy ID=main ID,overrides".
    /// Values that differ from the main script always count as overrides when the map is loaded,
    /// so only overrides that currently have the same value as the main script need to be listed.
    /// </summary>
    public static void WriteLinks(List<Script> scripts, IniFile iniFile)
    {
        iniFile.RemoveSection(SectionName);

        List<Script> copies = scripts.FindAll(script => script.LinkedMain != null);
        if (copies.Count == 0)
            return;

        var section = new IniSection(SectionName);
        iniFile.AddSection(section);

        foreach (Script copy in copies)
        {
            var values = new List<string>() { copy.LinkedMain.ININame };

            if (copy.IsColorOverridden && copy.EditorColor == copy.LinkedMain.EditorColor)
                values.Add(ColorKey);

            for (int i = 0; i < copy.Actions.Count; i++)
            {
                ScriptActionEntry entry = copy.Actions[i];

                if (entry.IsArgumentOverridden && entry.Argument == entry.LinkedEntry.Argument)
                    values.Add(i.ToString(CultureInfo.InvariantCulture));
            }

            section.SetStringValue(copy.ININame, string.Join(',', values));
        }
    }

    /// <summary>
    /// Reads links. The script data always takes priority: a link that no longer fits it,
    /// for example because the map has been edited with another program, is ignored.
    /// </summary>
    public static void ReadLinks(List<Script> scripts, IniFile iniFile)
    {
        IniSection section = iniFile.GetSection(SectionName);
        if (section == null)
            return;

        foreach (var kvp in section.Keys)
        {
            string[] values = kvp.Value.Split(',');
            Script copy = scripts.Find(script => script.ININame == kvp.Key);
            Script main = scripts.Find(script => script.ININame == values[0]);

            if (copy == null || main == null || copy == main || section.KeyExists(main.ININame) || !HasSameActions(copy, main))
            {
                Logger.Log($"Ignoring the link of script {kvp.Key} to script {values[0]}, because it does not fit the scripts of the map.");
                continue;
            }

            Link(copy, main);

            foreach (string value in values.Skip(1))
            {
                if (value == ColorKey)
                    copy.IsColorOverridden = true;
                else if (int.TryParse(value, CultureInfo.InvariantCulture, out int index) && index >= 0 && index < copy.Actions.Count)
                    copy.Actions[index].IsArgumentOverridden = true;
            }
        }
    }
}
