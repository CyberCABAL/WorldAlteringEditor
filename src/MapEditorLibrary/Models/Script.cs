using Rampastring.Tools;
using Microsoft.Xna.Framework;
using MapEditorLibrary.Misc;

namespace MapEditorLibrary.Models;

public class ScriptActionEntry
{
    public ScriptActionEntry() { }

    public ScriptActionEntry(int action, int argument)
    {
        Action = action;
        Argument = argument;
    }

    public int Action { get; set; }
    public int Argument { get; set; }

    /// <summary>
    /// Editor-only. If the script is a linked copy, the entry of the main script that this entry follows.
    /// See <see cref="ScriptLinks"/>.
    /// </summary>
    public ScriptActionEntry LinkedEntry { get; set; }

    /// <summary>
    /// Editor-only. If the script is a linked copy, whether this entry has its own parameter
    /// instead of following the main script.
    /// </summary>
    public bool IsArgumentOverridden { get; set; }

    public static ScriptActionEntry ParseScriptActionEntry(string data)
    {
        string[] parts = data.Split(',');
        if (parts.Length != 2)
            return null;

        int action = Conversions.IntFromString(parts[0], -1);
        if (action < 0)
            return null;

        int argument = Conversions.IntFromString(parts[1], -1);

        return new ScriptActionEntry() { Action = action, Argument = argument };
    }

    /// <summary>
    /// Creates and returns a clone of this entry. The clone is not linked to another entry.
    /// </summary>
    public ScriptActionEntry Clone() => new ScriptActionEntry(Action, Argument);
}

public class Script : IIDContainer
{
    public Script(string iniName)
    {
        ININame = iniName;
    }

    private string _editorColor;
    /// <summary>
    /// Editor-only. The color of the script in the UI.
    /// If null, the script has no color of its own. Use <see cref="Map.GetScriptUIColor(Script)"/>
    /// to get the color that the script should be displayed with.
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
                {
                    XNAColor = SupportedColors[index].Value;
                }
                else
                {
                    // Only allow assigning colors that actually exist in the color table
                    _editorColor = null;
                }
            }
        }
    }

    public static NamedColor[] SupportedColors => NamedColors.GenericSupportedNamedColors;

    public Color XNAColor;

    public string GetInternalID() => ININame;
    public void SetInternalID(string id) => ININame = id;

    public string ININame { get; private set; }

    public string Name { get; set; }

    public List<ScriptActionEntry> Actions = new List<ScriptActionEntry>();

    /// <summary>
    /// Editor-only. If this script is a linked copy, the script that it follows. Otherwise null.
    /// See <see cref="ScriptLinks"/>.
    /// </summary>
    public Script LinkedMain { get; set; }

    /// <summary>
    /// Editor-only. If this script is a linked copy, whether it has its own editor color
    /// instead of following the main script.
    /// </summary>
    public bool IsColorOverridden { get; set; }

    /// <summary>
    /// Creates and returns a clone of this script. The clone is not linked to another script.
    /// </summary>
    /// <param name="iniName">The INI name of the cloned script.</param>
    /// <returns>The created script.</returns>
    public Script Clone(string iniName)
    {
        var script = new Script(iniName);
        script.Name = Helpers.GetNameForClone(Name);
        script.EditorColor = EditorColor;

        foreach (var action in Actions)
        {
            script.Actions.Add(new ScriptActionEntry() 
            { 
                Action = action.Action, 
                Argument = action.Argument 
            });
        }

        return script;
    }

    public void WriteToIniSection(IniSection scriptSection)
    {
        for (int i = 0; i < Actions.Count; i++)
        {
            scriptSection.SetStringValue(i.ToString(), $"{Actions[i].Action},{Actions[i].Argument}");
        }

        scriptSection.SetStringValue("Name", Name);
    }

    public void WriteEditorProperties(IniFile iniFile)
    {
        if (EditorColor == null)
            return;

        iniFile.SetStringValue("EditorScriptInfo", ININame, EditorColor);
    }

    public static Script ParseScript(string id, IniSection scriptSection)
    {
        if (string.IsNullOrWhiteSpace(id) || scriptSection == null)
            return null;

        var script = new Script(id);
        script.Name = scriptSection.GetStringValue("Name", string.Empty);

        int i = 0;
        while (true)
        {
            if (!scriptSection.KeyExists(i.ToString()))
                break;

            var scriptActionEntry = ScriptActionEntry.ParseScriptActionEntry(scriptSection.GetStringValue(i.ToString(), "-1,-1"));
            if (scriptActionEntry != null)
                script.Actions.Add(scriptActionEntry);

            i++;
        }

        return script;
    }
}
