using Microsoft.Xna.Framework;
using Rampastring.Tools;

namespace MapEditorLibrary.Misc;

public static class INIExtension
{
    /// <summary>
    /// Performs an action for every value of an INI section.
    /// </summary>
    public static void DoForEveryValueInSection(this IniFile iniFile, string sectionName, Action<string> action)
    {
        var section = iniFile.GetSection(sectionName);
        if (section == null)
            return;

        foreach (var kvp in section.Keys)
        {
            if (string.IsNullOrWhiteSpace(kvp.Value))
                continue;

            action(kvp.Value);
        }
    }

    public static Color GetColorValue(this IniSection iniSection, string keyName, Color defaultValue, bool includeAlpha = false)
    {
        return Helpers.ColorFromString(iniSection.GetStringValue(keyName, Helpers.ColorToString(defaultValue, includeAlpha)));
    }

    /// <summary>
    /// Reads a fraction that can be written either as a percentage ("50%") or as a plain number ("0.5"), like the game does.
    /// </summary>
    public static double GetPercentageValue(this IniSection iniSection, string keyName, double defaultValue)
    {
        string value = iniSection.GetStringValue(keyName, string.Empty).Trim();

        if (value.EndsWith('%'))
            return Conversions.DoubleFromString(value.TrimEnd('%'), defaultValue * 100.0) / 100.0;

        return Conversions.DoubleFromString(value, defaultValue);
    }
}
