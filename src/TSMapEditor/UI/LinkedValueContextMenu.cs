using Microsoft.Xna.Framework;
using Rampastring.XNAUI;
using System;

namespace TSMapEditor.UI;

/// <summary>
/// A context menu for a value of a linked copy that follows a main script or TeamType.
/// </summary>
class LinkedValueContextMenu : EditorContextMenu
{
    public LinkedValueContextMenu(WindowManager windowManager) : base(windowManager)
    {
        AddItem(Translate("LinkedCopies.ResetToMain", "Use Value of Main"), () => resetAction(), () => isOverridden);
        AddItem(Translate("LinkedCopies.ApplyToMain", "Apply Value to Main"), () => applyAction(), () => isOverridden);
    }

    /// <summary>
    /// The color for values that a linked copy does not take from its main script or TeamType.
    /// </summary>
    public static Color OverriddenValueColor => Color.Orange;

    private bool isOverridden;
    private Action resetAction;
    private Action applyAction;

    /// <summary>
    /// Returns the color for the label of a value.
    /// </summary>
    public static Color GetLabelColor(bool isLinkedCopy, bool isOverridden)
    {
        if (!isLinkedCopy)
            return UISettings.ActiveSettings.TextColor;

        // The subtle color alone is hard to read in some themes
        return isOverridden ? OverriddenValueColor : Color.Lerp(UISettings.ActiveSettings.TextColor, UISettings.ActiveSettings.SubtleTextColor, 0.6f);
    }

    public void Open(Point point, bool isOverridden, Action resetAction, Action applyAction)
    {
        this.isOverridden = isOverridden;
        this.resetAction = resetAction;
        this.applyAction = applyAction;
        Open(point);
    }
}
